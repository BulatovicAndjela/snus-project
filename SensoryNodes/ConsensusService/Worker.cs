using ConsensusService.Data;
using ConsensusService.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Net.Http.Json;

namespace ConsensusService
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        private const int MinSensorsForConsensus = 2;
        private const double DeviationThreshold = 15.0;

        public Worker(ILogger<Worker> logger, IServiceScopeFactory scopeFactory,
            IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _logger = logger;
            _scopeFactory = scopeFactory;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("ConsensusService Worker started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await RunConsensusAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in consensus cycle.");
                }

                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }

        private async Task RunConsensusAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var since = DateTime.UtcNow.AddSeconds(-30);
            var recent = await db.Measurements
                .Where(m => !m.IsConsensus && m.Timestamp >= since)
                .ToListAsync(ct);

            if (recent.Count < MinSensorsForConsensus)
            {
                _logger.LogDebug("Not enough measurement for consensus:  ({Count}).", recent.Count);
                return;
            }

            var perSensor = recent
                .GroupBy(m => m.SensorId)
                .Select(g => g.OrderByDescending(m => m.Timestamp).First())
                .ToList();

            int n = perSensor.Count;
            if (n < MinSensorsForConsensus)
                return;

            var sorted = perSensor.OrderBy(m => m.Temperature).ToList();
            double median = Median(sorted.Select(m => m.Temperature).ToList());

            var good = perSensor.Where(m => Math.Abs(m.Temperature - median) <= DeviationThreshold).ToList();
            var bad  = perSensor.Where(m => Math.Abs(m.Temperature - median) > DeviationThreshold).ToList();

            foreach (var b in bad)
            {
                var sensor = await db.Sensors.FindAsync(new object[] { b.SensorId }, ct);
                if (sensor != null && sensor.Quality != "BAD")
                {
                    sensor.Quality = "BAD";
                    _logger.LogWarning("Senzor {SensorId} marked as malicious (T={T:F1}°C, median={M:F1}°C).",
                        b.SensorId, b.Temperature, median);
                }
            }

            int f = (n - 1) / 3;

            var goodSorted = good.OrderBy(m => m.Temperature).ToList();
            int trimCount = Math.Min(f, goodSorted.Count / 2);

            var trimmed = goodSorted
                .Skip(trimCount)
                .Take(Math.Max(1, goodSorted.Count - 2 * trimCount))
                .ToList();

            if (trimmed.Count == 0)
            {
                _logger.LogWarning("No consensus after trimming.");
                return;
            }

            double consensusTemp = trimmed.Average(m => m.Temperature);
            int priority = (int)Math.Round(trimmed.Average(m => m.Priority));

            _logger.LogInformation(
                "Consensus: T={T:F2}°C (n={N}, f={F}, good={G}, malicious={B})",
                consensusTemp, n, f, good.Count, bad.Count);

            var consensusMeasurement = new MeasurementEntity
            {
                Id = Guid.NewGuid(),
                SensorId = Guid.Empty,
                Temperature = consensusTemp,
                Timestamp = DateTime.UtcNow,
                Priority = priority,
                IsConsensus = true,
                Quality = "GOOD"
            };
            db.Measurements.Add(consensusMeasurement);

            await db.SaveChangesAsync(ct);

            if (priority >= 2)
            {
                await SendAlarmAsync(consensusTemp, priority, ct);
            }
        }

        private async Task SendAlarmAsync(double temperature, int priority, CancellationToken ct)
        {
            var notificationUrl = _configuration["Services:NotificationUrl"];
            if (string.IsNullOrEmpty(notificationUrl))
                return;

            try
            {
                var client = _httpClientFactory.CreateClient();
                var payload = new
                {
                    SensorId = Guid.Empty,
                    Temperature = temperature,
                    Priority = priority,
                    Timestamp = DateTime.UtcNow
                };
                var response = await client.PostAsJsonAsync($"{notificationUrl}/api/alarm", payload, ct);
                if (!response.IsSuccessStatusCode)
                    _logger.LogWarning("Alarm not delivered: {Status}", response.StatusCode);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error when sending alarm.");
            }
        }

        private static double Median(List<double> sorted)
        {
            int mid = sorted.Count / 2;
            return sorted.Count % 2 == 0
                ? (sorted[mid - 1] + sorted[mid]) / 2.0
                : sorted[mid];
        }
    }
}
