namespace Shared.dtos
{
    public class AlarmNotificationDto
    {
        public Guid SensorId { get; set; }
        public double Temperature { get; set; }
        public int Priority { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
