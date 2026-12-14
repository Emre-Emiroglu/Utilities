# Utilities examples

Complete, copy-ready examples (package 1.1.0+). Each one lists the **editor steps** that cannot
be done from code — always pass these on to the user. UI examples use TextMeshPro (`TMPro`);
swap in whatever the project uses.

## Contents
- [1. Coin HUD with short numbers](#1-coin-hud-with-short-numbers)
- [2. Currency controller in an MVMC project](#2-currency-controller-in-an-mvmc-project)
- [3. Round timer label](#3-round-timer-label)
- [4. Panel fader (and a pause menu that fades while paused)](#4-panel-fader-and-a-pause-menu-that-fades-while-paused)
- [5. Card deck, random spawn points and a high-score table](#5-card-deck-random-spawn-points-and-a-high-score-table)
- [6. Turret: find the parts, turn gradually, fire](#6-turret-find-the-parts-turn-gradually-fire)
- [7. Lock an axis / snap to ground height](#7-lock-an-axis--snap-to-ground-height)
- [8. Development overlay: FPS counter and load timing](#8-development-overlay-fps-counter-and-load-timing)
- [9. Editor: project setup menu that creates tags](#9-editor-project-setup-menu-that-creates-tags)
- [10. Tests](#10-tests)

## 1. Coin HUD with short numbers

Editor steps: on the HUD object add `CoinCounterView`, assign the `TMP_Text`. Call `SetCoins` from
whatever owns the coin value.

```csharp
using System.Globalization;
using TMPro;
using UnityEngine;
using Utilities.Runtime;

public sealed class CoinCounterView : MonoBehaviour
{
    #region Fields
    [Header("Coin Counter View Fields")]
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private bool alwaysUseDot = true;   // "1.5k" on every device instead of "1,5k" on tr-TR/de-DE
    private int _shownCoins = -1;
    #endregion

    #region Executes
    public void SetCoins(int coins)
    {
        if (coins == _shownCoins)
            return;   // FormatNumber allocates a string; only format on change

        _shownCoins = coins;
        coinText.SetText(alwaysUseDot ? FormatInvariant(coins) : TextFormatter.FormatNumber(coins));
    }

    private static string FormatInvariant(int value)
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
    #endregion
}
```

## 2. Currency controller in an MVMC project

Real-world pattern (ModelViewMediatorController + Utilities): a controller refreshes every currency
text through `FormatNumber`. The model/view/settings types are the project's own.

```csharp
using System.Collections.Generic;
using ModelViewMediatorController.Runtime;
using TMPro;
using UnityEngine;
using Utilities.Runtime;   // top of the file: the project may have its own "…Utilities" namespace

public enum CurrencyTypes { Coin, Gem }

[CreateAssetMenu(fileName = "CurrencySettings", menuName = "Game/Currency Settings")]
public sealed class CurrencySettings : ScriptableObject { }

public sealed class CurrencyModel : Model<CurrencySettings>
{
    #region ReadonlyFields
    private readonly Dictionary<CurrencyTypes, int> _values = new() { { CurrencyTypes.Coin, 0 }, { CurrencyTypes.Gem, 0 } };
    #endregion

    #region Getters
    public IReadOnlyDictionary<CurrencyTypes, int> Values => _values;
    #endregion

    #region Constructor
    public CurrencyModel(CurrencySettings settings) : base(settings) => LoadData();
    #endregion

    #region Executes
    public void Add(CurrencyTypes type, int amount)
    {
        _values[type] += amount;
        SaveData();
    }
    public override void LoadData()
    {
        foreach (CurrencyTypes type in new List<CurrencyTypes>(_values.Keys))
            _values[type] = PlayerPrefs.GetInt(type.ToString(), 0);
    }
    public override void SaveData()
    {
        foreach (KeyValuePair<CurrencyTypes, int> pair in _values)
            PlayerPrefs.SetInt(pair.Key.ToString(), pair.Value);
    }
    #endregion
}

public sealed class CurrencyView : View
{
    #region Fields
    [Header("Currency View Fields")]
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private TMP_Text gemText;
    #endregion

    #region Getters
    public TMP_Text GetText(CurrencyTypes type) => type == CurrencyTypes.Coin ? coinText : gemText;
    #endregion
}

public sealed class CurrencyDisplayController : Controller<CurrencyModel, CurrencySettings, CurrencyView>
{
    #region Constructor
    public CurrencyDisplayController(CurrencyModel model, CurrencyView view) : base(model, view) { }
    #endregion

    #region Executes
    /// <param name="parameters">[0] CurrencyTypes, [1] bool all</param>
    public override void Execute(params object[] parameters)
    {
        CurrencyTypes currencyType = (CurrencyTypes)parameters[0];
        bool all = (bool)parameters[1];

        if (all)
            foreach (KeyValuePair<CurrencyTypes, int> pair in Model.Values)
                RefreshCurrencyVisual(pair.Key);
        else
            RefreshCurrencyVisual(currencyType);
    }

    private void RefreshCurrencyVisual(CurrencyTypes currencyType) =>
        View.GetText(currencyType).SetText(TextFormatter.FormatNumber(Model.Values[currencyType]));
    #endregion
}
```

If the project's asmdef references packages by GUID, add the Utilities reference in the asmdef
Inspector (`Utilities.Runtime`) instead of typing a GUID.

## 3. Round timer label

Counts down in scaled time (stops while paused), formats only when the shown second changes, and
rounds **up** so `00:01` stays until the round really ends.

Editor steps: add `RoundTimer` to a HUD object, assign the `TMP_Text`, set **Round Seconds** and **Format**.

```csharp
using System;
using TMPro;
using UnityEngine;
using Utilities.Runtime;

public sealed class RoundTimer : MonoBehaviour
{
    #region Fields
    [Header("Round Timer Fields")]
    [SerializeField] private TMP_Text label;
    [SerializeField, Min(1f)] private float roundSeconds = 90f;
    [SerializeField] private TimeFormattingTypes format = TimeFormattingTypes.MinutesSeconds;
    private float _remaining;
    private int _shownSecond = -1;
    private bool _running;
    #endregion

    #region Getters
    public event Action RoundEnded;
    public float Remaining => _remaining;
    #endregion

    #region Core
    private void OnEnable() => Restart();
    #endregion

    #region Executes
    public void Restart()
    {
        _remaining = roundSeconds;
        _running = true;
        Refresh();
    }

    private void Refresh()
    {
        int second = Mathf.CeilToInt(Mathf.Max(0f, _remaining));

        if (second == _shownSecond)
            return;

        _shownSecond = second;
        label.SetText(TextFormatter.FormatTime(second, format));   // 125 s → "02:05"; 3700 s → "61:40"
    }
    #endregion

    #region Updates
    private void Update()
    {
        if (!_running)
            return;

        _remaining -= Time.deltaTime;
        Refresh();

        if (_remaining > 0f)
            return;

        _running = false;
        RoundEnded?.Invoke();
    }
    #endregion
}
```

For a stopwatch with hundredths (race lap): `TextFormatter.FormatTime(elapsed, TimeFormattingTypes.MinutesSeconds, true)`
→ `"01:05:50"`; reformat every frame only if the label really needs hundredths.

## 4. Panel fader (and a pause menu that fades while paused)

`SetCanvasGroupAlpha` only changes `alpha` and uses scaled time. This component keeps the coroutine
handle, toggles input and offers an unscaled mode for pause menus.

Editor steps: put `PanelFader` on an **always-active** parent (e.g. the Canvas), assign the panel's
`CanvasGroup` (the panel GameObject itself stays active; it is hidden by alpha 0 and `blocksRaycasts` off).

```csharp
using System.Collections;
using UnityEngine;
using Utilities.Runtime;

public sealed class PanelFader : MonoBehaviour
{
    #region Fields
    [Header("Panel Fader Fields")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField, Min(0f)] private float duration = 0.25f;
    [SerializeField] private bool unscaledTime;          // tick for pause menus (Time.timeScale = 0)
    [SerializeField] private bool startHidden = true;
    private Coroutine _fade;
    #endregion

    #region Getters
    public bool IsVisible { get; private set; }
    #endregion

    #region Core
    private void Awake()
    {
        if (startHidden)
            Apply(false, 0f);
    }

    private void OnDisable()
    {
        // Coroutines die with the owner; leave the panel in its final state.
        _fade = null;
        canvasGroup.alpha = IsVisible ? 1f : 0f;
    }
    #endregion

    #region Executes
    public void Show() => Fade(true);
    public void Hide() => Fade(false);

    private void Fade(bool visible)
    {
        if (_fade != null)
            StopCoroutine(_fade);

        IsVisible = visible;
        canvasGroup.interactable = visible;
        canvasGroup.blocksRaycasts = visible;   // hidden panels must not eat clicks during the fade-out

        IEnumerator routine = unscaledTime
            ? FadeUnscaled(visible ? 1f : 0f)
            : RuntimeUtilities.SetCanvasGroupAlpha(canvasGroup, visible ? 1f : 0f, duration);
        _fade = StartCoroutine(routine);
    }

    private void Apply(bool visible, float alpha)
    {
        IsVisible = visible;
        canvasGroup.alpha = alpha;
        canvasGroup.interactable = visible;
        canvasGroup.blocksRaycasts = visible;
    }

    private IEnumerator FadeUnscaled(float target)
    {
        float start = canvasGroup.alpha;

        if (duration <= 0f)
        {
            canvasGroup.alpha = target;
            yield break;
        }

        for (float t = 0f; t < 1f;)
        {
            t += Time.unscaledDeltaTime / duration;
            canvasGroup.alpha = Mathf.Lerp(start, target, t);
            yield return null;
        }
    }
    #endregion
}
```

```csharp
using UnityEngine;

public sealed class PauseMenu : MonoBehaviour
{
    #region Fields
    [SerializeField] private PanelFader pausePanel;   // Unscaled Time ticked
    #endregion

    #region Executes
    public void Pause()
    {
        Time.timeScale = 0f;
        pausePanel.Show();
    }

    public void Resume()
    {
        Time.timeScale = 1f;
        pausePanel.Hide();
    }
    #endregion
}
```

Sequencing inside a coroutine (splash screen) — `yield return` the enumerator directly:

```csharp
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Utilities.Runtime;

public sealed class SplashScreen : MonoBehaviour
{
    #region Fields
    [SerializeField] private CanvasGroup logo;
    [SerializeField] private string nextScene = "MainMenu";
    #endregion

    #region Core
    private IEnumerator Start()
    {
        logo.alpha = 0f;
        yield return RuntimeUtilities.SetCanvasGroupAlpha(logo, 1f, 0.5f);
        yield return new WaitForSeconds(1f);
        yield return RuntimeUtilities.SetCanvasGroupAlpha(logo, 0f, 0.5f);
        SceneManager.LoadScene(nextScene);
    }
    #endregion
}
```

## 5. Card deck, random spawn points and a high-score table

`Shuffle` and `BubbleSort` work **in place**; copy when the source must keep its order.

```csharp
using System.Collections.Generic;
using UnityEngine;
using Utilities.Runtime;

public sealed class CardDeck
{
    #region ReadonlyFields
    private readonly List<string> _cards;
    private readonly List<string> _drawPile = new();
    #endregion

    #region Constructor
    public CardDeck(IEnumerable<string> cards) => _cards = new List<string>(cards);
    #endregion

    #region Executes
    public void Reshuffle()
    {
        _drawPile.Clear();
        _drawPile.AddRange(_cards);               // _cards keeps the original order
        RuntimeUtilities.Shuffle(_drawPile);
    }

    public bool TryDraw(out string card)
    {
        card = null;

        if (_drawPile.Count == 0)
            return false;

        int last = _drawPile.Count - 1;
        card = _drawPile[last];
        _drawPile.RemoveAt(last);                 // O(1) from the end
        return true;
    }
    #endregion
}

public sealed class EnemySpawner : MonoBehaviour
{
    #region Fields
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField, Min(1)] private int enemiesPerWave = 3;
    [SerializeField] private int seed;           // 0 = random; non-zero = same order every wave (replays, tests)
    #endregion

    #region Executes
    public void SpawnWave()
    {
        if (seed != 0)
            Random.InitState(seed);              // Shuffle uses UnityEngine.Random

        List<Transform> points = RuntimeUtilities.Shuffle(new List<Transform>(spawnPoints));
        int count = Mathf.Min(enemiesPerWave, points.Count);

        for (int i = 0; i < count; i++)
            Instantiate(enemyPrefab, points[i].position, points[i].rotation);
    }
    #endregion
}

public sealed class HighScoreTable
{
    #region ReadonlyFields
    private readonly List<int> _scores = new();
    #endregion

    #region Getters
    public IReadOnlyList<int> Scores => _scores;
    #endregion

    #region Executes
    /// Keeps the best <paramref name="maxEntries"/> scores, highest first.
    public void Add(int score, int maxEntries = 10)
    {
        _scores.Add(score);
        RuntimeUtilities.BubbleSort(_scores);    // ascending, in place (fine for a handful of entries)
        _scores.Reverse();                       // highest first

        if (_scores.Count > maxEntries)
            _scores.RemoveRange(maxEntries, _scores.Count - maxEntries);
    }
    #endregion
}
```

## 6. Turret: find the parts, turn gradually, fire

`FindRecursive` allocates → resolve the parts once in `Awake`. `LookAtGradually` takes **radians per
call** → multiply by `Time.deltaTime`.

Editor steps: turret prefab with children named exactly `Head` and `Muzzle` (anywhere in the
hierarchy); add `Turret`, assign the projectile prefab; set the target at runtime (`SetTarget`).

```csharp
using UnityEngine;
using Utilities.Runtime;

public sealed class Turret : MonoBehaviour
{
    #region Fields
    [Header("Turret Fields")]
    [SerializeField] private Rigidbody projectilePrefab;
    [SerializeField, Min(1f)] private float turnSpeedDegrees = 120f;
    [SerializeField, Range(0.5f, 20f)] private float fireAngle = 5f;
    [SerializeField, Min(0.05f)] private float fireInterval = 0.5f;
    [SerializeField, Min(1f)] private float projectileSpeed = 30f;
    private Transform _head;
    private Transform _muzzle;
    private Transform _target;
    private float _nextFireTime;
    #endregion

    #region Core
    private void Awake()
    {
        _head = transform.FindRecursive("Head");
        _muzzle = transform.FindRecursive("Muzzle", includeInactive: true);

        if (_head == null || _muzzle == null)
            Debug.LogError($"{name}: child 'Head' or 'Muzzle' not found.", this);
    }
    #endregion

    #region Executes
    public void SetTarget(Transform target) => _target = target;

    private void Fire()
    {
        Rigidbody projectile = Instantiate(projectilePrefab, _muzzle.position, _muzzle.rotation);
        projectile.linearVelocity = _muzzle.forward * projectileSpeed;   // Unity 6 name (was velocity)
        _nextFireTime = Time.time + fireInterval;
    }
    #endregion

    #region Updates
    private void Update()
    {
        if (_target == null || _head == null)
            return;

        Vector3 toTarget = _target.position - _head.position;

        if (toTarget.sqrMagnitude < 0.0001f)
            return;

        _head.LookAtGradually(_target, Vector3.up, turnSpeedDegrees * Mathf.Deg2Rad * Time.deltaTime);

        if (Vector3.Angle(_head.forward, toTarget) <= fireAngle && Time.time >= _nextFireTime)
            Fire();
    }
    #endregion
}
```

A model whose front is +X instead of +Z (common for imported art) — instant aim plus a fixed offset:

```csharp
using UnityEngine;
using Utilities.Runtime;

public sealed class SideFacingBillboard : MonoBehaviour
{
    #region Fields
    [SerializeField] private Transform target;
    [SerializeField] private float yawOffsetDegrees = -90f;   // degrees (LookAtWithAxis uses Transform.Rotate)
    #endregion

    #region Updates
    private void LateUpdate()
    {
        if (target != null)
            transform.LookAtWithAxis(target, Vector3.up, yawOffsetDegrees);
    }
    #endregion
}
```

## 7. Lock an axis / snap to ground height

```csharp
using UnityEngine;
using Utilities.Runtime;

public sealed class LaneRunner : MonoBehaviour
{
    #region Fields
    [SerializeField] private float[] laneX = { -2f, 0f, 2f };
    [SerializeField] private float groundY;
    [SerializeField] private LayerMask groundMask = ~0;
    private int _lane = 1;
    #endregion

    #region Executes
    public void MoveLeft() => SetLane(_lane - 1);
    public void MoveRight() => SetLane(_lane + 1);

    private void SetLane(int lane)
    {
        _lane = Mathf.Clamp(lane, 0, laneX.Length - 1);
        transform.SetAxes(x: laneX[_lane]);                       // only x changes (world space)
    }

    /// Puts the object on the ground below it; keeps x and z.
    public void SnapToGround()
    {
        Vector3 origin = transform.position + Vector3.up * 50f;
        float y = Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 100f, groundMask) ? hit.point.y : groundY;
        transform.SetAxes(y: y);
    }
    #endregion
}
```

`SetAxes` teleports. For a non-kinematic `Rigidbody` use `Rigidbody.MovePosition`; for a
`CharacterController`, disable it around the call.

## 8. Development overlay: FPS counter and load timing

Editor steps:
1. Create an empty `DevOverlay` object, add `FpsDisplay` and `DevOverlay`.
2. On `FpsDisplay` set **Rect** to e.g. `x 10, y 10, w 160, h 30` (the default `960, 540` is off screen
   on small Game views/phones) and **Update Interval** `0.5`.
3. Make it a prefab and put it in the first scene.

```csharp
using UnityEngine;
using Utilities.Runtime;

[RequireComponent(typeof(FpsDisplay))]
public sealed class DevOverlay : MonoBehaviour
{
    #region Fields
    [SerializeField] private KeyCode toggleKey = KeyCode.F1;
    private FpsDisplay _fpsDisplay;
    #endregion

    #region Core
    private void Awake()
    {
        if (!Debug.isDebugBuild)   // false in release builds, true in the editor and development builds
        {
            Destroy(gameObject);
            return;
        }

        _fpsDisplay = GetComponent<FpsDisplay>();
        DontDestroyOnLoad(gameObject);
    }
    #endregion

    #region Updates
    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))                    // old Input Manager; use the Input System if the project does
            _fpsDisplay.enabled = !_fpsDisplay.enabled;     // FpsDisplay has no code API; toggling the component hides it
    }
    #endregion
}
```

Quick timing of one section (single global stopwatch — don't nest):

```csharp
using UnityEngine;
using Utilities.Runtime;

public sealed class LevelBuilder : MonoBehaviour
{
    #region Fields
    [SerializeField] private GameObject tilePrefab;
    [SerializeField, Min(1)] private int size = 50;
    #endregion

    #region Core
    private void Start()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        TimeCalculator.StartTimer();
#endif
        Build();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        TimeCalculator.StopTimer("LevelBuilder.Build ");   // logs "LevelBuilder.Build TIME::0.0421"
#endif
    }
    #endregion

    #region Executes
    private void Build()
    {
        for (int x = 0; x < size; x++)
            for (int z = 0; z < size; z++)
                Instantiate(tilePrefab, new Vector3(x, 0f, z), Quaternion.identity, transform);
    }
    #endregion
}
```

## 9. Editor: project setup menu that creates tags

Editor-only code: put the file in an `Editor` folder (or an editor asmdef that references
`Utilities.Editor`). Run it once before entering play mode so `CompareTag("Enemy")` doesn't log
`Tag: Enemy is not defined.`

```csharp
// Assets/Editor/ProjectSetupMenu.cs
using UnityEditor;
using UnityEngine;
using Utilities.Editor;

public static class ProjectSetupMenu
{
    #region Constants
    private static readonly string[] RequiredTags = { "Enemy", "Coin", "Hazard", "Checkpoint" };
    #endregion

    #region Executes
    [MenuItem("Tools/Project Setup/Create Tags")]
    private static void CreateTags()
    {
        foreach (string tag in RequiredTags)
        {
            if (string.IsNullOrWhiteSpace(tag))
                continue;   // CreateTag does not validate

            EditorUtilities.CreateTag(tag);   // no-op if it already exists
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Project tags are ready: " + string.Join(", ", RequiredTags));
    }
    #endregion
}
```

An editor asmdef for this folder: `"includePlatforms": ["Editor"]`, `"references": ["Utilities.Editor"]`.

## 10. Tests

Test asmdefs: `references` `Utilities.Runtime`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`;
`precompiledReferences` `nunit.framework.dll`; `defineConstraints` `UNITY_INCLUDE_TESTS`;
`overrideReferences: true`. EditMode asmdef: `"includePlatforms": ["Editor"]`.

```csharp
// EditMode
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using Utilities.Runtime;

public sealed class FormattingTests
{
    private CultureInfo _previousCulture;

    [SetUp]
    public void SetUp()
    {
        _previousCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;   // "1.5k", not "1,5k"
    }

    [TearDown]
    public void TearDown() => CultureInfo.CurrentCulture = _previousCulture;

    [Test]
    public void FormatNumber_ShortensLargeNumbers()
    {
        Assert.AreEqual("999", TextFormatter.FormatNumber(999));
        Assert.AreEqual("1.5k", TextFormatter.FormatNumber(1500));
        Assert.AreEqual("1.5M", TextFormatter.FormatNumber(1500000));
    }

    [Test]
    public void FormatTime_MinutesSeconds_CarriesHours()
    {
        Assert.AreEqual("61:01", TextFormatter.FormatTime(3661, TimeFormattingTypes.MinutesSeconds));
    }

    [Test]
    public void Shuffle_KeepsItemsAndInstance()
    {
        List<int> deck = new List<int> { 1, 2, 3, 4, 5 };

        List<int> result = RuntimeUtilities.Shuffle(deck);

        Assert.AreSame(deck, result);
        CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4, 5 }, deck);
    }
}
```

```csharp
// PlayMode
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Utilities.Runtime;

public sealed class FadeAndTransformTests
{
    [UnityTest]
    public IEnumerator SetCanvasGroupAlpha_ReachesTarget()
    {
        CanvasGroup group = new GameObject("Group", typeof(CanvasGroup)).GetComponent<CanvasGroup>();
        group.alpha = 0f;

        yield return RuntimeUtilities.SetCanvasGroupAlpha(group, 1f, 0.2f);

        Assert.AreEqual(1f, group.alpha, 0.0001f);
        Object.Destroy(group.gameObject);
    }

    [UnityTest]
    public IEnumerator FindRecursive_FindsDeepChild()
    {
        GameObject root = new GameObject("Turret");
        GameObject head = new GameObject("Head");
        GameObject muzzle = new GameObject("Muzzle");
        head.transform.SetParent(root.transform);
        muzzle.transform.SetParent(head.transform);
        muzzle.SetActive(false);

        Assert.IsNull(root.transform.FindRecursive("Muzzle"));
        Assert.AreSame(muzzle.transform, root.transform.FindRecursive("Muzzle", includeInactive: true));

        Object.Destroy(root);
        yield return null;
    }
}
```
