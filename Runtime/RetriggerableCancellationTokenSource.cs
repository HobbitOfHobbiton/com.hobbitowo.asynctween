using System;
using System.Threading;

namespace Hobbitowo.Async
{
    /// <summary>
    /// Owns one CancellationTokenSource that gets cancelled, disposed, and replaced on every
    /// <see cref="Retrigger"/> call. Replaces the cancel/dispose/create-linked-source boilerplate
    /// needed to restart an in-flight <see cref="AsyncTween"/> (or any cancellable async call)
    /// whenever it's triggered again, e.g. on repeated hits.
    /// </summary>
    public sealed class RetriggerableCancellationTokenSource : IDisposable
    {
        private CancellationTokenSource cts;

        /// <summary>Cancels+disposes the previous run (if any) and starts a new one, optionally linked to <paramref name="linkTo"/>.</summary>
        public CancellationToken Retrigger(CancellationToken linkTo = default)
        {
            cts?.Cancel();
            cts?.Dispose();
            cts = linkTo.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(linkTo)
                : new CancellationTokenSource();
            return cts.Token;
        }

        /// <summary>Cancels the current run, if any, without starting a new one.</summary>
        public void Cancel() => cts?.Cancel();

        public void Dispose()
        {
            cts?.Cancel();
            cts?.Dispose();
            cts = null;
        }
    }
}
