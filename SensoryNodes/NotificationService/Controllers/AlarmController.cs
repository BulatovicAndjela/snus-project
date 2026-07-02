using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using NotificationService.Hubs;
using Shared.dtos;

namespace NotificationService.Controllers
{
    [ApiController]
    [Route("api/alarm")]
    public class AlarmController : ControllerBase
    {
        private readonly IHubContext<AlarmHub> _hub;
        private readonly ILogger<AlarmController> _logger;

        public AlarmController(IHubContext<AlarmHub> hub, ILogger<AlarmController> logger)
        {
            _hub = hub;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> ReceiveAlarm([FromBody] AlarmNotificationDto dto)
        {
            Console.ForegroundColor = dto.Priority switch
            {
                1 => ConsoleColor.Yellow,
                2 => ConsoleColor.DarkYellow,
                3 => ConsoleColor.Red,
                _ => ConsoleColor.White
            };
            Console.WriteLine(
                $"[ALARM] Sensor {dto.SensorId.ToString()[..8]} | " +
                $"Temp: {dto.Temperature:F2} | Priority: P{dto.Priority} | {dto.Timestamp:HH:mm:ss}");
            Console.ResetColor();

            _logger.LogWarning(
                "Alarm P{Priority} from sensor {SensorId} — {Temp:F2}",
                dto.Priority, dto.SensorId, dto.Temperature);

            await _hub.Clients.All.SendAsync("AlarmReceived", dto);

            return Ok();
        }
    }
}
