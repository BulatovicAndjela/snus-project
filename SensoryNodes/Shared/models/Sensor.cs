using Shared.enums;

namespace Shared.models
{
    public class Sensor
    {
        public Guid Id { get; set; }
        public Quality Quality { get; set; }
        public Temperature TemperatureRange { get; set; }
        public Temperature Alarm1Temperature { get; set; }
        public Temperature Alarm2Temperature { get; set; }
        public Temperature Alarm3Temperature { get; set; }

        public Sensor(Quality quality, Temperature temperatureRange, Temperature alarm1Temperature, Temperature alarm2Temperature, Temperature alarm3Temperature)
        {
            Id = Guid.NewGuid();
            Quality = quality;
            TemperatureRange = temperatureRange;
            Alarm1Temperature = alarm1Temperature;
            Alarm2Temperature = alarm2Temperature;
            Alarm3Temperature = alarm3Temperature;
        }

    }
}
