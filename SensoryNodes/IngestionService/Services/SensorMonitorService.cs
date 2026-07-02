using IngestionService.Data;
using Microsoft.EntityFrameworkCore;

namespace IngestionService.Services
{
    public class SensorMonitorService : BackgroundService
    {
        private const int InactiveThresholdSeconds = 10;
        private const int CheckIntervalMs = 5000;

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<SensorMonitorService> _logger;

        public SensorMonitorService(IServiceScopeFactory scopeFactory, ILogger<SensorMonitorService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(CheckIntervalMs, stoppingToken);

                try
                {
                    await CheckSensorsAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "SensorMonitorService error.");
                }
            }
        }

        private async Task CheckSensorsAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var cutoff = DateTime.UtcNow.AddSeconds(-InactiveThresholdSeconds);
            var sensors = await db.Sensors.ToListAsync(ct);

            bool changed = false;

            foreach (var sensor in sensors)
            {
                bool shouldBeActive = sensor.LastSeen.HasValue && sensor.LastSeen.Value >= cutoff;

                if (sensor.IsActive && !shouldBeActive)
                {
                    sensor.IsActive = false;
                    _logger.LogWarning(
                        "Sensor {Id} became INACTIVE (last seen: {LastSeen:HH:mm:ss})",
                        sensor.Id, sensor.LastSeen);
                    changed = true;
                }
                else if (!sensor.IsActive && shouldBeActive)
                {
                    sensor.IsActive = true;
                    _logger.LogInformation("Sensor {Id} is ACTIVE again.", sensor.Id);
                    changed = true;
                }
            }

            if (changed)
                await db.SaveChangesAsync(ct);

            var activeCount = sensors.Count(s => s.IsActive);
            _logger.LogInformation(
                "Active sensors: {Active}/{Total}", activeCount, sensors.Count);
        }
    }
}
