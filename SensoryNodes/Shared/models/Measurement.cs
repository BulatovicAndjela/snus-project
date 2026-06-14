using Shared.enums;

namespace Shared.models
{
    public class Measurement
    {
        public Guid Id { get; set; }
        public Guid SensorId { get; set; }
        public double Temperature { get; set; }
        public DateTime Timestamp { get; set; }
        public Priority Priority { get; set; }
        public bool IsConsensus { get; set; }
        public Quality Quality { get; set; }

        public Measurement() { }

        public Measurement(Guid sensorId, double temperature, DateTime timestamp, Priority priority, bool isConsensus, Quality quality)
        {
            Id = Guid.NewGuid();
            SensorId = sensorId;
            Temperature = temperature;
            Timestamp = timestamp;
            Priority = priority;
            IsConsensus = isConsensus;
            Quality = quality;
        }
    }
}
