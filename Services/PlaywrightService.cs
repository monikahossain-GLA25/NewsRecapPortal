using Microsoft.Playwright;
using System.Collections.Concurrent;

namespace NewsRecapPortal.Services
{
    public class PlaywrightService : IAsyncDisposable
    {
        private IPlaywright _playwright;
        private IBrowser _browser;
        private readonly object _lock = new();
        private readonly SemaphoreSlim _semaphore;

        // Optional: track queued requests (not strictly required, but for monitoring)
        private readonly ConcurrentQueue<TaskCompletionSource<IDisposable>> _queue = new();

        public PlaywrightService(int maxConcurrent = 5)
        {
            _semaphore = new SemaphoreSlim(maxConcurrent, maxConcurrent);
        }

        public bool IsInitialized => _browser != null;

        public async Task InitializeAsync()
        {
            if (IsInitialized) return;

            lock (_lock)
            {
                if (IsInitialized) return;
            }

            //var browserPath = Path.Combine(AppContext.BaseDirectory, "playwright-browsers");
            //System.Environment.SetEnvironmentVariable("PLAYWRIGHT_BROWSERS_PATH", browserPath);

            _playwright = await Microsoft.Playwright.Playwright.CreateAsync();
            _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = true
            });
        }

        public IBrowser Browser => _browser;

        /// <summary>
        /// Acquire a slot in the semaphore, supports cancellation token.
        /// </summary>
        public async Task<IDisposable> AcquireAsync(CancellationToken cancellationToken = default)
        {
            await _semaphore.WaitAsync(cancellationToken);
            return new Releaser(_semaphore);
        }

        private class Releaser : IDisposable
        {
            private readonly SemaphoreSlim _semaphore;
            public Releaser(SemaphoreSlim semaphore) => _semaphore = semaphore;
            public void Dispose() => _semaphore.Release();
        }

        public async ValueTask DisposeAsync()
        {
            if (_browser != null) await _browser.DisposeAsync();
            _browser = null;
            _playwright = null;
        }
    }
}
