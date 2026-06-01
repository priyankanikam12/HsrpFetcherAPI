using HsrpFetcher.Services;

namespace HsrpFetcher.Workers
{
    public class DailyFetchWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _config;
        private readonly ILogger<DailyFetchWorker> _logger;

        public DailyFetchWorker(IServiceScopeFactory scopeFactory, IConfiguration config, ILogger<DailyFetchWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _config = config;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("DailyFetchWorker started.");

            await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);

            bool runOnStartup = _config.GetValue<bool>("Scheduler:RunOnStartup", true);
            if (runOnStartup && !stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("RunOnStartup is true. Running initial fetch...");
                await RunSyncAsync();
            }

            // Read interval from config (default: 1 minute)
            int intervalSeconds = _config.GetValue<int>("Scheduler:IntervalSeconds", 60);

            while (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("Next fetch in {Seconds}s at {Time:HH:mm:ss} UTC",
                    intervalSeconds, DateTime.UtcNow.AddSeconds(intervalSeconds));

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(intervalSeconds), stoppingToken);
                }
                catch (TaskCanceledException)
                {
                    break;
                }

                if (!stoppingToken.IsCancellationRequested)
                    await RunSyncAsync();
            }

            _logger.LogInformation("DailyFetchWorker stopping.");
        }

        private async Task RunSyncAsync()
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var syncService = scope.ServiceProvider.GetRequiredService<IHsrpSyncService>();
                await syncService.SyncAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled error in DailyFetchWorker.RunSyncAsync");
            }
        }
    }
}