namespace IngestionService.Data.Entities
{
    public class SensorEntity
    {
        public Guid Id { get; set; }
        public string Quality { get; set; } = "GOOD";
        public DateTime? LastSeen { get; set; }
        public bool IsActive { get; set; }
        public string PublicKey { get; set; } = string.Empty;
        public long LastMessageId { get; set; } = 0;
    }
}
