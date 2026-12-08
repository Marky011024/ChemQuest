using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class StageCarouselManager : MonoBehaviour
{
    [Header("Stage Cards")]
    [SerializeField] private RectTransform stage1Card;
    [SerializeField] private RectTransform stage2Card;
    [SerializeField] private RectTransform stage3Card;
    [SerializeField] private RectTransform stage4Card;
    [SerializeField] private RectTransform stage5Card;

    [Header("Carousel Settings")]
    [SerializeField] private float cardSpacing = 480f;
    [SerializeField] private float slideDuration = 0.35f;

    private RectTransform[] stageCards;

    private int currentPage = 0;
    private bool isSliding = false;

    private void Start()
    {
        ApplyStageSelectDesign();
    }

    [ContextMenu("Apply Navy and Gold Stage Select Design")]
    public void ApplyStageSelectDesign()
    {
        stageCards = new[] { stage1Card, stage2Card, stage3Card, stage4Card, stage5Card };
        if (stage1Card == null) return;

        var root = stage1Card.parent;
        if (root.name == "StageCardViewport") root = root.parent;
        var viewport = root.Find("StageCardViewport") as RectTransform;
        if (viewport == null)
        {
            var container = new GameObject("StageCardViewport", typeof(RectTransform), typeof(RectMask2D));
            viewport = (RectTransform)container.transform;
            viewport.SetParent(root, false);
            viewport.SetSiblingIndex(stage1Card.GetSiblingIndex());
        }
        SetRect(viewport, Vector2.zero, new Vector2(2 * cardSpacing + 432, 620));

        var sprite = Resources.Load<Sprite>("ChemQuestMenuButton");
        for (int index = 0; index < stageCards.Length; index++)
        {
            var card = stageCards[index];
            if (card == null) continue;
            string prefix = "Stage" + (index + 1);
            if (card.parent != viewport) card.SetParent(viewport, false);
            SetRect(card, new Vector2(0, -40), new Vector2(420, 520));
            StyleFrame(card, sprite);
            var artwork = card.Find(prefix + "Artwork") as RectTransform;
            if (artwork != null) SetRect(artwork, new Vector2(0, 133), new Vector2(380, 206));
            StyleLabel(card.Find(prefix + "Number"), new Vector2(0, 5), new Vector2(380, 38), 25);
            StyleLabel(card.Find(prefix + "Title"), new Vector2(0, -53), new Vector2(380, 76), 32);
            StyleLabel(card.Find(prefix + "Description"), new Vector2(0, -128), new Vector2(372, 62), 23);
            var select = card.Find(prefix + "SelectButton") as RectTransform;
            if (select != null)
            {
                SetRect(select, new Vector2(0, -211), new Vector2(350, 58));
                StyleFrame(select, sprite);
            }
        }

        StyleFrame(root.Find("TopHeader"), sprite);
        var back = root.Find("TopHeader/BackButton");
        StyleFrame(back, sprite);
        if (SetIcon(back, "Back", new Vector2(-59, 0), 26))
        {
            var label = back.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                label.rectTransform.anchoredPosition = new Vector2(11, label.rectTransform.anchoredPosition.y);
        }
        SetIcon(root.Find("TopHeader/EnergyText"), "Bolt", new Vector2(-113, 0), 30);
        var title = root.Find("StageNameText") as RectTransform;
        if (title != null) title.anchoredPosition = new Vector2(0, 290);
        root.Find("StageSubtitleText")?.gameObject.SetActive(false);
        StyleArrow(root.Find("PreviousStageButton"), -790, sprite);
        StyleArrow(root.Find("NextStageButton"), 790, sprite);
        SetCardPositionsImmediately();
    }

    private static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void StyleFrame(Transform item, Sprite sprite)
    {
        if (item == null || sprite == null || !item.TryGetComponent<Image>(out var image)) return;
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.color = Color.white;
    }

    private static void StyleArrow(Transform arrow, float x, Sprite sprite)
    {
        if (arrow is not RectTransform rect) return;
        SetRect(rect, new Vector2(x, -40), new Vector2(70, 98));
        StyleFrame(arrow, sprite);
        if (SetIcon(arrow, "Chevron", Vector2.zero, 34, flip: x > 0))
        {
            var label = arrow.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.gameObject.SetActive(false);
        }
        arrow.SetAsLastSibling();
    }

    private static bool SetIcon(Transform parent, string name, Vector2 position, float size, bool flip = false)
    {
        if (parent == null) return false;
        var texture = Resources.Load<Texture2D>("ChemQuestStage" + name);
        if (texture == null) return false;
        var icon = parent.Find(name + "Icon")?.GetComponent<RawImage>();
        if (icon == null)
        {
            var child = new GameObject(name + "Icon", typeof(RectTransform), typeof(RawImage));
            child.transform.SetParent(parent, false);
            icon = child.GetComponent<RawImage>();
        }
        SetRect(icon.rectTransform, position, new Vector2(size, size));
        icon.texture = texture;
        icon.uvRect = flip ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1);
        icon.raycastTarget = false;
        return true;
    }

    private static void StyleLabel(Transform item, Vector2 position, Vector2 size, float fontSize)
    {
        if (item is not RectTransform rect || !item.TryGetComponent<TMP_Text>(out var label)) return;
        SetRect(rect, position, size);
        label.enableAutoSizing = true;
        label.fontSizeMin = 17;
        label.fontSizeMax = fontSize;
        label.fontStyle |= FontStyles.Bold;
        label.color = new Color32(255, 246, 224, 255);
    }

    public void NextStage()
    {
        if (isSliding)
            return;

        if (currentPage < 2)
        {
            currentPage++;
            StartCoroutine(AnimateCards());
        }
    }

    public void PreviousStage()
    {
        if (isSliding)
            return;

        if (currentPage > 0)
        {
            currentPage--;
            StartCoroutine(AnimateCards());
        }
    }

    private void SetCardPositionsImmediately()
    {
        float offset = currentPage * cardSpacing;

        for (int i = 0; i < stageCards.Length; i++)
        {
            if (stageCards[i] == null)
                continue;

            Vector2 position = stageCards[i].anchoredPosition;
            position.x = ((i - 1) * cardSpacing) - offset;

            stageCards[i].anchoredPosition = position;
        }
    }

    private IEnumerator AnimateCards()
    {
        isSliding = true;

        Vector2[] startPositions = new Vector2[stageCards.Length];
        Vector2[] targetPositions = new Vector2[stageCards.Length];

        float offset = currentPage * cardSpacing;

        for (int i = 0; i < stageCards.Length; i++)
        {
            if (stageCards[i] == null)
                continue;

            startPositions[i] = stageCards[i].anchoredPosition;

            targetPositions[i] = new Vector2(
                ((i - 1) * cardSpacing) - offset,
                stageCards[i].anchoredPosition.y
            );
        }

        float elapsedTime = 0f;

        while (elapsedTime < slideDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsedTime / slideDuration);

            // Smooth ease-in/ease-out movement
            t = t * t * (3f - 2f * t);

            for (int i = 0; i < stageCards.Length; i++)
            {
                if (stageCards[i] == null)
                    continue;

                stageCards[i].anchoredPosition =
                    Vector2.Lerp(startPositions[i], targetPositions[i], t);
            }

            yield return null;
        }

        for (int i = 0; i < stageCards.Length; i++)
        {
            if (stageCards[i] != null)
                stageCards[i].anchoredPosition = targetPositions[i];
        }

        isSliding = false;
    }
}