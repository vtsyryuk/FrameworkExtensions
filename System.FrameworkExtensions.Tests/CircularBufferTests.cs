using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace System.FrameworkExtensions.Tests
{
    [TestFixture]
    public sealed class CircularBufferTests
    {
        [Test]
        public void FullBufferKeepsNewestItemsInOrder()
        {
            var buffer = new CircularBuffer<int>(2);
            buffer.Enqueue(1);
            buffer.Enqueue(2);
            buffer.Enqueue(3);

            CollectionAssert.AreEqual(new[] { 2, 3 }, buffer.ToList());
            int item = 0;
            Assert.IsTrue(buffer.Dequeue(ref item));
            Assert.AreEqual(2, item);
            Assert.IsTrue(buffer.Dequeue(ref item));
            Assert.AreEqual(3, item);
            Assert.IsFalse(buffer.Dequeue(ref item));
        }

        [Test]
        public void InvalidCapacityIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CircularBuffer<int>(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SpscQueue<int>(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SpscQueue<int>(3));
        }
    }
}
