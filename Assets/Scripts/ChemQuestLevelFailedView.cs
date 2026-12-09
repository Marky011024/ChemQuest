using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Presents the same failure screen over the existing per-level retry controls.
public sealed class ChemQuestLevelFailedView : MonoBehaviour
{
    private static readonly Color Navy = new Color32(12, 32, 55, 255);
    private static readonly Color Gold = new Color32(255, 194, 76, 255);
    private static readonly Color Teal = new Color32(0, 135, 143, 255);

    [SerializeField] private GameObject view;
    [SerializeField] private TMP_Text remaining;
    [SerializeField] private Button retry;
    [SerializeField] private Button levelSelection;
    private Button originalRetry;
    private Button originalLevelSelection;
    private CanvasGroup originalGroup;
    private float originalAlpha;
    private bool originalBlocksRaycasts;
    private float nextSearch;
    private Sprite roundedSprite;
    private Texture2D roundedTexture;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(scene.name, @"^Stage[1-5]Level[1-3]$"))
            return;

        foreach (var root in scene.GetRootGameObjects())
            if (root.GetComponentInChildren<ChemQuestLevelFailedView>(true) != null) return;

        var host = new GameObject("ChemQuestLevelFailedView");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<ChemQuestLevelFailedView>();
    }

#if UNITY_EDITOR
    public void BuildEditablePopup()
    {
        if (view != null) return;
        BuildView();
        remaining.text = "--/5 REMAINING";
        view.SetActive(false);
    }
