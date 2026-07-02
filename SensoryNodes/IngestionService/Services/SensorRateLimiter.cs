using System.Collections.Concurrent;

namespace IngestionService.Services
{
    public class SensorRateLimiter
    {
        private const int MaxRequestsPerSecond = 10;
        private const int BlockDurationSeconds  = 60;

        private readonly ConcurrentDictionary<Guid, Queue<DateTime>> _windows = new();
        private readonly ConcurrentDictionary<Guid, DateTime> _blocked = new();

        public bool IsBlocked(Guid sensorId) =>
            _blocked.TryGetValue(sensorId, out var until) && DateTime.UtcNow < until;

        public bool TryRecord(Guid sensorId)
        {
            if (IsBlocked(sensorId)) return false;

            var now   = DateTime.UtcNow;
            var queue = _windows.GetOrAdd(sensorId, _ => new Queue<DateTime>());

            lock (queue)
            {
                while (queue.Count > 0 && (now - queue.Peek()).TotalSeconds > 1)
                    queue.Dequeue();

                if (queue.Count >= MaxRequestsPerSecond)
                {
                    _blocked[sensorId] = now.AddSeconds(BlockDurationSeconds);
                    return false;
                }

                queue.Enqueue(now);
                return true;
            }
        }
    }
}
