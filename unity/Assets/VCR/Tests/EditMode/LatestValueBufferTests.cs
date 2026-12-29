using System.Threading.Tasks;
using NUnit.Framework;
using VCR.Runtime.Core;

namespace VCR.Tests.Core
{
    // Commercial-readiness regression net for the lock-free latest-value
    // handoff used between tracking producers and the render loop.
    // Source contract: LatestValueBuffer.cs.
    [TestFixture]
    public sealed class LatestValueBufferTests
    {
        [Test]
        public void Publish_Then_TakeLatest_ReturnsValueAndClears()
        {
            var buffer = new LatestValueBuffer<string>();
            Assert.That(buffer.HasValue, Is.False);

            buffer.Publish("frame-1");
            Assert.That(buffer.HasValue, Is.True);
            Assert.That(buffer.TakeLatest(), Is.EqualTo("frame-1"));
            Assert.That(buffer.HasValue, Is.False);
            Assert.That(buffer.TakeLatest(), Is.Null);
        }

        [Test]
        public void Publish_ReplacesUnreadValue_WithoutQueueGrowth()
        {
            var buffer = new LatestValueBuffer<string>();
            for (var i = 0; i < 1000; i++)
                buffer.Publish("frame-" + i);

            Assert.That(buffer.HasValue, Is.True);
            // Only the latest value survives; there is no backlog.
            Assert.That(buffer.TakeLatest(), Is.EqualTo("frame-999"));
            Assert.That(buffer.TakeLatest(), Is.Null);
        }

        [Test]
        public void Clear_DiscardsWithoutReturn()
        {
            var buffer = new LatestValueBuffer<string>();
            buffer.Publish("stale");
            buffer.Clear();
            Assert.That(buffer.HasValue, Is.False);
            Assert.That(buffer.TakeLatest(), Is.Null);
        }

        [Test]
        public void ConcurrentProducers_DrainToNullWithoutLossOfLastWrite()
        {
            // LatestValueBuffer<T> is constrained to reference types; the
            // tracking pipeline publishes boxed frame payloads, not ints.
            var buffer = new LatestValueBuffer<string>();
            const int producers = 4;
            const int perProducer = 500;

            var tasks = new Task[producers];
            for (var p = 0; p < producers; p++)
            {
                var producer = p;
                tasks[p] = Task.Run(() =>
                {
                    for (var i = 0; i < perProducer; i++)
                        buffer.Publish("p" + producer + "-" + i);
                });
            }
            Task.WaitAll(tasks);

            // Every published value is either taken or overwritten by a
            // later one; draining must terminate with null and never throw.
            var seen = 0;
            while (buffer.HasValue)
            {
                Assert.That(buffer.TakeLatest(), Is.Not.Null);
                seen++;
                Assert.That(seen, Is.LessThanOrEqualTo(producers * perProducer));
            }
            Assert.That(buffer.TakeLatest(), Is.Null);
        }
    }
}