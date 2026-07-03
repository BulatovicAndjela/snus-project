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

        public static double Median(List<double> values)
        {
            var sorted = values.OrderBy(v => v).ToList();
            int mid = sorted.Count / 2;
            return sorted.Count % 2 == 0
                ? (sorted[mid - 1] + sorted[mid]) / 2.0
                : sorted[mid];
        }
    }
}
