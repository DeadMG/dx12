using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace Renderer.Direct3D12
{
    public class FrameStats
    {
        private readonly List<FrameEntry> measurements = new List<FrameEntry>();
        private readonly Stopwatch frameTime = Stopwatch.StartNew();

        public IDisposable Measure(string description)
        {
            var entry = new FrameEntry(description, frameTime);
            measurements.Add(entry);
            return entry;
        }

        public void Measure(string description, Action measurement)
        {
            using (Measure(description)) measurement();
        }

        public async Task Measure(string description, Func<Task> measurement)
        {
            using (Measure(description)) await measurement();
        }

        public T Measure<T>(string description, Func<T> measurement)
        {
            using (Measure(description)) return measurement();
        }

        public async Task<T> Measure<T>(string description, Func<Task<T>> measurement)
        {
            using (Measure(description)) return await measurement();
        }

        public void Output()
        {
            Debug.Write(String.Join("\r\n", measurements.Select(x => $"Entry: {x.Description} {x.Start.TotalMilliseconds}ms - {x.End?.TotalMilliseconds}ms : {x.Elapsed.TotalMilliseconds}ms")));
        }

        private class FrameEntry : IDisposable
        {
            private readonly string description;
            private readonly Stopwatch timer = new Stopwatch();
            private readonly Stopwatch frameTimer;

            private readonly TimeSpan startTime;
            private TimeSpan? endTime;

            public FrameEntry(string description, Stopwatch frameTimer)
            {
                this.frameTimer = frameTimer;
                this.description = description;
                startTime = frameTimer.Elapsed;
                timer.Start();
            }

            public void Dispose()
            {
                timer.Stop();
                endTime = frameTimer.Elapsed;
            }

            public string Description => description;
            public TimeSpan Elapsed => timer.Elapsed;
            public TimeSpan Start => startTime;
            public TimeSpan? End => endTime;
        }
    }
}