#endif

    private void Start()
    {
        if (view == null) return;
        BindActions();
        view.SetActive(false);
    }

    private void BindActions()
    {
        retry.onClick.AddListener(() => InvokeOriginal(originalRetry));
        levelSelection.onClick.AddListener(() => InvokeOriginal(originalLevelSelection));
    }

    private void LateUpdate()
    {
        var energy = EnergyManager.Instance;
        if (energy == null || !energy.HasEnergy || gameObject.scene != SceneManager.GetActiveScene())
        {
            HideView();
            return;
        }

        if (originalRetry == null || !originalRetry.gameObject.activeInHierarchy)
        {
            HideView();
            if (Time.unscaledTime < nextSearch) return;
            nextSearch = Time.unscaledTime + 0.2f;
            FindActiveFailurePanel();
        }

        if (originalRetry != null)
        {
            remaining.text = $"{energy.CurrentEnergy}/{EnergyManager.MaxEnergy} REMAINING";
            retry.interactable = originalRetry.IsInteractable();
            if (originalLevelSelection != null)
                levelSelection.interactable = originalLevelSelection.IsInteractable();
        }
    }

    private void FindActiveFailurePanel()
    {
        RectTransform found = null;
        Button foundRetry = null;
        foreach (var root in gameObject.scene.GetRootGameObjects())
        foreach (var panel in root.GetComponentsInChildren<RectTransform>())
        {
            if (!IsFailurePanel(panel.name)) continue;
            foreach (var button in panel.GetComponentsInChildren<Button>())
            {
                if (button.name != "RetryButton" && button.name != "Level3RetryButton" &&
                    button.name != "RetryAction") continue;
                found = panel;
                foundRetry = button;
                break;
            }
            if (found != null && found.name == "BowRetryLevelPopup") break;
        }

        if (foundRetry == null) return;
        originalRetry = foundRetry;
        foreach (var candidate in found.GetComponentsInChildren<Button>())
        {
            if (candidate.name == "FailedLevelSelectionButton" || candidate.name == "LevelSelectionButton" ||
                candidate.name == "FailLevelButton" || candidate.name == "ReturnButton")
            {
                originalLevelSelection = candidate;
                break;
            }
        }

        originalGroup = found.GetComponent<CanvasGroup>();
        if (originalGroup == null) originalGroup = found.gameObject.AddComponent<CanvasGroup>();
        originalAlpha = originalGroup.alpha;
        originalBlocksRaycasts = originalGroup.blocksRaycasts;
        originalGroup.alpha = 0;
        originalGroup.blocksRaycasts = false;

        if (view == null)
        {
            BuildView();
            BindActions();
        }
        levelSelection.gameObject.SetActive(originalLevelSelection != null);
        view.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(retry.gameObject);
    }

    private static bool IsFailurePanel(string name) =>
        name == "LevelFailedPanel" || name == "Level2FailedPanel" ||
        name == "FailedPanel" || name == "Stage3Level1FailedPanel" ||
        name == "Stage3Level1FailedOverlay" || name == "BowRetryLevelPopup";

    private void HideView()
    {
        if (originalGroup != null)
        {
            originalGroup.alpha = originalAlpha;
            originalGroup.blocksRaycasts = originalBlocksRaycasts;
        }
        originalGroup = null;
        originalRetry = null;
        originalLevelSelection = null;
        if (view != null && view.activeSelf) view.SetActive(false);
    }

    private void OnDisable() => HideView();

    private void OnDestroy()
    {
        if (roundedSprite != null) Destroy(roundedSprite);
        if (roundedTexture != null) Destroy(roundedTexture);
    }

    private void BuildView()
    {
        view = new GameObject("LevelFailedPopup", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        view.transform.SetParent(transform, false);
        var canvas = view.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32490;
        var scaler = view.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var shade = AddImage(view.transform, "Dimmed Lab", Vector2.zero, Vector2.zero,
            new Color(0.008f, 0.025f, 0.06f, 0.72f));
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
        shade.raycastTarget = true;

        var frame = AddImage(shade.transform, "Gold Frame", Vector2.zero, new Vector2(830, 382), Gold, true);
        var card = AddImage(frame.transform, "Navy Panel", Vector2.zero, new Vector2(824, 376), Navy, true);
        AddLabel(card.transform, "Title", "LEVEL FAILED", 46, new Vector2(0, 120), new Vector2(760, 62), Gold);
        AddLabel(card.transform, "Reason", "Two incorrect answers.", 24,
            new Vector2(0, 58), new Vector2(760, 45), Color.white);

        var strip = AddImage(card.transform, "Energy Status", new Vector2(0, -8),
            new Vector2(570, 60), new Color32(5, 21, 39, 255), true);
        var bolt = new GameObject("Lightning Icon", typeof(RectTransform), typeof(RawImage));
        bolt.transform.SetParent(strip.transform, false);
        var icon = bolt.GetComponent<RawImage>();
        SetRect(icon.rectTransform, new Vector2(-239, 0), new Vector2(34, 34));
        icon.texture = Resources.Load<Texture2D>("ChemQuestStageBolt");
        icon.raycastTarget = false;
        if (icon.texture == null)
        {
            icon.enabled = false;
            AddLabel(strip.transform, "Lightning Fallback", "⚡", 23,
                new Vector2(-239, 0), new Vector2(36, 40), Gold);
        }
        AddLabel(strip.transform, "Energy Lost", "−1 ENERGY", 25,
            new Vector2(-125, 0), new Vector2(185, 44), Gold);
        AddImage(strip.transform, "Divider", Vector2.zero, new Vector2(2, 28), new Color32(88, 108, 130, 255));
        remaining = AddLabel(strip.transform, "Energy Remaining", "", 23,
            new Vector2(134, 0), new Vector2(250, 44), Color.white);

        retry = AddButton(card.transform, "Retry Level", "RETRY LEVEL", new Vector2(0, -96),
            new Vector2(502, 66), Teal);
        levelSelection = AddButton(card.transform, "Level Selection", "LEVEL SELECTION",
            new Vector2(0, -150), new Vector2(245, 37), Navy);
    }

    private static void InvokeOriginal(Button button)
    {
        if (button != null && button.gameObject.activeInHierarchy && button.IsInteractable())
            button.onClick.Invoke();
    }

    private Button AddButton(Transform parent, string name, string label, Vector2 position,
        Vector2 size, Color color)
    {
        var image = AddImage(parent, name, position, size, color, true);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        AddLabel(image.transform, "Label", label, name == "Retry Level" ? 29 : 16,
            Vector2.zero, size, Color.white);
        return button;
    }

    private Image AddImage(Transform parent, string name, Vector2 position, Vector2 size,
        Color color, bool rounded = false)
    {
        var child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        child.transform.SetParent(parent, false);
        var image = child.GetComponent<Image>();
        SetRect(image.rectTransform, position, size);
        image.color = color;
        image.raycastTarget = false;
        if (rounded)
        {
            image.sprite = RoundedSprite();
            image.type = Image.Type.Sliced;
        }
        return image;
    }

    private Sprite RoundedSprite()
    {
        var asset = Resources.Load<Sprite>("ChemQuestRoundedPanel");
        if (asset != null) return asset;
        if (roundedSprite != null) return roundedSprite;
        const int size = 40;
        const int radius = 16;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = x + 0.5f - Mathf.Clamp(x + 0.5f, radius, size - radius);
            float dy = y + 0.5f - Mathf.Clamp(y + 0.5f, radius, size - radius);
            float opacity = Mathf.Clamp01(radius + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(opacity * 255));
        }
        roundedTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        roundedTexture.wrapMode = TextureWrapMode.Clamp;
        roundedTexture.SetPixels32(pixels);
        roundedTexture.Apply(false, true);
        roundedSprite = Sprite.Create(roundedTexture, new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * radius);
        return roundedSprite;
    }

    private static TMP_Text AddLabel(Transform parent, string name, string value, int size,
        Vector2 position, Vector2 dimensions, Color color)
    {
        var child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        child.transform.SetParent(parent, false);
        var text = child.GetComponent<TextMeshProUGUI>();
        SetRect(text.rectTransform, position, dimensions);
        text.text = value;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    private static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
