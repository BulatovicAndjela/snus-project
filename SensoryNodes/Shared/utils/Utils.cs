using Shared.models;

namespace Shared.utils
{
    public class Utils
    {
        public static bool IsOutsideRange(double temperatureValue, Temperature temperatureRange)
        {
            return temperatureValue < temperatureRange.MinTemperature ||
                temperatureValue > temperatureRange.MaxTemperature;
            
        }
    }
}
