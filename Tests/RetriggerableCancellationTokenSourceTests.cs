using System.Threading;
using Hobbitowo.Async;
using NUnit.Framework;

namespace Hobbitowo.Async.Tests
{
    public class RetriggerableCancellationTokenSourceTests
    {
        [Test]
        public void Retrigger_FirstCall_ReturnsLiveToken()
        {
            var retrigger = new RetriggerableCancellationTokenSource();
            var token = retrigger.Retrigger();
            Assert.IsFalse(token.IsCancellationRequested);
        }

        [Test]
        public void Retrigger_SecondCall_CancelsPreviousToken()
        {
            var retrigger = new RetriggerableCancellationTokenSource();
            var first = retrigger.Retrigger();
            var second = retrigger.Retrigger();
            Assert.IsTrue(first.IsCancellationRequested);
            Assert.IsFalse(second.IsCancellationRequested);
        }

        [Test]
        public void Retrigger_LinkedToCancelledParent_ReturnsAlreadyCancelledToken()
        {
            using var parent = new CancellationTokenSource();
            parent.Cancel();
            var retrigger = new RetriggerableCancellationTokenSource();
            var token = retrigger.Retrigger(parent.Token);
            Assert.IsTrue(token.IsCancellationRequested);
        }

        [Test]
        public void Retrigger_LinkedToParent_CancelsWhenParentCancels()
        {
            using var parent = new CancellationTokenSource();
            var retrigger = new RetriggerableCancellationTokenSource();
            var token = retrigger.Retrigger(parent.Token);
            parent.Cancel();
            Assert.IsTrue(token.IsCancellationRequested);
        }

        [Test]
        public void Cancel_WithoutRetrigger_DoesNotThrow()
        {
            var retrigger = new RetriggerableCancellationTokenSource();
            Assert.DoesNotThrow(() => retrigger.Cancel());
        }

        [Test]
        public void Dispose_CancelsCurrentToken()
        {
            var retrigger = new RetriggerableCancellationTokenSource();
            var token = retrigger.Retrigger();
            retrigger.Dispose();
            Assert.IsTrue(token.IsCancellationRequested);
        }
    }
}
