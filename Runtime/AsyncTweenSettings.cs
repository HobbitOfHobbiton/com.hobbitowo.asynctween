using Cysharp.Threading.Tasks;

namespace Hobbitowo.Async
{
    /// <summary>
    /// How a running <see cref="AsyncTween"/> reacts when its CancellationToken fires.
    /// </summary>
    public enum AsyncTweenCancelBehaviour : byte
    {
        /// <summary>Stop immediately; the last applied value stays; the task returns false.</summary>
        Stop = 0,
        /// <summary>Invoke the callback with the final (t = 1) value once, then return false.</summary>
        Complete = 1,
        /// <summary>Throw <see cref="System.OperationCanceledException"/> (standard TAP semantics).</summary>
        Throw = 2
    }

    /// <summary>
    /// Optional behaviour of an <see cref="AsyncTween"/>. Defaults: no delay, scaled time,
    /// <see cref="PlayerLoopTiming.Update"/>, <see cref="AsyncTweenCancelBehaviour.Stop"/>.
    /// </summary>
    public readonly struct AsyncTweenSettings
    {
        public static readonly AsyncTweenSettings Default = new();

        public readonly float Delay;
        public readonly bool UnscaledTime;
        public readonly PlayerLoopTiming Timing;
        public readonly AsyncTweenCancelBehaviour CancelBehaviour;

        public AsyncTweenSettings(
            float delay = 0f,
            bool unscaledTime = false,
            PlayerLoopTiming timing = PlayerLoopTiming.Update,
            AsyncTweenCancelBehaviour cancelBehaviour = AsyncTweenCancelBehaviour.Stop)
        {
            Delay = delay;
            UnscaledTime = unscaledTime;
            Timing = timing;
            CancelBehaviour = cancelBehaviour;
        }

        public AsyncTweenSettings WithDelay(float delay) =>
            new(delay, UnscaledTime, Timing, CancelBehaviour);

        public AsyncTweenSettings WithUnscaledTime(bool unscaled = true) =>
            new(Delay, unscaled, Timing, CancelBehaviour);

        /// <remarks>
        /// <see cref="PlayerLoopTiming.FixedUpdate"/> is valid: Time.deltaTime read inside the
        /// FixedUpdate phase returns the fixed delta, so the internal accumulator stays correct.
        /// </remarks>
        public AsyncTweenSettings WithTiming(PlayerLoopTiming timing) =>
            new(Delay, UnscaledTime, timing, CancelBehaviour);

        public AsyncTweenSettings WithCancelBehaviour(AsyncTweenCancelBehaviour behaviour) =>
            new(Delay, UnscaledTime, Timing, behaviour);
    }
}