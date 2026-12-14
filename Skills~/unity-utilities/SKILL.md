---
name: unity-utilities
description: Use the Utilities package (com.emreemiroglu.utilities) correctly in a Unity project. Use whenever the user wants to show big numbers in short form (1.5k, 2.3M, 1.2B) for coins/score/damage, format a duration as a timer/clock string (dd:hh:mm:ss, mm:ss, with hundredths), fade a UI panel in or out with a CanvasGroup coroutine, shuffle a list (deck, spawn points, loot) or sort ints, measure how long code takes, show an on-screen FPS counter, set a single position axis of a transform, make a turret/enemy/camera look at a target instantly or gradually, find a deeply nested child by name, or create a tag from an editor script. Also use when debugging CS0246/CS0234 for 'Utilities' (missing asmdef reference or a project namespace that is also called Utilities), CS0266 on BubbleSort, "1,5M" instead of "1.5M", a timer string that drops hours ("01:01" for 61 minutes), a fade that never finishes or freezes while paused, "Coroutine couldn't be started because the the game object is inactive", "Look rotation viewing vector is zero", "Tag: X is not defined", an FPS label that is not visible, or UnityEditor errors in a build, and whenever the code references TextFormatter, FormatNumber, FormatTime, TimeFormattingTypes, RuntimeUtilities, SetCanvasGroupAlpha, Shuffle, BubbleSort, TimeCalculator, StartTimer, StopTimer, FpsDisplay, SetAxes, LookAtWithAxis, LookAtGradually, FindRecursive, EditorUtilities, CreateTag or the Utilities.Runtime / Utilities.Editor namespaces.
---

# Unity Utilities

Utilities (`com.emreemiroglu.utilities`, Unity 6000.2+) is a small set of static helpers and one
component, split into two assemblies:

| Type | Kind | Namespace / assembly | What it does |
|---|---|---|---|
| `TextFormatter` | static class | `Utilities.Runtime` | `FormatNumber(int)` → `"1.5k"`, `"2.35M"`, `"2.1B"`; `FormatTime(seconds, TimeFormattingTypes, withMilliSeconds)` → `"01:05"`, `"00:01:01:01"` |
| `TimeFormattingTypes` | enum | `Utilities.Runtime` | `DaysHoursMinutesSeconds`, `HoursMinutesSeconds`, `MinutesSeconds`, `Seconds` |
| `RuntimeUtilities` | static class | `Utilities.Runtime` | `SetCanvasGroupAlpha` fade coroutine, in-place `Shuffle<T>(List<T>)`, in-place `BubbleSort(IList<int>)` |
| `Extensions` | static class (`Transform` extensions) | `Utilities.Runtime` | `SetAxes`, `LookAtWithAxis`, `LookAtGradually`, `FindRecursive` |
| `TimeCalculator` | static class | `Utilities.Runtime` | One global stopwatch (`StartTimer` / `StopTimer`) that logs and returns seconds; time constants |
| `FpsDisplay` | `MonoBehaviour` | `Utilities.Runtime` | IMGUI label with the average FPS, configured in the Inspector |
| `EditorUtilities` | static class, **editor only** | `Utilities.Editor` (assembly `Utilities.Editor`) | `CreateTag(string)` adds a tag to the Tag Manager |

Your job with this skill: decide whether one of these helpers fits (or say plain Unity/C# is
better), call it **the way it actually behaves** (several of them work in place, use scaled time
or depend on the culture), write the project-side code around it, and tell the user which editor
steps remain.

## Hard rules

1. **Check installation and assembly references first.**
   - Installed? Look for `com.emreemiroglu.utilities` in `Packages/manifest.json`
     (or `Packages/packages-lock.json`), or for `Assets/Utilities/` when imported as a `.unitypackage`.
     If missing, tell the user to add it via *Package Manager → Add package from git URL* →
     `https://github.com/Emre-Emiroglu/Utilities.git`.
   - `Utilities.Runtime` and `Utilities.Editor` are auto-referenced, so `Assembly-CSharp` (and
     `Assembly-CSharp-Editor`) see them. Code in its **own asmdef** must list `"Utilities.Runtime"`
     (and, for editor asmdefs, `"Utilities.Editor"`) in `references`, otherwise
     `CS0246: The type or namespace name 'Utilities' could not be found`.
   - asmdefs that reference by GUID (`"GUID:041b19db3e061a8428b32b4169b71274"` is the git/UPM
     `Utilities.Runtime`) break when the package is switched to the `.unitypackage`, which ships
     the assembly with another GUID — re-add the reference in the asmdef Inspector after switching.
   - Put `using Utilities.Runtime;` at the **top of the file, outside the namespace**. Many projects
     have their own `…Utilities` namespace (e.g. `MyGame.Runtime.Utilities.Extensions`); inside
     `namespace MyGame.Runtime.X`, a qualified `Utilities.Runtime.TextFormatter` binds to the
     project's namespace → `CS0234 … 'Runtime' does not exist in the namespace 'MyGame.Runtime.Utilities'`.
     Use `global::Utilities.Runtime.TextFormatter` when a qualified name is needed.
