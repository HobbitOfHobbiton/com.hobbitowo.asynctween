using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Hobbitowo.Async
{
    /// <summary>
    /// UniTask-based tween primitives for logic-driven ramps (blend weights, IK weights, timers).
    /// Contract: the callback receives t = 0 on the first frame, clamped monotonic ratios in between,
    /// and exactly one final t = 1 invoke; the task then completes with <c>true</c>.
    /// Cancellation is deterministic and controlled by <see cref="AsyncTweenSettings.CancelBehaviour"/>.
    /// Pass the owning component's <c>destroyCancellationToken</c> to tie a tween to object lifetime.
    /// For plain waits use <c>UniTask.Delay</c> (with <c>DelayType.DeltaTime</c>/<c>UnscaledDeltaTime</c>)
    /// and <c>UniTask.DelayFrame</c> — there are no wrappers for them here.
    /// </summary>
    public static class AsyncTween
    {
        /// <summary>Drives <paramref name="onUpdate"/> with a clamped 0→1 ratio over <paramref name="duration"/> seconds.</summary>
        /// <returns><c>true</c> if the tween ran to completion, <c>false</c> if cancelled under Stop/Complete.</returns>
        public static UniTask<bool> Progress01(float duration, Action<float> onUpdate, CancellationToken token = default) =>
            Progress01(duration, onUpdate, AsyncTweenSettings.Default, token);

        public static UniTask<bool> Progress01(float duration, Action<float> onUpdate, AsyncTweenSettings settings, CancellationToken token = default)
        {
            if (onUpdate == null) throw new ArgumentNullException(nameof(onUpdate));
            return Run<float, RatioEvaluator>(default, duration, onUpdate, settings, token);
        }

        /// <summary>Evaluates <paramref name="curve"/> over normalized time. Final invoke is <c>curve.Evaluate(1)</c>.</summary>
        public static UniTask<bool> Curve(AnimationCurve curve, float duration, Action<float> onValue, CancellationToken token = default) =>
            Curve(curve, duration, onValue, AsyncTweenSettings.Default, token);

        public static UniTask<bool> Curve(AnimationCurve curve, float duration, Action<float> onValue, AsyncTweenSettings settings, CancellationToken token = default)
        {
            if (curve == null) throw new ArgumentNullException(nameof(curve));
            if (onValue == null) throw new ArgumentNullException(nameof(onValue));
            return Run<float, CurveEvaluator>(new CurveEvaluator(curve), duration, onValue, settings, token);
        }

        /// <summary>Evaluates <paramref name="gradient"/> over normalized time. Final invoke is <c>gradient.Evaluate(1)</c>.</summary>
        public static UniTask<bool> Gradient(Gradient gradient, float duration, Action<Color> onColor, CancellationToken token = default) =>
            Gradient(gradient, duration, onColor, AsyncTweenSettings.Default, token);

        public static UniTask<bool> Gradient(Gradient gradient, float duration, Action<Color> onColor, AsyncTweenSettings settings, CancellationToken token = default)
        {
            if (gradient == null) throw new ArgumentNullException(nameof(gradient));
            if (onColor == null) throw new ArgumentNullException(nameof(onColor));
            return Run<Color, GradientEvaluator>(new GradientEvaluator(gradient), duration, onColor, settings, token);
        }

        public static UniTask<bool> Value(float from, float to, float duration, Action<float> onValue, CancellationToken token = default) =>
            Value(from, to, duration, onValue, AsyncTweenSettings.Default, token);

        public static UniTask<bool> Value(float from, float to, float duration, Action<float> onValue, AsyncTweenSettings settings, CancellationToken token = default)
        {
            if (onValue == null) throw new ArgumentNullException(nameof(onValue));
            return Run<float, FloatEvaluator>(new FloatEvaluator(from, to), duration, onValue, settings, token);
        }

        public static UniTask<bool> Value(Vector2 from, Vector2 to, float duration, Action<Vector2> onValue, CancellationToken token = default) =>
            Value(from, to, duration, onValue, AsyncTweenSettings.Default, token);

        public static UniTask<bool> Value(Vector2 from, Vector2 to, float duration, Action<Vector2> onValue, AsyncTweenSettings settings, CancellationToken token = default)
        {
            if (onValue == null) throw new ArgumentNullException(nameof(onValue));
            return Run<Vector2, Vector2Evaluator>(new Vector2Evaluator(from, to), duration, onValue, settings, token);
        }

        public static UniTask<bool> Value(Vector3 from, Vector3 to, float duration, Action<Vector3> onValue, CancellationToken token = default) =>
            Value(from, to, duration, onValue, AsyncTweenSettings.Default, token);

        public static UniTask<bool> Value(Vector3 from, Vector3 to, float duration, Action<Vector3> onValue, AsyncTweenSettings settings, CancellationToken token = default)
        {
            if (onValue == null) throw new ArgumentNullException(nameof(onValue));
            return Run<Vector3, Vector3Evaluator>(new Vector3Evaluator(from, to), duration, onValue, settings, token);
        }

        /// <summary>Spherically interpolates between two rotations.</summary>
        public static UniTask<bool> Value(Quaternion from, Quaternion to, float duration, Action<Quaternion> onValue, CancellationToken token = default) =>
            Value(from, to, duration, onValue, AsyncTweenSettings.Default, token);

        public static UniTask<bool> Value(Quaternion from, Quaternion to, float duration, Action<Quaternion> onValue, AsyncTweenSettings settings, CancellationToken token = default)
        {
            if (onValue == null) throw new ArgumentNullException(nameof(onValue));
            return Run<Quaternion, QuaternionEvaluator>(new QuaternionEvaluator(from, to), duration, onValue, settings, token);
        }

        public static UniTask<bool> Value(Color from, Color to, float duration, Action<Color> onValue, CancellationToken token = default) =>
            Value(from, to, duration, onValue, AsyncTweenSettings.Default, token);

        public static UniTask<bool> Value(Color from, Color to, float duration, Action<Color> onValue, AsyncTweenSettings settings, CancellationToken token = default)
        {
            if (onValue == null) throw new ArgumentNullException(nameof(onValue));
            return Run<Color, ColorEvaluator>(new ColorEvaluator(from, to), duration, onValue, settings, token);
        }

        private static async UniTask<bool> Run<T, TEvaluator>(TEvaluator evaluator, float duration, Action<T> onValue,
            AsyncTweenSettings settings, CancellationToken token)
            where TEvaluator : struct, IEvaluator<T>
        {
            if (token.IsCancellationRequested)
                return HandleCancel<T, TEvaluator>(evaluator, onValue, settings.CancelBehaviour, token);

            if (settings.Delay > 0f)
            {
                var delayType = settings.UnscaledTime ? DelayType.UnscaledDeltaTime : DelayType.DeltaTime;
                var cancelled = await UniTask.Delay(TimeSpan.FromSeconds(settings.Delay), delayType, settings.Timing, token)
                    .SuppressCancellationThrow();
                if (cancelled)
                    return HandleCancel<T, TEvaluator>(evaluator, onValue, settings.CancelBehaviour, token);
            }

            // !(duration > 0) also catches NaN.
            if (!(duration > 0f))
            {
                onValue(evaluator.Evaluate(1f));
                return true;
            }

            onValue(evaluator.Evaluate(0f));

            var elapsed = 0f;
            while (true)
            {
                var cancelled = await UniTask.Yield(settings.Timing, token).SuppressCancellationThrow();
                if (cancelled)
                    return HandleCancel<T, TEvaluator>(evaluator, onValue, settings.CancelBehaviour, token);

                elapsed += settings.UnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
                if (elapsed >= duration)
                {
                    onValue(evaluator.Evaluate(1f));
                    return true;
                }

                onValue(evaluator.Evaluate(elapsed / duration));
            }
        }

        private static bool HandleCancel<T, TEvaluator>(TEvaluator evaluator, Action<T> onValue,
            AsyncTweenCancelBehaviour behaviour, CancellationToken token)
            where TEvaluator : struct, IEvaluator<T>
        {
            switch (behaviour)
            {
                case AsyncTweenCancelBehaviour.Complete:
                    onValue(evaluator.Evaluate(1f));
                    return false;
                case AsyncTweenCancelBehaviour.Throw:
                    throw new OperationCanceledException(token);
                default:
                    return false;
            }
        }

        private interface IEvaluator<out T>
        {
            T Evaluate(float t01);
        }

        private readonly struct RatioEvaluator : IEvaluator<float>
        {
            public float Evaluate(float t01) => t01;
        }

        private readonly struct CurveEvaluator : IEvaluator<float>
        {
            private readonly AnimationCurve curve;
            public CurveEvaluator(AnimationCurve curve) => this.curve = curve;
            public float Evaluate(float t01) => curve.Evaluate(t01);
        }

        private readonly struct GradientEvaluator : IEvaluator<Color>
        {
            private readonly Gradient gradient;
            public GradientEvaluator(Gradient gradient) => this.gradient = gradient;
            public Color Evaluate(float t01) => gradient.Evaluate(t01);
        }

        private readonly struct FloatEvaluator : IEvaluator<float>
        {
            private readonly float from, to;
            public FloatEvaluator(float from, float to) { this.from = from; this.to = to; }
            public float Evaluate(float t01) => Mathf.Lerp(from, to, t01);
        }

        private readonly struct Vector2Evaluator : IEvaluator<Vector2>
        {
            private readonly Vector2 from, to;
            public Vector2Evaluator(Vector2 from, Vector2 to) { this.from = from; this.to = to; }
            public Vector2 Evaluate(float t01) => Vector2.Lerp(from, to, t01);
        }

        private readonly struct Vector3Evaluator : IEvaluator<Vector3>
        {
            private readonly Vector3 from, to;
            public Vector3Evaluator(Vector3 from, Vector3 to) { this.from = from; this.to = to; }
            public Vector3 Evaluate(float t01) => Vector3.Lerp(from, to, t01);
        }

        private readonly struct QuaternionEvaluator : IEvaluator<Quaternion>
        {
            private readonly Quaternion from, to;
            public QuaternionEvaluator(Quaternion from, Quaternion to) { this.from = from; this.to = to; }
            public Quaternion Evaluate(float t01) => Quaternion.Slerp(from, to, t01);
        }

        private readonly struct ColorEvaluator : IEvaluator<Color>
        {
            private readonly Color from, to;
            public ColorEvaluator(Color from, Color to) { this.from = from; this.to = to; }
            public Color Evaluate(float t01) => Color.Lerp(from, to, t01);
        }
    }
}