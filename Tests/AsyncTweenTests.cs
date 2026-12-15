using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Hobbitowo.Async;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hobbitowo.Async.Tests
{
    public class AsyncTweenTests
    {
        private const float ShortDuration = 0.1f;

        [SetUp]
        public void SetUp() => Time.timeScale = 1f;

        [TearDown]
        public void TearDown() => Time.timeScale = 1f;

        [UnityTest]
        public IEnumerator Progress01_FirstInvokeIsZero() => UniTask.ToCoroutine(async () =>
        {
            var recorded = new List<float>();
            await AsyncTween.Progress01(ShortDuration, recorded.Add);
            Assert.AreEqual(0f, recorded[0]);
        });

        [UnityTest]
        public IEnumerator Progress01_FinalInvokeIsExactlyOne_Once() => UniTask.ToCoroutine(async () =>
        {
            var recorded = new List<float>();
            var completed = await AsyncTween.Progress01(ShortDuration, recorded.Add);
            Assert.IsTrue(completed);
            Assert.AreEqual(1f, recorded[^1]);
            Assert.AreEqual(1, recorded.FindAll(r => r == 1f).Count);
        });

        [UnityTest]
        public IEnumerator Progress01_RatiosClampedAndMonotonic() => UniTask.ToCoroutine(async () =>
        {
            var recorded = new List<float>();
            await AsyncTween.Progress01(Time.deltaTime * 3f, recorded.Add);
            for (var i = 0; i < recorded.Count; i++)
            {
                Assert.That(recorded[i], Is.InRange(0f, 1f));
                if (i > 0) Assert.GreaterOrEqual(recorded[i], recorded[i - 1]);
            }
        });

        [UnityTest]
        public IEnumerator Progress01_ZeroDuration_SingleFinalInvoke_ReturnsTrue() => UniTask.ToCoroutine(async () =>
        {
            var recorded = new List<float>();
            var completed = await AsyncTween.Progress01(0f, recorded.Add);
            Assert.IsTrue(completed);
            CollectionAssert.AreEqual(new[] { 1f }, recorded);
        });

        [UnityTest]
        public IEnumerator Progress01_NegativeDuration_BehavesAsZero() => UniTask.ToCoroutine(async () =>
        {
            var recorded = new List<float>();
            var completed = await AsyncTween.Progress01(-5f, recorded.Add);
            Assert.IsTrue(completed);
            CollectionAssert.AreEqual(new[] { 1f }, recorded);
        });

        [UnityTest]
        public IEnumerator Progress01_Delay_NoInvokesUntilDelayElapsed() => UniTask.ToCoroutine(async () =>
        {
            var recorded = new List<float>();
            var settings = AsyncTweenSettings.Default.WithDelay(0.15f).WithUnscaledTime();
            var task = AsyncTween.Progress01(ShortDuration, recorded.Add, settings);
            await UniTask.Delay(TimeSpan.FromSeconds(0.05f), DelayType.UnscaledDeltaTime);
            Assert.IsEmpty(recorded);
            await task;
            Assert.AreEqual(0f, recorded[0]);
            Assert.AreEqual(1f, recorded[^1]);
        });

        [UnityTest]
        public IEnumerator Progress01_CancelStop_ReturnsFalse_NeverInvokesOne() => UniTask.ToCoroutine(async () =>
        {
            using var cts = new CancellationTokenSource();
            var recorded = new List<float>();
            var task = AsyncTween.Progress01(10f, recorded.Add, cts.Token);
            await UniTask.DelayFrame(3);
            cts.Cancel();
            var completed = await task;
            Assert.IsFalse(completed);
            Assert.IsFalse(recorded.Contains(1f));
        });

        [UnityTest]
        public IEnumerator Progress01_CancelComplete_InvokesOneOnce_ReturnsFalse() => UniTask.ToCoroutine(async () =>
        {
            using var cts = new CancellationTokenSource();
            var recorded = new List<float>();
            var settings = AsyncTweenSettings.Default.WithCancelBehaviour(AsyncTweenCancelBehaviour.Complete);
            var task = AsyncTween.Progress01(10f, recorded.Add, settings, cts.Token);
            await UniTask.DelayFrame(3);
            cts.Cancel();
            var completed = await task;
            Assert.IsFalse(completed);
            Assert.AreEqual(1f, recorded[^1]);
            Assert.AreEqual(1, recorded.FindAll(r => r == 1f).Count);
        });

        [UnityTest]
        public IEnumerator Progress01_CancelThrow_ThrowsOperationCanceled() => UniTask.ToCoroutine(async () =>
        {
            using var cts = new CancellationTokenSource();
            var settings = AsyncTweenSettings.Default.WithCancelBehaviour(AsyncTweenCancelBehaviour.Throw);
            var task = AsyncTween.Progress01(10f, _ => { }, settings, cts.Token);
            await UniTask.DelayFrame(3);
            cts.Cancel();
            var threw = false;
            try { await task; }
            catch (OperationCanceledException) { threw = true; }
            Assert.IsTrue(threw);
        });

        [UnityTest]
        public IEnumerator Progress01_PreCancelledToken_Stop_NoInvokes_ReturnsFalse() => UniTask.ToCoroutine(async () =>
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            var recorded = new List<float>();
            var completed = await AsyncTween.Progress01(ShortDuration, recorded.Add, cts.Token);
            Assert.IsFalse(completed);
            Assert.IsEmpty(recorded);
        });

        [UnityTest]
        public IEnumerator Progress01_UnscaledTime_CompletesWithTimeScaleZero() => UniTask.ToCoroutine(async () =>
        {
            Time.timeScale = 0f;
            var recorded = new List<float>();
            var completed = await AsyncTween.Progress01(ShortDuration, recorded.Add,
                AsyncTweenSettings.Default.WithUnscaledTime());
            Assert.IsTrue(completed);
            Assert.AreEqual(1f, recorded[^1]);
        });

        [Test]
        public void Progress01_NullOnUpdate_ThrowsSynchronously() =>
            Assert.Throws<ArgumentNullException>(() => AsyncTween.Progress01(ShortDuration, null));

        [UnityTest]
        public IEnumerator Progress01_OnUpdateException_FaultsTask_NotSwallowed() => UniTask.ToCoroutine(async () =>
        {
            var threw = false;
            try
            {
                await AsyncTween.Progress01(ShortDuration, _ => throw new InvalidOperationException("boom"));
            }
            catch (InvalidOperationException e)
            {
                threw = true;
                Assert.AreEqual("boom", e.Message);
            }
            Assert.IsTrue(threw);
        });

        [UnityTest]
        public IEnumerator Curve_FinalValueIsCurveEvaluatedAtOne() => UniTask.ToCoroutine(async () =>
        {
            // Curve ending at 2 proves the final invoke is curve.Evaluate(1), not a raw 1.
            var curve = AnimationCurve.Linear(0f, 0f, 1f, 2f);
            var recorded = new List<float>();
            await AsyncTween.Curve(curve, ShortDuration, recorded.Add);
            Assert.AreEqual(2f, recorded[^1], 0.0001f);
        });

        [UnityTest]
        public IEnumerator Gradient_FinalValueIsGradientAtOne() => UniTask.ToCoroutine(async () =>
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.black, 0f), new GradientColorKey(Color.red, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            Color last = default;
            await AsyncTween.Gradient(gradient, ShortDuration, c => last = c);
            Assert.AreEqual(Color.red, last);
        });

        [UnityTest]
        public IEnumerator Value_Float_StartsAtFrom_EndsExactlyAtTo() => UniTask.ToCoroutine(async () =>
        {
            var recorded = new List<float>();
            await AsyncTween.Value(3f, 7f, ShortDuration, recorded.Add);
            Assert.AreEqual(3f, recorded[0]);
            Assert.AreEqual(7f, recorded[^1]);
        });

        [UnityTest]
        public IEnumerator Value_Quaternion_EndsAtTarget() => UniTask.ToCoroutine(async () =>
        {
            var from = Quaternion.identity;
            var to = Quaternion.Euler(0f, 90f, 0f);
            Quaternion last = default;
            await AsyncTween.Value(from, to, ShortDuration, q => last = q);
            Assert.Less(Quaternion.Angle(last, to), 0.01f);
        });
    }
}
