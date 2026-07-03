using IngestionService.Data;
using IngestionService.Data.Entities;
using IngestionService.Services;
using Microsoft.AspNetCore.Mvc;
using Shared.dtos;
using Shared.enums;
using Shared.models;
using Shared.security;
using System.Diagnostics.Metrics;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;

namespace IngestionService.Controllers
{
    [ApiController]
    [Route("api/ingest")]
    public class SensorController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly RsaKeyService _rsaKeyService;
        private readonly SensorRateLimiter _rateLimiter;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _config;
        private readonly ILogger<SensorController> _logger;

        public SensorController(
            AppDbContext db,
            RsaKeyService rsaKeyService,
            SensorRateLimiter rateLimiter,
            IHttpClientFactory httpClientFactory,
            IConfiguration config,
            ILogger<SensorController> logger)
        {
            _db = db;
            _rsaKeyService = rsaKeyService;
            _rateLimiter = rateLimiter;
            _httpClientFactory = httpClientFactory;
            _config = config;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> Ingest([FromBody] SensorReadingDto dto)
        {
            if (_rateLimiter.IsBlocked(dto.SensorId))
            {
                _logger.LogWarning("Blocked sensor {Id} attempted to send.", dto.SensorId);
                return StatusCode(429, "Sensor temporarily blocked due to excessive requests.");
            }

            if (!_rateLimiter.TryRecord(dto.SensorId))
            {
                _logger.LogWarning("Sensor {Id} exceeded rate limit — blocking.", dto.SensorId);
                return StatusCode(429, "Rate limit exceeded. Sensor blocked for 60 seconds.");
            }

            var now = DateTime.UtcNow;
            if (Math.Abs((now - dto.Timestamp).TotalSeconds) > 30)
                return BadRequest("Message timestamp out of acceptable window (±30 s).");

            var sensorEntity = await _db.Sensors.FindAsync(dto.SensorId);
            if (sensorEntity != null && dto.MessageId <= sensorEntity.LastMessageId)
                return BadRequest("Duplicate or replayed message (stale MessageId).");

            SensorPayloadDto payload;
            try
            {
                var aesKey   = SecurityService.DecryptAesKey(dto.EncryptedKey, _rsaKeyService.PrivateKeyXml);
                var plaintext = SecurityService.DecryptPayload(dto.EncryptedPayload, aesKey, dto.Iv);
                payload       = JsonSerializer.Deserialize<SensorPayloadDto>(plaintext)
                                ?? throw new InvalidOperationException("Null payload.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Decryption failed for sensor {Id}.", dto.SensorId);
                return BadRequest("Failed to decrypt message payload.");
            }

            if (!string.IsNullOrEmpty(dto.Signature) && !string.IsNullOrEmpty(dto.SensorPublicKey))
            {
                var sigData = $"{dto.SensorId}|{dto.MessageId}|{dto.Timestamp:O}|{dto.EncryptedPayload}";
                if (!SecurityService.Verify(sigData, dto.Signature, dto.SensorPublicKey))
                {
                    _logger.LogWarning("Invalid ECDSA signature from sensor {Id}.", dto.SensorId);
                    return Unauthorized("Invalid message signature.");
                }
            }

            if (sensorEntity == null)
            {
                sensorEntity = new SensorEntity();

                sensorEntity.Id = dto.SensorId;
                sensorEntity.Quality = payload.Quality;
                sensorEntity.LastSeen = now;
                sensorEntity.IsActive = true;
                sensorEntity.PublicKey = dto.SensorPublicKey;
                sensorEntity.LastMessageId = dto.MessageId;
                _db.Sensors.Add(sensorEntity);
            }
            else
            {
                sensorEntity.LastSeen = now;
                sensorEntity.IsActive = true;
                sensorEntity.LastMessageId = dto.MessageId;
                if (!string.IsNullOrEmpty(dto.SensorPublicKey))
                    sensorEntity.PublicKey = dto.SensorPublicKey;
            }

            var measurement = new MeasurementEntity();

            measurement.Id = Guid.NewGuid();
            measurement.SensorId = dto.SensorId;
            measurement.Temperature = payload.Temperature;
            measurement.Timestamp = now;
            measurement.Priority = payload.Priority;
            measurement.IsConsensus = false;
            measurement.Quality = sensorEntity.Quality;

            _db.Measurements.Add(measurement);
            await _db.SaveChangesAsync();

            if (payload.Priority > 0)
            {
                Console.ForegroundColor = payload.Priority switch
                {
                    1 => ConsoleColor.Yellow,
                    2 => ConsoleColor.DarkYellow,
                    3 => ConsoleColor.Red,
                    _ => ConsoleColor.White
                };
                Console.WriteLine(
                    $"[SERVER ALARM] Sensor {dto.SensorId.ToString()[..8]} | " +
                    $"Temp: {payload.Temperature:F2} | Priority: P{payload.Priority}");
                Console.ResetColor();

                await NotifyAlarmAsync(dto.SensorId, payload.Temperature, payload.Priority, now);
            }

            return Ok();
        }

        private async Task NotifyAlarmAsync(Guid sensorId, double temp, int priority, DateTime timestamp)
        {
            try
            {
                var notifUrl = _config["Services:NotificationUrl"] ?? "http://localhost:5002";
                var client   = _httpClientFactory.CreateClient();

                var body = JsonSerializer.Serialize(new AlarmNotificationDto
                {
                    SensorId    = sensorId,
                    Temperature = temp,
                    Priority    = priority,
                    Timestamp   = timestamp
                });

                await client.PostAsync(
                    $"{notifUrl}/api/alarm",
                    new StringContent(body, System.Text.Encoding.UTF8, "application/json"));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to notify NotificationService.");
            }
        }
    }
}
