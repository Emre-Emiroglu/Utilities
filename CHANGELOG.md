## [1.1.0] - 2026-12-14

### Added
- **Claude Agent Skill** (`Skills~/unity-utilities`): teaches AI assistants which utility fits a need, how each one really behaves (in-place list operations, scaled time, culture-dependent formatting, editor-only code), how to write the code around it and how to troubleshoot common problems
  - `SKILL.md`: rules, utility selection table, quick reference, workflow and troubleshooting table
  - `references/api.md`: every type and member with exact behaviour, defaults, edge cases, time-scale and allocation notes
  - `references/examples.md`: complete, game-oriented examples (coin HUD, MVMC currency controller, round timer, panel fader and pause menu, card deck and spawn points, turret, dev overlay, tag setup menu, tests)
  - `templates/`: starting points for a formatted label, a fading panel and an editor project setup menu
- README section on using the package with AI assistants (the skill is not part of the `.unitypackage`; copy it from the repository)
- README: install instructions for a specific version tag and for the `.unitypackage`; `TextFormatter` usage
- `ROADMAP.md` with planned features
- Edit Mode tests for `FormatNumber` thresholds, `FormatTime` formats and hundredths, in-place `Shuffle` / `BubbleSort`; Play Mode test for `SetCanvasGroupAlpha` with a zero or negative duration
- Edit Mode tests run with the invariant culture, so they also pass on machines whose decimal separator is a comma

### Changed
- `TextFormatter.FormatTime`: the largest shown unit now carries the whole duration (e.g. 3661 seconds as `MinutesSeconds` is `61:01`)
- `FpsDisplay`: measures with unscaled time, so the value stays correct while the game is paused or in slow motion
- XML docs of `Shuffle` and `BubbleSort` state that they work in place and return the same list

### Fixed
- `TextFormatter.FormatTime`: `HoursMinutesSeconds`, `MinutesSeconds` and `Seconds` dropped the units above the largest shown one (3661 seconds as `MinutesSeconds` was `01:01`)
- `RuntimeUtilities.SetCanvasGroupAlpha`: a negative duration never finished; a duration of 0 or less now sets the alpha immediately
- `FpsDisplay`: froze while `Time.timeScale` was 0 and could show `NaN` after unpausing
- README: `BubbleSort` example assigned the result to `List<int>` (does not compile; it returns `IList<int>`); missing semicolons in the Transform examples; Transform extensions don't change scale; the FPS display also works in builds
- `.unitypackage`: editor and test assembly definitions now reference the Runtime assembly shipped in the package (in 1.0.0 they pointed to a missing GUID, so they did not compile)

### Removed
- N/A

## [1.0.0] - 2026-01-29

### Added
- TextFormatter utility for formatting numbers and time durations.
- Extensions for Transform manipulation (SetAxes, LookAtWithAxis, LookAtGradually, FindRecursive).
- RuntimeUtilities with CanvasGroup alpha control, list shuffling and sorting.
- TimeCalculator for performance measurement.
- FPS Display component for monitoring performance.
- EditorUtilities with tag creation functionality.
- Unit tests for all utility functions.

### Changed
- N/A

### Fixed
- N/A

### Removed
- N/A