2. **Never edit the package.** It is read-only under `Packages/` / `Library/PackageCache/`.
   Missing behaviour → a project-side wrapper or extension method
   (see `references/api.md#extending-without-editing-the-package`).
3. **`Shuffle` and `BubbleSort` work in place and return the same instance.** The list you pass
   is changed. Copy first (`new List<T>(source)`) when the original order must survive.
   `BubbleSort` returns `IList<int>`, so `List<int> sorted = RuntimeUtilities.BubbleSort(list);`
   does not compile (`CS0266`) — just call it and keep using `list`. It is O(n²) and int-only:
   for anything bigger or non-int use `List<T>.Sort` / LINQ `OrderBy`.
4. **`SetCanvasGroupAlpha` is a coroutine on scaled time.** It must be started with
   `StartCoroutine(...)` on an **active** `MonoBehaviour`; calling it without `StartCoroutine`
   does nothing. It uses `Time.deltaTime`, so it **freezes while `Time.timeScale` is 0** — never use
   it for a pause menu (write the unscaled wrapper from `references/api.md`). It only changes
   `alpha`: set `interactable` / `blocksRaycasts` yourself, and stop the previous fade before starting
   a new one on the same group (keep the `Coroutine` handle).
5. **`FormatNumber` uses the current culture.** On a Turkish, German, French… machine/phone it returns
   `"1,5M"`. If the UI must always show a dot, format with `CultureInfo.InvariantCulture` around the call
   (see api.md). It takes `int` only (no `long`), and negatives are **not** shortened (`-1500` → `"-1500"`).
6. **`FormatTime` digits:** the last group is **hundredths** of a second (two digits), not milliseconds.
   Since 1.1.0 the largest shown unit carries the whole duration (`3661` s as `MinutesSeconds` →
   `"61:01"`); before 1.1.0 higher units were dropped (`"01:01"`). Clamp negative values to 0 first.
7. **`TimeCalculator` is one global stopwatch.** A second `StartTimer()` overwrites the first, so
   it can't time nested/overlapping sections; `StopTimer` always writes `Debug.Log` (also in builds).
   For anything beyond a quick measurement use `System.Diagnostics.Stopwatch` or the Profiler.
   Its constants `HourAsDay = 24` (hours per day) and `SecondAsDay = 60` (seconds per minute) are
   misnamed — use their values, don't trust the names.
8. **Editor code stays in editor assemblies.** `EditorUtilities` lives in the editor-only
   `Utilities.Editor` assembly; call it from an `Editor/` folder, an editor asmdef or
   `#if UNITY_EDITOR`, never from game code (build errors: `CS0246 'UnityEditor'` / `'Editor'`).
   Tags must exist **before** play mode uses them (`CompareTag`, `gameObject.tag = …`).
9. **Follow the package's code style** in code you write next to it — `sealed` classes,
   `[SerializeField] private` fields with getters, `_camelCase` private fields, `#region` blocks
   (`Fields`, `Getters`, `Core`, `Executes`, `Updates`), XML `<summary>` docs — unless the project
   clearly uses another style; then match the project.

## Which helper?

| The user wants… | Use | Not this when… |
|---|---|---|
| Coin / score / damage numbers as `1.5k`, `12.34k`, `2.35M` | `TextFormatter.FormatNumber` | Value can exceed `int.MaxValue` or be negative and still needs shortening → write a `long` formatter project-side |
| Countdown / race / play-time text | `TextFormatter.FormatTime` + `TimeFormattingTypes` | Localised formats ("1 h 5 min") → `TimeSpan` + your own strings |
| Fade a panel, splash screen, popup | `RuntimeUtilities.SetCanvasGroupAlpha` | Game is paused (`timeScale` 0) or easing/sequencing is needed → unscaled wrapper or a tween library |
| Shuffle a deck, spawn points, quiz answers | `RuntimeUtilities.Shuffle` | The original order must stay → copy first |
| Sort a few ints (high scores) | `RuntimeUtilities.BubbleSort` | Large lists / other types / descending → `List<T>.Sort` |
| "How long does this take?" during development | `TimeCalculator` | Nested timings, production telemetry → `Stopwatch` / `ProfilerMarker` |
| FPS on screen in a dev build | `FpsDisplay` | Detailed profiling → Profiler; uGUI/TMP styling → own script |
| Move only one axis (snap to ground height, lock z in 2.5D) | `transform.SetAxes(y: 0f)` | — |
| Turret/billboard/enemy looks at a target (+ fixed model offset) | `LookAtWithAxis` (instant) / `LookAtGradually` (per frame) | Rotation should stay on one plane (yaw only) → flatten the direction yourself (see api.md) |
| Find `"Muzzle"` somewhere under a prefab | `transform.FindRecursive("Muzzle")` | Called every frame → cache it in `Awake`, or use a `[SerializeField]` reference |
| Ensure tags exist (editor tooling, project setup) | `EditorUtilities.CreateTag` | At runtime — tags can't be created in a build |

