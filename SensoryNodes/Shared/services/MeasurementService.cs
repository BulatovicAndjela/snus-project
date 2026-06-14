using Shared.enums;
using Shared.models;

namespace Shared.services
{
    public class MeasurementService
    {
        private readonly AlarmService _alarmService;

        public MeasurementService(AlarmService alarmService)
        {
            _alarmService = alarmService;
        }

        public Measurement CreateMeasurement(Sensor sensor, double temperatureValue)
        {
            Priority priority = _alarmService.GetPriority(temperatureValue, sensor);
            return new Measurement(sensor.Id,
                                    temperatureValue,
                                    DateTime.UtcNow,
                                    priority,
                                    false,
                                    sensor.Quality
                                );
        }
    }
}
