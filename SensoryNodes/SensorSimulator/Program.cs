using Shared.dtos;
using Shared.enums;
using Shared.models;
using Shared.security;
using Shared.services;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SensorSimulator
{
    public class Program
    {
        private static readonly HttpClient _httpClient = new HttpClient();
        private static readonly MeasurementService _measurementService = new MeasurementService(new AlarmService());

        private static string _ingestionBaseUrl =
                                Environment.GetEnvironmentVariable("INGESTION_URL") ?? "http://localhost:5001";

        private static string _serverPublicKey = string.Empty;
        private static readonly Dictionary<Guid, long> _messageIds = new();
        private static readonly Dictionary<Guid, DateTime> _blockedUntil = new();
        private static readonly object _blockLock = new();

        private static readonly Dictionary<Guid, (ECDsa key, string publicKeyBase64)> _sensorKeys = new();

        static async Task Main(string[] args)
        {
            Console.WriteLine("=== SensorSimulator ===");
            Console.WriteLine($"IngestionService: {_ingestionBaseUrl}");

            await FetchServerPublicKeyAsync();

            var sensors = new List<Sensor>
            {
                new Sensor(Quality.GOOD,      new Temperature(200, 400), new Temperature(210, 390), new Temperature(230, 370), new Temperature(250, 350)),
                new Sensor(Quality.GOOD,      new Temperature(200, 400), new Temperature(210, 390), new Temperature(230, 370), new Temperature(250, 350)),
                new Sensor(Quality.GOOD,      new Temperature(200, 400), new Temperature(210, 390), new Temperature(230, 370), new Temperature(250, 350)),
                new Sensor(Quality.GOOD,      new Temperature(200, 400), new Temperature(210, 390), new Temperature(230, 370), new Temperature(250, 350)),
                new Sensor(Quality.UNCERTAIN, new Temperature(200, 400), new Temperature(210, 390), new Temperature(230, 370), new Temperature(250, 350)),
                new Sensor(Quality.GOOD,      new Temperature(200, 400), new Temperature(210, 390), new Temperature(230, 370), new Temperature(250, 350)),
                new Sensor(Quality.GOOD,      new Temperature(200, 400), new Temperature(210, 390), new Temperature(230, 370), new Temperature(250, 350)),
            };

            foreach (var sensor in sensors)
            {
                _messageIds[sensor.Id] = 0;
                _blockedUntil[sensor.Id] = DateTime.MinValue;
                _sensorKeys[sensor.Id] = SecurityService.GenerateEcdsaKeyPair();
            }

            Console.WriteLine("\nActive sensors:");
            for (int i = 0; i < sensors.Count; i++)
                Console.WriteLine($"  [{i + 1}] {sensors[i].Id}  Quality: {sensors[i].Quality}");
            Console.WriteLine("\nCommands: 'b <broj>' block sensor 30s | 'q' for quit\n");

            var cts = new CancellationTokenSource();
            var tasks = sensors.Select(s => SimulateSensorAsync(s, cts.Token)).ToList();
            tasks.Add(HandleInputAsync(sensors, cts));
            await Task.WhenAll(tasks);
        }

        static async Task FetchServerPublicKeyAsync()
        {
            for (int i = 1; i <= 15; i++)
            {
                try
                {
                    _serverPublicKey = await _httpClient.GetStringAsync($"{_ingestionBaseUrl}/api/keys/public");
                    Console.WriteLine("[OK] Server RSA public key accepted.\n");
                    return;
                }
                catch
                {
                    Console.WriteLine($"  Waiting for IngestionService... ({i}/15)");
                    await Task.Delay(3000);
                }
            }
            Console.WriteLine("[WARNING] Server unavailable. Messages are not encripted.\n");
        }

        static async Task SimulateSensorAsync(Sensor sensor, CancellationToken ct)
        {
            var rng = new Random();

            while (!ct.IsCancellationRequested)
            {
                bool blocked;
                lock (_blockLock)
                    blocked = _blockedUntil.TryGetValue(sensor.Id, out var until)
                              && DateTime.UtcNow < until;

                if (blocked) { await Task.Delay(500, ct); continue; }

                double temp = rng.NextDouble()
                    * (sensor.TemperatureRange.MaxTemperature - sensor.TemperatureRange.MinTemperature)
                    + sensor.TemperatureRange.MinTemperature;

                var measurement = _measurementService.CreateMeasurement(sensor, temp);

                PrintMeasurement(measurement);

                await SendMeasurementAsync(sensor, measurement);

                await Task.Delay(rng.Next(1000, 10001), ct);
            }
        }

        static async Task SendMeasurementAsync(Sensor sensor, Measurement measurement)
        {
            try
            {
                _messageIds[sensor.Id]++;
                long msgId = _messageIds[sensor.Id];
                var timestamp = measurement.Timestamp;

                var payload = new SensorPayloadDto
                {
                    Temperature = measurement.Temperature,
                    Quality     = sensor.Quality.ToString(),
                    Priority    = (int)measurement.Priority
                };

                string encryptedPayload = string.Empty;
                string encryptedKey     = string.Empty;
                string iv               = string.Empty;
                string signature        = string.Empty;

                if (!string.IsNullOrEmpty(_serverPublicKey))
                {
                    var aesKey = SecurityService.GenerateAesKey();
                    (encryptedPayload, iv) = SecurityService.EncryptPayload(
                        JsonSerializer.Serialize(payload), aesKey);

                    encryptedKey = SecurityService.EncryptAesKey(aesKey, _serverPublicKey);

                    signature = SecurityService.Sign(
                        $"{sensor.Id}|{msgId}|{timestamp:O}|{encryptedPayload}",
                        _sensorKeys[sensor.Id].key);
                }

                var dto = new SensorReadingDto
                {
                    SensorId        = sensor.Id,
                    MessageId       = msgId,
                    Timestamp       = timestamp,
                    EncryptedPayload = encryptedPayload,
                    EncryptedKey    = encryptedKey,
                    Iv              = iv,
                    Signature       = signature,
                    SensorPublicKey = _sensorKeys[sensor.Id].publicKeyBase64
                };

                var content  = new StringContent(JsonSerializer.Serialize(dto), Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync($"{_ingestionBaseUrl}/api/ingest", content);

                if (!response.IsSuccessStatusCode)
                {
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.WriteLine($"  [!] Server {response.StatusCode} | Sensor {sensor.Id.ToString()[..8]}");
                    Console.ResetColor();
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine($"  [!] {ex.Message}");
                Console.ResetColor();
            }
        }

        static void PrintMeasurement(Measurement m)
        {
            Console.ForegroundColor = m.Priority switch
            {
                Priority.P1 => ConsoleColor.Yellow,
                Priority.P2 => ConsoleColor.DarkYellow,
                Priority.P3 => ConsoleColor.Red,
                _           => ConsoleColor.White
            };
            Console.WriteLine(
                $"{m.Timestamp:HH:mm:ss} | Sensor {m.SensorId.ToString()[..8]} | " +
                $"Temp: {m.Temperature:F2} | Priority: {m.Priority}");
            Console.ResetColor();
        }

        static async Task HandleInputAsync(List<Sensor> sensors, CancellationTokenSource cts)
        {
            while (!cts.IsCancellationRequested)
            {
                var input = await Task.Run(() => Console.ReadLine() ?? string.Empty, cts.Token);

                if (input.Equals("q", StringComparison.OrdinalIgnoreCase))
                {
                    cts.Cancel();
                    break;
                }

                if (input.StartsWith("b ", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(input[2..].Trim(), out int num)
                    && num >= 1 && num <= sensors.Count)
                {
                    lock (_blockLock)
                        _blockedUntil[sensors[num - 1].Id] = DateTime.UtcNow.AddSeconds(30);

                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine($"  [BLOCK] Sensor {num} is blocked for 30s.");
                    Console.ResetColor();
                }
                else if (input.StartsWith("b"))
                {
                    Console.WriteLine("  Usage: b <1-7>");
                }
            }
        }
    }
}
