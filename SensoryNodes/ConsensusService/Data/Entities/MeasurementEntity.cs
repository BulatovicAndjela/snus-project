namespace ConsensusService.Data.Entities
{
    public class MeasurementEntity
    {
        public Guid Id { get; set; }
        public Guid SensorId { get; set; }
        public double Temperature { get; set; }
        public DateTime Timestamp { get; set; }
        public int Priority { get; set; }
        public bool IsConsensus { get; set; }
        public string Quality { get; set; } = "GOOD";
    }
}
