using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[RequireComponent(typeof(CanvasRenderer))]
public sealed class ChemQuestSelectionLockIcon : MaskableGraphic
{
    [SerializeField] private Button selectionButton;
    [SerializeField] private TMP_Text selectionLabel;

    private bool locked;

    internal static void Install(Button button, TMP_Text label, bool recordUndo)
    {
        var child = button.transform.Find("LockIcon")?.gameObject ??
            label.transform.Find("LockIcon")?.gameObject;
        if (child == null)
        {
            child = new GameObject("LockIcon", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(ChemQuestSelectionLockIcon));
#if UNITY_EDITOR
            if (recordUndo)
                Undo.RegisterCreatedObjectUndo(child, "Add Selection Lock Icon");
#endif
        }
        else if (!child.TryGetComponent<CanvasRenderer>(out _))
        {
#if UNITY_EDITOR
            if (recordUndo)
                Undo.AddComponent<CanvasRenderer>(child);
            else
#endif
                child.AddComponent<CanvasRenderer>();
        }

        // Keep the graphic outside the TMP label's render hierarchy.
        if (child.transform.parent != button.transform)
        {
#if UNITY_EDITOR
            if (recordUndo)
                Undo.SetTransformParent(child.transform, button.transform, "Place Selection Lock Icon");
            else
#endif
                child.transform.SetParent(button.transform, false);
        }

        if (!child.TryGetComponent<ChemQuestSelectionLockIcon>(out var icon))
        {
#if UNITY_EDITOR
            if (recordUndo)
                icon = Undo.AddComponent<ChemQuestSelectionLockIcon>(child);
            else
#endif
                icon = child.AddComponent<ChemQuestSelectionLockIcon>();
        }
#if UNITY_EDITOR
        if (recordUndo)
        {
            Undo.RecordObject(icon, "Set Selection Lock Icon");
            Undo.RecordObject(icon.rectTransform, "Position Selection Lock Icon");
        }
#endif
        icon.selectionButton = button;
        icon.selectionLabel = label;
        icon.color = new Color32(244, 202, 106, 255);
        icon.raycastTarget = false;
        var rect = icon.rectTransform;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(22, 22);
        icon.Refresh();
        icon.SetAllDirty();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        Refresh();
    }

    public override void SetClipRect(Rect clipRect, bool validRect)
    {
        // Existing scenes can briefly load an icon saved before it had a renderer.
        if (TryGetComponent<CanvasRenderer>(out _))
            base.SetClipRect(clipRect, validRect);
    }

    public override void Cull(Rect clipRect, bool validRect)
    {
        if (TryGetComponent<CanvasRenderer>(out _))
            base.Cull(clipRect, validRect);
    }

    private void LateUpdate()
    {
        Refresh();
    }

    private void Refresh()
    {
        if (selectionButton == null || selectionLabel == null)
            return;

        bool showLock = Application.IsPlaying(gameObject)
            ? !selectionButton.interactable
            : selectionLabel.text == "LOCKED";
        if (locked != showLock)
        {
            locked = showLock;
            SetVerticesDirty();
        }

        if (locked)
        {
            float labelWidth = selectionLabel.GetRenderedValues().x;
            if (labelWidth <= 0)
                labelWidth = selectionLabel.preferredWidth;
            var buttonRect = (RectTransform)selectionButton.transform;
            var labelRect = selectionLabel.rectTransform;
            Vector2 iconPosition = buttonRect.InverseTransformPoint(
                labelRect.TransformPoint(labelRect.rect.center - new Vector2(labelWidth * 0.5f + 17, 0)));
            rectTransform.anchoredPosition = iconPosition - buttonRect.rect.center;
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!locked)
            return;

        // Shackle and an outlined body with a keyhole.
        AddRectangle(mesh, -6, 0, -4, 7);
        AddRectangle(mesh, 4, 0, 6, 7);
        AddRectangle(mesh, -4, 7, 4, 9);
        AddRectangle(mesh, -9, -9, 9, -7);
        AddRectangle(mesh, -9, -1, 9, 1);
        AddRectangle(mesh, -9, -7, -7, -1);
        AddRectangle(mesh, 7, -7, 9, -1);
        AddRectangle(mesh, -1, -6, 1, -2);
    }

    private void AddRectangle(VertexHelper mesh, float left, float bottom, float right, float top)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(new Vector2(left, bottom), color, Vector2.zero);
        mesh.AddVert(new Vector2(left, top), color, Vector2.zero);
        mesh.AddVert(new Vector2(right, top), color, Vector2.zero);
        mesh.AddVert(new Vector2(right, bottom), color, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 2, first + 3, first);
    }
}
