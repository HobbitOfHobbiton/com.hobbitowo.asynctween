# AsyncTween

Small, awaitable tweens for Unity projects that already run on [UniTask](https://github.com/Cysharp/UniTask).

If your game flow is written as `async` methods with cancellation tokens, a tween should be one more thing you `await`. AsyncTween drives a callback over time, returns a `UniTask<bool>`, and takes the same `CancellationToken` as the rest of your code.
<p>I don't expect anyone actually using it, that's more for my personal use on game jams

```csharp
public async UniTask Show(CancellationToken token)
{
    if (!await AsyncTween.Value(0f, 1f, 0.3f, a => group.alpha = a, token))
        return; // cancelled

    await LoadContent(token);
}
```

Use it for ramps that belong to your logic: blend and IK weights, volume weights, fades, timers with progress. It is not a replacement for a full tween library: there are no sequences, loops or built-in easing presets. Sequencing is `await`, parallel tweens are `UniTask.WhenAll`, and easing is an `AnimationCurve`.

## Installation

Requires Unity 6000.0 or newer.

In **Window > Package Manager**, choose **+ > Install package from git URL** and add these in order:

1. UniTask, which Unity can't fetch for you from a git package:
   ```
   https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask
   ```
2. AsyncTween:
   ```
   https://github.com/HobbitOfHobbiton/com.hobbitowo.asynctween.git#v0.1.0
   ```

If your code uses assembly definitions, reference `Hobbitowo.AsyncTween` and `UniTask`. The namespace is `Hobbitowo.Async`.

## Tweens

| Method | The callback receives |
|---|---|
| `AsyncTween.Progress01(duration, onUpdate)` | progress from 0 to 1 |
| `AsyncTween.Value(from, to, duration, onValue)` | an interpolated `float`, `Vector2`, `Vector3`, `Quaternion` (slerp) or `Color` |
| `AsyncTween.Curve(curve, duration, onValue)` | the `AnimationCurve` evaluated from 0 to 1 |
| `AsyncTween.Gradient(gradient, duration, onColor)` | the `Gradient` evaluated from 0 to 1 |

Each one also takes optional `AsyncTweenSettings` and a `CancellationToken`.

### What you can rely on

- The first callback is exactly the start value, and it runs before the method returns (unless you set a delay).
- A tween that completes ends with exactly one callback at the final value, so you never need to set it again afterwards.
- Progress never goes backwards and never leaves the 0 to 1 range.
- With a duration of zero or less, you get one callback with the final value.
- An exception in the callback reaches whoever awaits the tween.

## Cancellation

The result tells you what happened: `true` means the tween completed, `false` means it was cancelled. `CancelBehaviour` decides what else cancelling does:

| Behaviour | Last callback | Awaiting it |
|---|---|---|
| `Stop` (default) | none, the last value stays | returns `false` |
| `Complete` | one more, with the final value | returns `false` |
| `Throw` | none, the last value stays | throws `OperationCanceledException` |

A running tween notices the cancellation on its next player loop step, not inside `Cancel()`.

In a `MonoBehaviour`, pass `destroyCancellationToken` so the tween ends with the object. Avoid combining it with `Complete` if the callback touches that object, because the last callback would run after it was destroyed.

### Restarting a tween

For effects that can be triggered again while they are still running, `RetriggerableCancellationTokenSource` cancels the previous run and gives you a token for the new one:

```csharp
public class HitFlash : MonoBehaviour
{
    [SerializeField] private Volume volume;
    [SerializeField] private AnimationCurve weight;

    private readonly RetriggerableCancellationTokenSource flash = new();

    public void Play() =>
        AsyncTween.Curve(weight, 0.4f, w => volume.weight = w, flash.Retrigger(destroyCancellationToken)).Forget();

    private void OnDestroy() => flash.Dispose();
}
```

It works for any cancellable async call, not only tweens.

## Settings

```csharp
var settings = AsyncTweenSettings.Default
    .WithDelay(0.2f)
    .WithUnscaledTime() // keeps running at Time.timeScale = 0, e.g. in a pause menu
    .WithTiming(PlayerLoopTiming.LastUpdate)
    .WithCancelBehaviour(AsyncTweenCancelBehaviour.Complete);

await AsyncTween.Progress01(0.5f, t => panel.localScale = Vector3.one * t, settings, token);
```

Settings are an immutable struct, so you can keep one in a `static readonly` field and share it.

## License

[Apache-2.0](LICENSE)
