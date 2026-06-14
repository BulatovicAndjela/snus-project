namespace Shared.models
{
    public class Temperature
    {
        public double MinTemperature { get; set; }
        public double MaxTemperature { get; set; }
        public Temperature() { }
        public Temperature(double minTemperature, double maxTemperature)
        {
            MinTemperature = minTemperature;
            MaxTemperature = maxTemperature;
        }
    }
}
