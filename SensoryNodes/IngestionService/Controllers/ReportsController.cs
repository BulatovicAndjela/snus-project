using IngestionService.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IngestionService.Controllers
{
    [ApiController]
    [Route("api/reports")]
    public class ReportsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public ReportsController(AppDbContext db)
        {
            _db = db;
        }

        [HttpGet("history/{sensorId}")]
        public async Task<IActionResult> GetHistory(
            Guid sensorId,
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to)
        {
            var query = _db.Measurements.Where(m => m.SensorId == sensorId && !m.IsConsensus);

            if (from.HasValue) query = query.Where(m => m.Timestamp >= from.Value);
            if (to.HasValue)   query = query.Where(m => m.Timestamp <= to.Value);

            var results = await query
                .OrderByDescending(m => m.Timestamp)
                .Take(100)
                .ToListAsync();

            return Ok(results);
        }

        [HttpGet("sensors")]
        public async Task<IActionResult> GetSensors()
        {
            var sensors = await _db.Sensors.ToListAsync();
            return Ok(sensors);
        }

        [HttpGet("consensus")]
        public async Task<IActionResult> GetConsensus()
        {
            var results = await _db.Measurements
                .Where(m => m.IsConsensus)
                .OrderByDescending(m => m.Timestamp)
                .Take(60)
                .ToListAsync();

            return Ok(results);
        }

        [HttpGet("alarms")]
        public async Task<IActionResult> GetAlarms()
        {
            var since = DateTime.UtcNow.AddHours(-24);
            var alarms = await _db.Measurements
                .Where(m => m.Priority > 0 && m.Timestamp >= since)
                .OrderByDescending(m => m.Timestamp)
                .ToListAsync();

            return Ok(alarms);
        }
    }
}
