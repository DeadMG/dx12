using System;
using System.Collections.Concurrent;

namespace Util
{
    public class DisposeTracker : IDisposable
    {
        private readonly ConcurrentStack<IDisposable> disposables = new ConcurrentStack<IDisposable>();

        public T Track<T>(T item) where T : IDisposable
        {
            disposables.Push(item);
            return item;
        }

        public void Dispose()
        {
            while (disposables.TryPop(out var item))
            {
                item.Dispose();
            }
        }
    }
}
