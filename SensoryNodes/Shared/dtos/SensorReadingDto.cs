namespace Shared.dtos
{
    public class SensorReadingDto
    {
        public Guid SensorId { get; set; }
        public long MessageId { get; set; }
        public DateTime Timestamp { get; set; }

        public string EncryptedPayload { get; set; } = string.Empty;
        public string EncryptedKey { get; set; } = string.Empty;
        public string Iv { get; set; } = string.Empty;
        public string Signature { get; set; } = string.Empty;
        public string SensorPublicKey { get; set; } = string.Empty;
    }

    public class SensorPayloadDto
    {
        public double Temperature { get; set; }
        public string Quality { get; set; } = "GOOD";
        public int Priority { get; set; }
    }
}