## Quick reference

```csharp
using System.Collections.Generic;
using Utilities.Runtime;
using UnityEngine;

// Numbers (current culture!)
TextFormatter.FormatNumber(999);          // "999"
TextFormatter.FormatNumber(1500);         // "1.5k"
TextFormatter.FormatNumber(12340);        // "12.34k"
TextFormatter.FormatNumber(1500000);      // "1.5M"
TextFormatter.FormatNumber(int.MaxValue); // "2.1B"

// Durations
TextFormatter.FormatTime(3661);                                           // "00:01:01:01" (dd:hh:mm:ss)
TextFormatter.FormatTime(3661, TimeFormattingTypes.HoursMinutesSeconds);  // "01:01:01"
TextFormatter.FormatTime(65.5, TimeFormattingTypes.MinutesSeconds, true); // "01:05:50"  (hundredths)

// Fade (scaled time, on an active MonoBehaviour)
_fade = StartCoroutine(RuntimeUtilities.SetCanvasGroupAlpha(canvasGroup, 1f, 0.25f));

// Lists — in place, same instance returned
RuntimeUtilities.Shuffle(deck);
RuntimeUtilities.BubbleSort(scores);      // List<int> or int[]

// Transform
transform.SetAxes(y: 0f);                                    // world position, only y changes
transform.SetAxes(x: 0f, local: true);                       // localPosition
turret.LookAtWithAxis(target, Vector3.up, 90f);              // look, then rotate 90° (degrees) around local up
head.LookAtGradually(target, Vector3.up, 3f * Time.deltaTime); // radians per call → scale by deltaTime
Transform muzzle = transform.FindRecursive("Muzzle", includeInactive: true);

// Quick timing (one global timer)
TimeCalculator.StartTimer();
BuildLevel();
float seconds = TimeCalculator.StopTimer("BuildLevel ");     // logs "BuildLevel TIME::0.0123"
```

`FpsDisplay`: add the component to any scene object and set **Show**, **Rect** (screen pixels,
default `x 960, y 540, w 128, h 64` — off screen below 960×540) and **Update Interval** in the
Inspector. There is no code API.

`EditorUtilities.CreateTag("Enemy")`: editor code only; no-op if the tag already exists.

Full member tables and edge cases: `references/api.md`. Complete, game-ready examples
(currency HUD, MVMC controller, race timer, panel fades, card deck, turret, dev overlay,
project setup menu item, tests): `references/examples.md`. Starting points: `templates/`.

## Workflow

1. **Understand the need** and pick the helper from the table above. If none fits (or the gotcha
   in the "Not this when…" column applies), say so and write plain Unity/C# instead.
2. **Check installation / asmdef / namespace** (rule 1) and the exact semantics in
   `references/api.md` — especially in place vs. copy, scaled vs. unscaled time and culture.
3. **Write the project-side code** (from `templates/` or `references/examples.md`): keep `Coroutine`
   handles, cache `FindRecursive` results, scale `LookAtGradually` by `Time.deltaTime`, copy lists
   when needed. Put it in the user's folder structure and namespace.
4. **List the editor steps** the user must do — e.g. add `FpsDisplay` and set its Rect, assign the
   `CanvasGroup` / `TMP_Text` references, put editor scripts in an `Editor` folder or editor asmdef,
   create tags before entering play mode.
5. **Test** if asked: formatting, shuffling and sorting in EditMode; coroutines, transforms and
   `TimeCalculator` in PlayMode (see `references/api.md#testing`).

## Troubleshooting

