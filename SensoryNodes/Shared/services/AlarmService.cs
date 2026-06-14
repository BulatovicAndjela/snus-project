using Shared.enums;
using Shared.models;
using Shared.utils;

namespace Shared.services
{
    public class AlarmService
    {
        public Priority GetPriority(double temperatureValue, Sensor sensor)
        {
            if(Utils.IsOutsadeRange(temperatureValue, sensor.Alarm3Temperature))
            {
                return Priority.P3;
            }
            else if(Utils.IsOutsadeRange(temperatureValue, sensor.Alarm2Temperature))
            {
                return Priority.P2;
            }
            else if(Utils.IsOutsadeRange(temperatureValue, sensor.Alarm1Temperature))
            {
                return Priority.P1;
            }
            
            return Priority.NONE;
        }

        
    }
}
