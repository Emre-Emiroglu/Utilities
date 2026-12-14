# Utilities Roadmap

Planned work after **1.1.0**. Items are grouped by target version; minor versions (1.x) stay
backward compatible, breaking changes wait for 2.0. Order inside a group is the suggested priority.

## 1.2.0 — Formatting

- `TextFormatter.FormatNumber`: `long` overload, `IFormatProvider` / invariant-culture option, shortened negative values.
- `TextFormatter.FormatTime`: `TimeSpan` overload, option to clamp negative values, real milliseconds (three digits) next to the current hundredths.

## 1.3.0 — Time and coroutines

- `RuntimeUtilities.SetCanvasGroupAlpha`: unscaled-time option, optional easing curve, option to toggle `interactable` / `blocksRaycasts`.
- `TimeCalculator`: named/independent timers (e.g. `using (TimeCalculator.Measure("Load"))`), optional logging; correctly named constants (`MinuteAsSecond`, `DayAsHour`) next to the old ones.
- `FpsDisplay`: code API (`Show`, `SetRect`), anchoring to a screen corner, font size and background options.

## 1.4.0 — Collections and transforms

- `Shuffle` / `BubbleSort`: `IList<T>` overloads, copying variants, `System.Random` parameter for deterministic shuffles.
- `LookAtGradually`: replace the `stableUpVector` math with a real yaw-only / custom-up mode; degrees-per-second overload.
- `FindRecursive`: non-allocating search, option to skip the root.
- `EditorUtilities`: create layers and sorting layers; validate tag names.

## 2.0.0 — Breaking changes (only when needed)

- Remove the misnamed `TimeCalculator` constants (`HourAsDay`, `SecondAsDay`).
- Rename `Extensions` to `TransformExtensions` to avoid clashes with other `Extensions` classes.

## Ongoing

- Keep the AI agent skill (`Skills~/unity-utilities`) in sync with every API change.
- Add evaluation prompts for the skill (currency HUD, round timer, pause menu fade, turret, tag setup) and check them on each release.
- Continuous integration running Edit/Play Mode tests (e.g. GameCI).