| Symptom | Cause → fix |
|---|---|
| `CS0246 … 'Utilities' could not be found` | Package not installed, or the user's asmdef lacks `Utilities.Runtime` (editor asmdef: `Utilities.Editor`). |
| `CS0234 … 'Runtime' does not exist in the namespace '….Utilities'` | The project has its own `Utilities` namespace. Move `using Utilities.Runtime;` above the `namespace` line or write `global::Utilities.Runtime`. |
| asmdef reference shows *Missing Reference* after switching git URL ↔ `.unitypackage` | GUID reference to the other install's assembly. Remove and re-add `Utilities.Runtime` in the asmdef Inspector. |
| `CS0266 Cannot implicitly convert type 'IList<int>' to 'List<int>'` | `BubbleSort` returns `IList<int>`. It sorts in place — ignore the return value or declare `IList<int>`. |
| Original list order is lost / two lists change together | `Shuffle` / `BubbleSort` change the passed list. Pass a copy. |
| `"1,5M"` instead of `"1.5M"` (or tests fail on some machines) | `FormatNumber` uses `CultureInfo.CurrentCulture`. Wrap with the invariant culture (api.md) or accept the localised separator. |
| `"1000k"` / `"1000M"` | Rounding at the band edge (999 999 → `1000k`). Accept, or format project-side. |
| Negative number not shortened | `FormatNumber` only shortens values ≥ 1000. Format `Mathf.Abs(value)` and prefix `-`. |
| Timer shows `01:01` for 61 minutes | Package < 1.1.0 drops units above the largest shown one. Update, or use `HoursMinutesSeconds`. |
| Timer shows odd values like `00:-01:-05` | Negative seconds. `Mathf.Max(0f, remaining)` before formatting. |
| Last two digits look wrong as "milliseconds" | They are hundredths (`65.5` → `…:50`). |
| Fade never finishes while the game is paused | Scaled time: `Time.deltaTime` is 0 at `timeScale` 0. Use the unscaled wrapper from api.md. |
| `Coroutine couldn't be started because the the game object '…' is inactive!` | `StartCoroutine` on an inactive object (often the panel being faded in). Start it on an always-active owner, or activate first. |
| Fade does nothing | Called `RuntimeUtilities.SetCanvasGroupAlpha(...)` without `StartCoroutine`, or another fade/animator writes `alpha` too — stop the previous `Coroutine`. |
| Fade before 1.1.0 never ended with a negative duration | Fixed in 1.1.0 (≤ 0 sets the alpha at once). Update or guard the duration. |
| `MissingReferenceException` during a fade | The `CanvasGroup` was destroyed while fading. Stop the coroutine in `OnDisable`. |
| `Look rotation viewing vector is zero` | A zero direction reached `Quaternion.LookRotation` — target at the same position as the looker, or a flattened (y = 0) direction straight above/below. Skip the look call when `(target.position - transform.position).sqrMagnitude` is ~0. |
| `LookAtGradually` speed depends on frame rate / snaps instantly | `maxRadiansDelta` is per call, in **radians**. Pass `radiansPerSecond * Time.deltaTime`. |
| `LookAtGradually` with `stableUpVector: true` gives strange rotations | It replaces the rotation with `Euler(axis.normalized * eulerAngles.magnitude)`, not a real "keep up" constraint. Keep it `false`; flatten the target direction yourself for yaw-only turning. |
| `LookAtWithAxis` offset looks 57× too big/small | `angleOffset` is in **degrees** (unlike `LookAtGradually`'s radians). |
| `FindRecursive` returns the object itself / the wrong child | It searches the transform itself first, then depth-first; exact, case-sensitive `name`. Use unique names. |
| Frame spikes / GC from `FindRecursive` | Allocates an array of all children per call. Cache the result. |
| `TimeCalculator` results are nonsense | Another `StartTimer()` ran in between (one global timer), or `StopTimer` without `StartTimer` (measures since startup). |
| Log reads `"Task 1TIME::0.5"` | `StopTimer` concatenates the title directly. End the title with a space or colon. |
| FPS label not visible | **Show** off, **Rect** outside the Game view (default x 960 / y 540), white text on a white background, or the object is inactive. |
| FPS froze while paused / showed `NaN` after unpausing (< 1.1.0) | 1.0.0 used scaled time; fixed in 1.1.0. |
| `CS0246 'UnityEditor'` / `'Utilities.Editor'` when building | Editor code in a runtime assembly. Move it to an `Editor` folder / editor asmdef or wrap in `#if UNITY_EDITOR`. |
| `Tag: Enemy is not defined.` | The tag was never created. Run `EditorUtilities.CreateTag("Enemy")` from an editor script (or the Tag Manager) before play mode. |

## Tests

The package ships EditMode tests (`TextFormatter`, `Shuffle`, `BubbleSort`) and PlayMode tests
(`SetCanvasGroupAlpha`, `TimeCalculator`, `SetAxes`, `LookAtWithAxis`, `LookAtGradually`,
`FindRecursive`). Test asmdefs must reference `Utilities.Runtime` (plus `UnityEngine.TestRunner`,
`UnityEditor.TestRunner`, `nunit.framework.dll`, define constraint `UNITY_INCLUDE_TESTS`).
Set `CultureInfo.CurrentCulture = CultureInfo.InvariantCulture` in `[SetUp]` (and restore it in
`[TearDown]`) before asserting `FormatNumber` strings. Destroy every `GameObject` you create.
Don't assert that `Shuffle` changed the order — a shuffle may legitimately return the same order;
assert the same elements (`CollectionAssert.AreEquivalent`) instead, or seed `Random.InitState`.
