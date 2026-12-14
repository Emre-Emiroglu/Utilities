# Utilities API reference

Package: `com.emreemiroglu.utilities` · Unity 6000.2+ · Main thread only (everything touches
`UnityEngine` objects, `Time` or `UnityEngine.Random`).

| Assembly | Platforms | Auto-referenced | Namespace | Types |
|---|---|---|---|---|
| `Utilities.Runtime` | all | yes | `Utilities.Runtime` | `TextFormatter`, `TimeFormattingTypes`, `RuntimeUtilities`, `Extensions`, `TimeCalculator`, `FpsDisplay` |
| `Utilities.Editor` | Editor only | yes | `Utilities.Editor` | `EditorUtilities` |

## Contents
- [TextFormatter](#textformatter)
- [TimeFormattingTypes](#timeformattingtypes)
- [RuntimeUtilities](#runtimeutilities)
- [Extensions (Transform)](#extensions-transform)
- [TimeCalculator](#timecalculator)
- [FpsDisplay](#fpsdisplay)
- [EditorUtilities](#editorutilities)
- [Time scale and allocations](#time-scale-and-allocations)
- [Extending without editing the package](#extending-without-editing-the-package)
- [Testing](#testing)

## TextFormatter

`public static class TextFormatter`

### `string FormatNumber(int num)`

Shortens with a suffix; uses `double.ToString(format)` with the **current culture** (decimal separator
`,` on e.g. `tr-TR`, `de-DE`, `fr-FR`). Rounded to the shown decimals; trailing zeros are dropped.

| Range of `num` | Format | Examples (invariant culture) |
|---|---|---|
| `< 1 000` (incl. **all negatives**) | `num.ToString()` | `999` → `"999"`, `-1500` → `"-1500"` |
| `1 000 – 9 999` | `num / 1000` as `0.#k` | `1000` → `"1k"`, `1500` → `"1.5k"` |
| `10 000 – 99 999` | `0.##k` | `12340` → `"12.34k"`, `10000` → `"10k"` |
| `100 000 – 999 999` | `0.#k` | `123400` → `"123.4k"`, `999999` → `"1000k"` |
| `1 000 000 – 99 999 999` | `num / 1e6` as `0.##M` | `1500000` → `"1.5M"`, `1230000` → `"1.23M"` |
| `100 000 000 – 999 999 999` | `0.#M` | `123400000` → `"123.4M"` |
| `≥ 1 000 000 000` | `num / 1e9` as `0.#B` | `int.MaxValue` → `"2.1B"` |

Edge cases:
- `int` only. A `long` doesn't compile without a cast; `(int)` overflow wraps to negative → no suffix.
- Values right below a band edge round up inside the band: `9999` → `"10k"`, `999999` → `"1000k"`, `99999999` → `"100M"`.
- Lower-case `k`, upper-case `M`/`B`. No space.

### `string FormatTime(double totalSecond, TimeFormattingTypes timeFormattingType = DaysHoursMinutesSeconds, bool withMilliSeconds = false)`

Builds `TimeSpan.FromSeconds(totalSecond)` and joins two-digit groups with `:`.

| `timeFormattingType` | Groups | `3661` → | `93600` (26 h) → |
|---|---|---|---|
| `DaysHoursMinutesSeconds` (default) | `dd:hh:mm:ss` | `"00:01:01:01"` | `"01:02:00:00"` |
| `HoursMinutesSeconds` | `hh:mm:ss` | `"01:01:01"` | `"26:00:00"` |
| `MinutesSeconds` | `mm:ss` | `"61:01"` | `"1560:00"` |
| `Seconds` | `ss` | `"3661"` | `"93600"` |

- **1.1.0+**: the first (largest) shown group carries the whole duration (`TotalHours` / `TotalMinutes` /
  `TotalSeconds`, truncated). **1.0.0** dropped the higher units instead (`3661` as `MinutesSeconds` → `"01:01"`,
  `75` as `Seconds` → `"15"`).
- Groups use `{n:00}`: at least two digits, more when needed (`"100"` days, `"1560"` minutes).
- `withMilliSeconds: true` appends `:` + **hundredths** of a second, two digits:
  `(int)(totalSecond * 100) % 100`. `65.5` → `"01:05:50"` (`MinutesSeconds`). Truncated, not rounded.
- Seconds are truncated too (`59.9` → `"59"`); a countdown usually wants `Mathf.Ceil(remaining)` before formatting.
- Negative input gives negative groups (`"00:-01:-05"`-like output). Clamp to `0` first.
- `TimeSpan.FromSeconds` throws `OverflowException` for `NaN`/`±Infinity` or > ~10 675 199 days.
- Allocates a string per call. For a per-frame label, only reformat when the shown second changes.

## TimeFormattingTypes

`public enum TimeFormattingTypes { DaysHoursMinutesSeconds, HoursMinutesSeconds, MinutesSeconds, Seconds }`
Serializable — expose it as a `[SerializeField]` field to choose the format in the Inspector.

## RuntimeUtilities

`public static class RuntimeUtilities`

### `IEnumerator SetCanvasGroupAlpha(CanvasGroup canvasGroup, float targetValue, float duration = 1f)`

| Aspect | Behaviour |
|---|---|
| How to run | `StartCoroutine(RuntimeUtilities.SetCanvasGroupAlpha(group, target, seconds))` on an **active** `MonoBehaviour`. Or `yield return` it from another coroutine. Calling it alone only creates the enumerator. |
| Curve | Linear: `alpha = Mathf.Lerp(startAlpha, targetValue, t)`, `t += Time.deltaTime / duration`, one step per frame; the first step happens immediately when started. Ends exactly at `targetValue` (Lerp clamps `t`). |
| Start value | `canvasGroup.alpha` when the coroutine starts (not when it was created). |
| Time | **Scaled** (`Time.deltaTime`): slower with `timeScale` < 1, frozen at 0. |
| `duration <= 0` | **1.1.0+**: sets `alpha = targetValue` and ends without waiting a frame. 1.0.0: a negative duration never ended. |
| Other properties | Only `alpha`. `interactable`, `blocksRaycasts` and `gameObject.SetActive` are untouched. |
| Overlapping fades | Not prevented — two coroutines on the same group fight. Keep the `Coroutine` and `StopCoroutine` it first. |
| Destroyed group | `MissingReferenceException` on the next frame. Stop the coroutine in `OnDisable`/`OnDestroy` of the owner. |
| Owner disabled | Coroutines stop when the owner's GameObject is deactivated (the fade stays halfway). |
| Inactive owner | `Coroutine couldn't be started because the the game object '<name>' is inactive!` |

### `List<T> Shuffle<T>(List<T> ts)`

Fisher–Yates shuffle **in place** with `UnityEngine.Random.Range(i, count)`; returns the **same**
`List<T>` instance. `null` → `NullReferenceException`; 0 or 1 items → unchanged. Deterministic after
`Random.InitState(seed)` (it shares Unity's global random state). Only `List<T>` (arrays: use
`new List<T>(array)` or write an `IList<T>` overload project-side).

### `IList<int> BubbleSort(IList<int> ts)`

Ascending bubble sort **in place**, always O(n²) (no early exit). Accepts `List<int>` and `int[]`.
Returns the **same** instance typed as `IList<int>` — assigning to `List<int>` is `CS0266`.
`null` → `NullReferenceException`. Descending / other types / large lists → `List<T>.Sort(comparison)`.

## Extensions (Transform)

`public static class Extensions` — extension methods on `UnityEngine.Transform`. (The class name is
generic; if another imported namespace has a static class `Extensions` with the same method
signatures, calls become ambiguous (`CS0121`) — call `Utilities.Runtime.Extensions.SetAxes(t, …)` explicitly.)

### `Transform SetAxes(this Transform transform, float? x = null, float? y = null, float? z = null, bool local = false)`

Copies `position` (or `localPosition` when `local`), replaces the given axes, writes it back.
`null` axes keep their value. Returns the transform (chainable). Use named arguments:
`transform.SetAxes(y: 0f)`. Moving a `Rigidbody` this way teleports it (use `Rigidbody.MovePosition`
for physics movement); a `CharacterController` may overwrite it — disable it around the call.

### `void LookAtWithAxis(this Transform transform, Transform target, Vector3 axis, float angleOffset = 0f)`

`transform.LookAt(target)` (world up), then `transform.Rotate(axis, angleOffset, Space.Self)`.
`angleOffset` is in **degrees**, `axis` is in the object's local space. Use it for models whose
"front" isn't +Z (e.g. `axis = Vector3.up, angleOffset = 90f`). Instant; tilts on all axes (no yaw-only mode).
`target` null → `NullReferenceException`.

### `void LookAtGradually(this Transform transform, Transform target, Vector3 axis, float maxRadiansDelta, bool stableUpVector = false)`

Per call: `dir = target.position - transform.position`;
`newDir = Vector3.RotateTowards(transform.forward, dir, maxRadiansDelta, 0)`;
`transform.rotation = Quaternion.LookRotation(newDir)` (world up, so roll is reset).

- `maxRadiansDelta` is the max turn **per call**, in **radians**: pass `speedRadPerSec * Time.deltaTime`
  (degrees: `speedDegPerSec * Mathf.Deg2Rad * Time.deltaTime`). Larger than the remaining angle → snaps.
- `axis` is used **only** when `stableUpVector` is `true`, which then sets
  `rotation = Quaternion.Euler(axis.normalized * rotation.eulerAngles.magnitude)` — a single-axis rotation
  by the length of the Euler vector. It does not keep the up vector stable; leave it `false`.
- Target at (almost) the same position: there is no direction to turn to — skip the call
  (`(target.position - transform.position).sqrMagnitude < 0.0001f`). A zero direction that reaches
  `Quaternion.LookRotation` (here or in your own code) logs `Look rotation viewing vector is zero`.
- Tilts toward targets above/below. For yaw-only turning flatten the direction (see extensions).

### `Transform FindRecursive(this Transform transform, string name, bool includeInactive = false)`

Iterates `transform.GetComponentsInChildren<Transform>(includeInactive)`: the transform **itself first**,
then all descendants depth-first; returns the first whose `name.Equals(name)` (exact, case-sensitive,
ordinal) or `null`. With `includeInactive: false`, inactive objects and their subtrees are skipped — and
if the transform itself is inactive in the hierarchy, nothing is found. Allocates a `Transform[]` of the
whole subtree per call: cache results (`Awake`), don't call it per frame. Note that instantiated prefabs
keep child names, but the root gets a `"(Clone)"` suffix.

## TimeCalculator

`public static class TimeCalculator`

| Member | Behaviour |
|---|---|
| `const int DayAsSecond = 86400` | Seconds per day. |
| `const int HourAsSecond = 3600` | Seconds per hour. |
| `const int HourAsDay = 24` | Hours per **day** (name reads backwards). |
| `const int SecondAsDay = 60` | Seconds per **minute** (misnamed). |
| `void StartTimer()` | Stores `Time.realtimeSinceStartup` in a single static field. |
| `float StopTimer(string title = "")` | `diff = realtimeSinceStartup - start` (clamped ≥ 0), `Debug.Log(title + "TIME::" + diff)`, returns `diff` in seconds. Does **not** reset — calling it again gives the time since the same start (lap times). |

- One global timer: concurrent or nested measurements overwrite each other.
- Without `StartTimer`, the start is 0 → time since startup (or the previous session's value when
  *Enter Play Mode Options* disable domain reload, since the static field survives).
- `realtimeSinceStartup` is a `float` (precision degrades after many hours) and ignores `timeScale`.
- The log is written in builds too; strip calls or wrap them in `#if UNITY_EDITOR || DEVELOPMENT_BUILD`.

## FpsDisplay

`public sealed class FpsDisplay : MonoBehaviour` — IMGUI (`OnGUI`), works in the editor and in builds.

| Serialized field | Default | Meaning |
|---|---|---|
| `show` | `true` | Draw the label. |
| `rect` | `(960, 540, 128, 64)` | Screen-pixel rect (top-left origin) of the label. The default is the centre of a 1920×1080 screen and **off screen** on smaller Game views/devices. |
| `updateInterval` | `0.5` (range 0–1) | Seconds between refreshes; the value shown is the average FPS over the interval. |

- Label text: `fps.ToString("F2") + "FPS"` → `"59.94FPS"` (current culture → `"59,94FPS"` on some locales).
  Bold, white, default font size, no background.
- **1.1.0+** measures with `Time.unscaledDeltaTime` (correct while paused / in slow motion).
  1.0.0 used scaled time: it froze at `timeScale` 0 and could show `NaN` once after unpausing.
- No code API (fields are private): configure in the Inspector or on a prefab. `AddComponent<FpsDisplay>()`
  works with the defaults. To toggle at runtime, enable/disable the component (`OnGUI` stops when disabled).
- IMGUI costs a little every frame — remove it (or disable the object) in release builds.

## EditorUtilities

`public static class EditorUtilities` in assembly `Utilities.Editor` (Editor platform only).

### `void CreateTag(string tag)`

Loads `ProjectSettings/TagManager.asset`, returns if it can't; returns if `tag` already is in the
**custom** `tags` list; otherwise appends it and applies the change (saved with the project settings).

- Only custom tags are checked: built-in tags (`Untagged`, `Respawn`, `Finish`, `EditorOnly`,
  `MainCamera`, `Player`, `GameController`) are not in that list — don't pass them.
- No validation: empty strings or whitespace are added as-is. Validate first.
- Not undoable from *Edit → Undo*. Creates nothing at runtime/builds (editor assembly only).
- Use it from `MenuItem`s, `[InitializeOnLoad]` setup classes, `AssetPostprocessor`s or editor tests.
  To read the current tags use `UnityEditorInternal.InternalEditorUtility.tags`.

## Time scale and allocations

| Helper | Time source | At `timeScale` 0 | Allocates per call |
|---|---|---|---|
| `SetCanvasGroupAlpha` | `Time.deltaTime` | frozen | enumerator + coroutine |
| `LookAtGradually` | none (per call) — you scale it | caller decides | no |
| `TimeCalculator` | `Time.realtimeSinceStartup` | unaffected | log string |
| `FpsDisplay` (1.1.0+) | `Time.unscaledDeltaTime` | unaffected | label string each `OnGUI` |
| `FormatNumber` / `FormatTime` | — | — | result string |
| `FindRecursive` | — | — | `Transform[]` of the subtree |

## Extending without editing the package

Write these in the user's project:

```csharp
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Utilities.Runtime;

public static class UtilitiesProjectExtensions
{
    /// FormatNumber with a dot as decimal separator on every device.
    public static string FormatNumberInvariant(int value)
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            return TextFormatter.FormatNumber(value);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// FormatNumber that also shortens negative values ("-1.5k").
    public static string FormatSignedNumber(int value) =>
        value < 0 && value != int.MinValue
            ? "-" + TextFormatter.FormatNumber(-value)
            : TextFormatter.FormatNumber(value);

    /// Countdown text: never negative, rounds up so "00:01" shows until the timer really ends.
    public static string FormatCountdown(float remainingSeconds,
        TimeFormattingTypes type = TimeFormattingTypes.MinutesSeconds) =>
        TextFormatter.FormatTime(Mathf.Ceil(Mathf.Max(0f, remainingSeconds)), type);

    /// Unscaled, linear CanvasGroup fade (works while Time.timeScale is 0, e.g. pause menus).
    public static IEnumerator SetCanvasGroupAlphaUnscaled(CanvasGroup canvasGroup, float targetValue, float duration)
    {
        float startValue = canvasGroup.alpha;

        if (duration <= 0f)
        {
            canvasGroup.alpha = targetValue;
            yield break;
        }

        for (float t = 0f; t < 1f;)
        {
            t += Time.unscaledDeltaTime / duration;
            canvasGroup.alpha = Mathf.Lerp(startValue, targetValue, t);
            yield return null;
        }
    }

    /// Shuffled copy; the source keeps its order.
    public static List<T> ShuffledCopy<T>(IEnumerable<T> source) => RuntimeUtilities.Shuffle(new List<T>(source));

    /// Yaw-only gradual turn (turrets, NPCs on flat ground), frame-rate independent.
    public static void TurnTowardsFlat(this Transform transform, Vector3 targetPosition, float degreesPerSecond)
    {
        Vector3 direction = targetPosition - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction),
            degreesPerSecond * Time.deltaTime);
    }
}
```

Nested or overlapping timings: `System.Diagnostics.Stopwatch` per measurement (or `Unity.Profiling.ProfilerMarker`).
A `long` number formatter or a uGUI/TMP FPS counter: write a separate small class in the project.

## Testing

Test asmdef `references`: `Utilities.Runtime` (+ `Utilities.Editor` for `CreateTag`),
`UnityEngine.TestRunner`, `UnityEditor.TestRunner`; `precompiledReferences`: `nunit.framework.dll`;
`defineConstraints`: `UNITY_INCLUDE_TESTS`; `overrideReferences: true`; EditMode asmdefs include only the Editor platform.

- **EditMode:** `TextFormatter`, `Shuffle`, `BubbleSort` (pure logic). Set
  `CultureInfo.CurrentCulture = CultureInfo.InvariantCulture` in `[SetUp]`, restore it in `[TearDown]`.
  `Shuffle`: assert `AreEquivalent` (same items) and `AreSame` (same instance); for an exact order call
  `Random.InitState(seed)` first (the order for a seed may change between Unity versions — don't hard-code it).
- **PlayMode (`[UnityTest]`):** `SetCanvasGroupAlpha` (`yield return` the enumerator directly),
  `TimeCalculator` (`WaitForSecondsRealtime`, generous bounds), transform extensions.
  `duration <= 0` can be checked synchronously: `Assert.IsFalse(fade.MoveNext())`.
- `CreateTag` touches the real project settings — test it only if the user wants that, and remove the tag afterwards.
- Destroy every created `GameObject` (`Object.Destroy` in PlayMode, `Object.DestroyImmediate` in EditMode).
