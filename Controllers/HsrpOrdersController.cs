using HsrpFetcher.Data;
using HsrpFetcher.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HsrpFetcher.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class HsrpOrdersController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IHsrpSyncService _syncService;
        private readonly ILogger<HsrpOrdersController> _logger;

        public HsrpOrdersController(AppDbContext db, IHsrpSyncService syncService, ILogger<HsrpOrdersController> logger)
        {
            _db = db;
            _syncService = syncService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetOrders(
            [FromQuery] string? dealerCode = null,
            [FromQuery] string? vehicleRegNo = null,
            [FromQuery] string? chassisNo = null,
            [FromQuery] DateOnly? fromDate = null,
            [FromQuery] DateOnly? toDate = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 100)
        {
            var query = _db.HsrpOrders.AsQueryable();

            if (!string.IsNullOrWhiteSpace(dealerCode))
                query = query.Where(x => x.DealerCode == dealerCode);

            if (!string.IsNullOrWhiteSpace(vehicleRegNo))
                query = query.Where(x => x.VehicleRegNo.Contains(vehicleRegNo));

            if (!string.IsNullOrWhiteSpace(chassisNo))
                query = query.Where(x => x.ChassisNo.Contains(chassisNo));

            if (fromDate.HasValue)
                query = query.Where(x => x.OrderCreationDate >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(x => x.OrderCreationDate <= toDate.Value);

            var total = await query.CountAsync();

            var records = await query
                .OrderByDescending(x => x.OrderCreationDate)
                .ThenBy(x => x.DealerName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new
            {
                total,
                page,
                pageSize,
                totalPages = (int)Math.Ceiling((double)total / pageSize),
                records
            });
        }

        [HttpGet("today")]
        public async Task<IActionResult> GetTodayOrders()
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var records = await _db.HsrpOrders
                .Where(x => x.OrderCreationDate == today)
                .OrderBy(x => x.DealerName)
                .ToListAsync();

            return Ok(new { date = today.ToString("yyyy-MM-dd"), count = records.Count, records });
        }

        [HttpPost("sync")]
        public async Task<IActionResult> ManualSync([FromQuery] string? startDate = null)
        {
            _logger.LogInformation("Manual sync triggered via API.");
            var log = await _syncService.SyncAsync(startDate);
            return Ok(new
            {
                success = log.Success,
                recordsFetched = log.RecordsFetched,
                recordsInserted = log.RecordsInserted,
                recordsSkipped = log.RecordsSkipped,
                durationMs = log.DurationMs,
                errorMessage = log.ErrorMessage
            });
        }

        [HttpGet("logs")]
        public async Task<IActionResult> GetLogs([FromQuery] int last = 20)
        {
            var logs = await _db.HsrpFetchLogs
                .OrderByDescending(x => x.FetchedAt)
                .Take(last)
                .ToListAsync();
            return Ok(logs);
        }

        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary(
            [FromQuery] DateOnly? fromDate = null,
            [FromQuery] DateOnly? toDate = null)
        {
            var query = _db.HsrpOrders.AsQueryable();

            if (fromDate.HasValue) query = query.Where(x => x.OrderCreationDate >= fromDate.Value);
            if (toDate.HasValue) query = query.Where(x => x.OrderCreationDate <= toDate.Value);

            var summary = await query
                .GroupBy(x => new { x.DealerCode, x.DealerName })
                .Select(g => new
                {
                    g.Key.DealerCode,
                    g.Key.DealerName,
                    TotalOrders = g.Count(),
                    LatestOrder = g.Max(x => x.OrderCreationDate)
                })
                .OrderByDescending(x => x.TotalOrders)
                .ToListAsync();

            return Ok(summary);
        }
    }
}