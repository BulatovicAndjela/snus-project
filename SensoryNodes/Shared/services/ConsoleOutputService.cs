using Shared.enums;
using Shared.models;

namespace Shared.services
{
    public class ConsoleOutputService
    {
        public void Print(Measurement measurement)
        {
            Console.ForegroundColor = measurement.Priority switch
            {
                Priority.P1 => ConsoleColor.Yellow,
                Priority.P2 => ConsoleColor.DarkYellow,
                Priority.P3 => ConsoleColor.Red,
                _ => ConsoleColor.White
            };

            Console.WriteLine(
                $"{measurement.Timestamp:HH:mm:ss} | Sensor: {measurement.SensorId} | Temp: {measurement.Temperature:F2} | Priority: {measurement.Priority}");

            Console.ResetColor();
        }
    }
}
