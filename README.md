# Utilities
Utilities is a utility package designed to streamline common tasks in Unity projects. It offers various helper functions for tasks like transforming objects, calculating time, animating canvas groups, sorting lists, and more. This package is aimed at making Unity development faster and easier by providing essential tools right out of the box.

## Features
Utilities offers the following capabilities:
* Transform Extensions: Convenient methods to set position axes, rotate towards targets and find nested children of GameObjects.
* FPS Display: A simple on-screen FPS counter to monitor performance in the editor and in builds.
* Canvas Group Animation: Smoothly animate the alpha of a CanvasGroup over time.
* List Utilities: Functions for shuffling and sorting lists.
* Time Calculation: Tools to measure elapsed time during development.
* Editor Tools: Create new tags in the Unity editor.
* AI Agent Skill: A Claude skill (`Skills~/unity-utilities`) that teaches AI coding assistants how to use every utility correctly (see [Using with AI assistants](#using-with-ai-assistants-claude-skill)).

## Getting Started
Install via UPM with git URL

`https://github.com/Emre-Emiroglu/Utilities.git`

To install a specific version, append its tag, e.g. `https://github.com/Emre-Emiroglu/Utilities.git#Utilities-1.1.0`.

Or download the `.unitypackage` from the [Releases](https://github.com/Emre-Emiroglu/Utilities/releases) page and import it via *Assets → Import Package → Custom Package*. It is installed under `Assets/Utilities/`.

Clone the repository
```bash
git clone https://github.com/Emre-Emiroglu/Utilities.git
```
This project is developed using Unity version 6000.2.6f2.

## Usage
* Transform Extensions: You can use various extension methods to manipulate the position and rotation of a transform.
    ```csharp
    transform.SetAxes(x: 1f, y: 2f, z: 3f, local: false);
    transform.LookAtWithAxis(target: target, axis: Vector3.up, angleOffset: 45f);
    transform.LookAtGradually(target: target, axis: Vector3.right, maxRadiansDelta: 3f * Time.deltaTime, stableUpVector: false);
    Transform child = transform.FindRecursive(name: "Child", includeInactive: false);
    ```
    `angleOffset` is in degrees; `maxRadiansDelta` is in radians per call, so scale it by `Time.deltaTime`. Cache `FindRecursive` results instead of calling it every frame.

* Fps Display: Enable the FPS display to monitor performance. Configure Show, Rect (screen pixels) and Update Interval in the Inspector.
    ```csharp
    FpsDisplay fpsDisplay = new GameObject("FpsDisplay").AddComponent<FpsDisplay>();
    ```

* Canvas Group Alpha Animation: Animate the alpha of a CanvasGroup over time (scaled time; a duration of 0 or less sets the alpha immediately).
    ```csharp
    StartCoroutine(RuntimeUtilities.SetCanvasGroupAlpha(canvasGroup, 0f, 1f));
    ```

* List Utilities: Shuffle or bubble sort a list with built-in functions. Both work in place and return the same list instance; pass a copy to keep the original order.
    ```csharp
    List<int> shuffledList = RuntimeUtilities.Shuffle(list);
    IList<int> sortedList = RuntimeUtilities.BubbleSort(list);
    ```

* Time Calculation: Measure time elapsed in your project.
    ```csharp
    TimeCalculator.StartTimer();
    // Your code...
    float elapsedTime = TimeCalculator.StopTimer("Task 1 "); // logs "Task 1 TIME::<seconds>"
    ```

* Text Formatting: Shorten big numbers and format durations.
    ```csharp
    string coins = TextFormatter.FormatNumber(1500000); // "1.5M" (uses the current culture's decimal separator)
    string time = TextFormatter.FormatTime(3661, TimeFormattingTypes.MinutesSeconds); // "61:01"
    ```

* Editor Tools: Create a tag in the Unity editor (editor code only, e.g. in an `Editor` folder).
    ```csharp
    EditorUtilities.CreateTag("NewTag");
    ```

## Using with AI assistants (Claude Skill)
The package ships an [Agent Skill](https://docs.claude.com/en/docs/agents-and-tools/agent-skills/overview) in
`Skills~/unity-utilities/` that teaches AI coding assistants (Claude Code, Claude.ai, etc.) which utility fits a need,
how each one really behaves (in-place list operations, scaled time, culture-dependent formatting, editor-only code),
how to write the project-side code around it and how to troubleshoot common problems.
(The `~` suffix makes Unity ignore the folder, so it adds nothing to your project build.)

The skill contains:
- `SKILL.md` – rules, utility selection table, quick reference, workflow and troubleshooting
- `references/api.md` – every type and member with exact behaviour, defaults, edge cases, time-scale and allocation notes
- `references/examples.md` – complete examples (coin HUD, MVMC currency controller, round timer, panel fader and pause menu, card deck and spawn points, turret, dev overlay, tag setup menu, tests)
- `templates/` – starting points for a formatted label, a fading panel and an editor project setup menu

**Claude Code** – copy the folder into your Unity project's skills directory:

```bash
mkdir -p .claude/skills && cp -r Packages/com.emreemiroglu.utilities/Skills~/unity-utilities .claude/skills/
```

If the package was installed via git URL, it lives in `Library/PackageCache/com.emreemiroglu.utilities@<hash>/` instead;
or clone this repository and copy the folder from there. Use `~/.claude/skills/` to make it available in all projects.

> **Installed from a `.unitypackage`?** The skill is not included there: Unity does not import or export folders ending
> with `~`. Copy `Skills~/unity-utilities` from this repository instead.

**Claude.ai / Claude Desktop** – zip the `unity-utilities` folder and upload it under *Settings → Capabilities → Skills*.

Then just ask, e.g. *"Show the coin count as 1.5k / 2.3M"*, *"Add a 90 second round timer label"*,
*"Fade the pause menu in and out while the game is paused"* or *"Make the turret turn towards the player and find its muzzle"*.

## Roadmap
Planned features for upcoming versions are listed in [ROADMAP.md](ROADMAP.md).

## Acknowledgments
Special thanks to the Unity community for their invaluable resources and tools.

For more information, visit the GitHub repository.
