using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace PxWeb.UnitTests.Cache
{
    [TestClass]
    public class PxCacheTests
    {
        [TestMethod]
        public async Task Get_WhenReadMoreOftenThanTheLifetime_StillExpires()
        {
            var cache = new PxCache(new Mock<ILogger<PxCache>>().Object);
            var lifetime = TimeSpan.FromMilliseconds(500);
            cache.Set("key", "value", lifetime);

            // Never waits a whole lifetime between two reads.
            var expired = false;
            var time = Stopwatch.StartNew();
            while (!expired && time.Elapsed < lifetime * 6)
            {
                await Task.Delay(25);
                expired = cache.Get<string>("key") is null;
            }

            Assert.IsTrue(expired, $"Still cached after {time.Elapsed.TotalMilliseconds:F0} ms with a lifetime of {lifetime.TotalMilliseconds} ms.");
        }
    }
}
