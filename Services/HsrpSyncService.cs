using HsrpFetcher.Data;
using HsrpFetcher.Models;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace HsrpFetcher.Services
{
    public interface IHsrpSyncService
    {
        Task<HsrpFetchLog> SyncAsync(string? startDate = null);
    }

    public class HsrpSyncService : IHsrpSyncService
    {
        private readonly IHsrpApiService _apiService;
        private readonly AppDbContext _db;
        private readonly ILogger<HsrpSyncService> _logger;

        public HsrpSyncService(IHsrpApiService apiService, AppDbContext db, ILogger<HsrpSyncService> logger)
        {
            _apiService = apiService;
            _db = db;
            _logger = logger;
        }

        public async Task<HsrpFetchLog> SyncAsync(string? startDate = null)
        {
            var sw = Stopwatch.StartNew();
            var log = new HsrpFetchLog { FetchedAt = DateTime.UtcNow };

            try
            {
                _logger.LogInformation("=== HSRP Sync Started at {Time} ===", DateTime.UtcNow);

                var apiResponse = await _apiService.FetchOrdersAsync(startDate);

                if (apiResponse == null || apiResponse.Records.Count == 0)
                {
                    _logger.LogWarning("No records returned from API.");
                    log.Success = true;
                    log.RecordsFetched = 0;
                    sw.Stop();
                    log.DurationMs = sw.ElapsedMilliseconds;
                    _db.HsrpFetchLogs.Add(log);
                    await _db.SaveChangesAsync();
                    return log;
                }

                log.RecordsFetched = apiResponse.Records.Count;
                _logger.LogInformation("Fetched {Count} records from API.", log.RecordsFetched);

                int inserted = 0, skipped = 0;

                foreach (var record in apiResponse.Records)
                {
                    // Parse date safely → convert to DateOnly
                    if (!DateOnly.TryParse(record.OrderCreationDate, out var orderDate))
                    {
                        _logger.LogWarning("Invalid date format for ChassisNo {ChassisNo}: {Date}",
                            record.ChassisNo, record.OrderCreationDate);
                        skipped++;
                        continue;
                    }

                    // Duplicate check using DateOnly
                    var exists = await _db.HsrpOrders.AnyAsync(x =>
                        x.ChassisNo == record.ChassisNo &&
                        x.VehicleRegNo == record.VehicleRegNo &&
                        x.OrderCreationDate == orderDate);

                    if (exists)
                    {
                        skipped++;
                        continue;
                    }

                    _db.HsrpOrders.Add(new HsrpOrder
                    {
                        DealerName = record.DealerName,
                        DealerCode = record.DealerCode,
                        ChassisNo = record.ChassisNo,
                        VehicleRegNo = record.VehicleRegNo,
                        OrderCreationDate = orderDate,
                        FetchedAt = DateTime.UtcNow
                    });
                    inserted++;
                }

                await _db.SaveChangesAsync();

                log.RecordsInserted = inserted;
                log.RecordsSkipped = skipped;
                log.Success = true;

                _logger.LogInformation("Sync complete. Inserted: {Inserted}, Skipped: {Skipped}",
                    inserted, skipped);
            }
            catch (Exception ex)
            {
                log.Success = false;
                log.ErrorMessage = ex.Message;
                _logger.LogError(ex, "HSRP Sync failed: {Message}", ex.Message);
            }
            finally
            {
                sw.Stop();
                log.DurationMs = sw.ElapsedMilliseconds;

                try
                {
                    _db.HsrpFetchLogs.Add(log);
                    await _db.SaveChangesAsync();
                }
                catch (Exception logEx)
                {
                    _logger.LogError(logEx, "Failed to save fetch log.");
                }

                _logger.LogInformation("=== HSRP Sync Ended. Duration: {Ms}ms ===", log.DurationMs);
            }

            return log;
        }
    }
}