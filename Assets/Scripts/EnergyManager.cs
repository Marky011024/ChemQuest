
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EnergyManager : MonoBehaviour
{
    public static EnergyManager Instance { get; private set; }

    public const int MaxEnergy = 5;
    private const int RegenSeconds = 15 * 60;

    private const string EnergyKey = "PlayerEnergy";
    private const string TimeKey = "EnergyLastUpdateUTC";

    public int CurrentEnergy { get; private set; }

    public bool HasEnergy => CurrentEnergy > 0;

    public event Action OnEnergyChanged;

    private DateTime lastUpdate;
    private TMP_Text emptyWarning;
    private Image warningOutline;
    private int shownSeconds = -1;
    private Scene warningScene;
    private float nextHudScan;
    private readonly List<RectTransform> levelEnergyPanels = new();
    private readonly Dictionary<TMP_Text, Color> energyHudColors = new();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadEnergy();
    }

    private void Update() => RefreshEnergy();

    private void LateUpdate() => UpdateEmptyWarning();

    private void OnDisable()
    {
        if (emptyWarning != null) warningOutline.gameObject.SetActive(false);
        RestoreEnergyHud();
    }

    private void UpdateEmptyWarning()
    {
        var scene = SceneManager.GetActiveScene();
        if (warningScene != scene)
        {
            warningScene = scene;
            RestoreEnergyHud();
        }

        bool show = !HasEnergy && Regex.IsMatch(scene.name, @"^Stage[1-5]Level[1-3]$");
        if (!show)
        {
            if (emptyWarning != null) warningOutline.gameObject.SetActive(false);
            RestoreEnergyHud();
            return;
        }

        float pulse = (1f + Mathf.Sin(Time.unscaledTime * 5f)) / 2f;
        Color alert = Color.Lerp(new Color32(217, 83, 80, 255),
            new Color32(255, 177, 152, 255), pulse);
        // Some levels build their own HUD after the shared energy manager starts.
        if (Time.unscaledTime >= nextHudScan)
        {
            nextHudScan = Time.unscaledTime + 1f;
            levelEnergyPanels.Clear();
            foreach (var panel in FindObjectsByType<RectTransform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (panel.gameObject.scene == scene &&
                    panel.name.EndsWith("OutOfEnergyPanel", StringComparison.Ordinal))
                    levelEnergyPanels.Add(panel);
            }
            foreach (var label in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
            {
                if (label.gameObject.scene != scene || energyHudColors.ContainsKey(label)) continue;
                if (label.name != "EnergyText" && label.name != "EnergyCount" &&
                    label.name != "EnergyCounter" && label.name != "EnergyValue" &&
                    label.name != "EnergyCountStage1") continue;
                energyHudColors.Add(label, label.color);
            }
        }
        foreach (var label in energyHudColors.Keys)
            if (label != null) label.color = alert;

        // Prefer the level's existing modal and its navigation buttons.
        var activePanel = levelEnergyPanels.Find(panel => panel != null && panel.gameObject.activeInHierarchy);
        if (activePanel != null)
        {
            RaiseEnergyPanel(activePanel);
            if (warningOutline != null) warningOutline.gameObject.SetActive(false);
            return;
        }

        if (emptyWarning == null) CreateEmptyWarning();
        int seconds = SecondsUntilNextEnergy();
        if (shownSeconds != seconds)
        {
            shownSeconds = seconds;
            emptyWarning.text = $"OUT OF ENERGY!  •  NEXT ENERGY IN {seconds / 60:00}:{seconds % 60:00}";
        }

        warningOutline.gameObject.SetActive(true);
        warningOutline.color = alert;
    }

    private static void RaiseEnergyPanel(RectTransform panel)
    {
        var canvas = panel.GetComponent<Canvas>();
        if (canvas == null) canvas = panel.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 32500;
        if (panel.GetComponent<GraphicRaycaster>() == null)
            panel.gameObject.AddComponent<GraphicRaycaster>();
    }

    private void RestoreEnergyHud()
    {
        foreach (var pair in energyHudColors)
            if (pair.Key != null) pair.Key.color = pair.Value;
        energyHudColors.Clear();
        levelEnergyPanels.Clear();
        nextHudScan = 0f;
    }

    private void CreateEmptyWarning()
    {
        var overlay = new GameObject("ZeroEnergyWarning", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler));
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32500;

        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = .5f;

        var frame = new GameObject("EnergyAlertBorder", typeof(RectTransform), typeof(Image));
        frame.transform.SetParent(overlay.transform, false);
        warningOutline = frame.GetComponent<Image>();
        warningOutline.raycastTarget = false;
        var rect = warningOutline.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
        rect.pivot = new Vector2(.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -28f);
        rect.sizeDelta = new Vector2(520f, 54f);

        var message = new GameObject("EnergyAlertText", typeof(RectTransform),
            typeof(Image));
        // Keep the background and text on separate graphic objects.
        message.transform.SetParent(frame.transform, false);
        var background = message.GetComponent<Image>();
        background.raycastTarget = false;
        background.color = new Color32(28, 18, 31, 255);
        var backgroundRect = background.rectTransform;
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = new Vector2(3f, 3f);
        backgroundRect.offsetMax = new Vector2(-3f, -3f);
        var label = new GameObject("Countdown", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(message.transform, false);
        emptyWarning = label.GetComponent<TextMeshProUGUI>();
        var textRect = emptyWarning.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        emptyWarning.fontSize = 22f;
        emptyWarning.alignment = TextAlignmentOptions.Center;
        emptyWarning.color = Color.white;
        emptyWarning.raycastTarget = false;
    }

    private void LoadEnergy()
    {
        CurrentEnergy = Mathf.Clamp(
            PlayerPrefs.GetInt(EnergyKey, MaxEnergy),
            0, MaxEnergy
        );

        string savedTime = PlayerPrefs.GetString(TimeKey, "");

        if (!DateTime.TryParse(
            savedTime,
            null,
            System.Globalization.DateTimeStyles.RoundtripKind,
            out lastUpdate))
        {
            lastUpdate = DateTime.UtcNow;
        }

        RefreshEnergy();
    }

    public void RefreshEnergy()
    {
        if (CurrentEnergy >= MaxEnergy)
            return;

        DateTime now = DateTime.UtcNow;
        double elapsed = (now - lastUpdate).TotalSeconds;

        if (elapsed < RegenSeconds)
            return;

        int recovered = (int)(elapsed / RegenSeconds);

        CurrentEnergy = Mathf.Min(
            MaxEnergy,
            CurrentEnergy + recovered
        );

        lastUpdate = lastUpdate.AddSeconds(
            recovered * RegenSeconds
        );

        if (CurrentEnergy >= MaxEnergy)
            lastUpdate = now;

        SaveEnergy();
        OnEnergyChanged?.Invoke();
    }

    // Re-sync this persistent manager when a different local student logs in.
    // Otherwise a manager surviving MainMenu -> StudentProfile -> MainMenu
    // could still show the previous student's energy after switching profiles.
    public void ReloadForSelectedProfile()
    {
        LoadEnergy();
        OnEnergyChanged?.Invoke();
    }

    public bool LoseEnergy()
    {
        RefreshEnergy();

        if (CurrentEnergy <= 0)
            return false;

        if (CurrentEnergy == MaxEnergy)
            lastUpdate = DateTime.UtcNow;

        CurrentEnergy--;
        ChemQuestQuizRecord.RecordEnergyDeduction(SceneManager.GetActiveScene().name);

        SaveEnergy();
        OnEnergyChanged?.Invoke();

        return true;
    }

    public int SecondsUntilNextEnergy()
    {
        RefreshEnergy();

        if (CurrentEnergy >= MaxEnergy)
            return 0;

        double elapsed =
            (DateTime.UtcNow - lastUpdate).TotalSeconds;

        return Mathf.Clamp(
            (int)Math.Ceiling(RegenSeconds - elapsed),
            0,
            RegenSeconds
        );
    }

    private void SaveEnergy()
    {
        PlayerPrefs.SetInt(EnergyKey, CurrentEnergy);
        PlayerPrefs.SetString(TimeKey, lastUpdate.ToString("o"));
        PlayerPrefs.Save();
    }

    [ContextMenu("Reset Energy To 5")]
    public void ResetEnergy()
    {
        CurrentEnergy = MaxEnergy;
        lastUpdate = DateTime.UtcNow;
        SaveEnergy();
        OnEnergyChanged?.Invoke();
    }
}
