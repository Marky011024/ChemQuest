
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(CanvasGroup))]
public class H2DraggableElectron : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Level Scoring")]
    [SerializeField] private Stage3Level1CompleteManager completeManager;

    private RectTransform rectTransform;
    private Canvas canvas;
    private CanvasGroup canvasGroup;
    private Vector2 startPosition;

    private bool accepted = false;
    private bool dragStarted;
    public bool IsAccepted => accepted;
    public bool IsHydrogenPuzzleElectron => gameObject.name.StartsWith("H2Electron", System.StringComparison.Ordinal);
    public bool IsOxygenElectron => gameObject.name.StartsWith("WaterOxygenElectron", System.StringComparison.Ordinal);
    public bool CanDrag => !accepted && completeManager != null && completeManager.CanInteract() && Time.timeScale > 0f;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();
        canvasGroup = GetComponent<CanvasGroup>();
        // Some Stage 3 Level 1 electron objects were missing this Inspector reference.
        // Resolve it safely so a single unassigned electron cannot become undraggable.
        EnsureCompleteManager();

        startPosition = rectTransform.anchoredPosition;
    }

    private void EnsureCompleteManager()
    {
        if (completeManager == null)
            completeManager = FindObjectOfType<Stage3Level1CompleteManager>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        EnsureCompleteManager();
        dragStarted = CanDrag;
        if (!dragStarted) return;

        canvasGroup.blocksRaycasts = false;
        rectTransform.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragStarted || !CanDrag || canvas == null) return;

        rectTransform.anchoredPosition +=
            eventData.delta / canvas.scaleFactor;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = true;
        dragStarted = false;
        if (!accepted)
            rectTransform.anchoredPosition = startPosition;
    }

    public void Restore()
    {
        accepted = false;
        dragStarted = false;
        rectTransform.anchoredPosition = startPosition;
        canvasGroup.blocksRaycasts = true;
        gameObject.SetActive(true);
    }

    public void MarkAccepted()
    {
        accepted = true;
        canvasGroup.blocksRaycasts = false;
    }
}
