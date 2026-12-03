
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class H2OWaterBondManager : MonoBehaviour, IDropHandler
{
    [Header("Bond Configuration")]
    [SerializeField] private Image bondDropZoneImage;
    [SerializeField] private TMP_Text sharedElectronPair;

    [Header("Water Puzzle Manager")]
    [SerializeField] private H2OWaterPuzzleManager puzzleManager;

    [Header("Bond Side")]
    [SerializeField] private bool isLeftBond = true;

    private int electronsAccepted = 0;
    private bool bondCompleted = false;
    private int oxygenElectrons;
    public bool IsFilled => electronsAccepted == 2;
    public bool IsCorrect => IsFilled && oxygenElectrons == 1;

    public void ResetPlacement()
    {
        electronsAccepted = 0;
        oxygenElectrons = 0;
        if (sharedElectronPair != null) sharedElectronPair.gameObject.SetActive(false);
    }

    private void Start()
    {
        if (sharedElectronPair != null)
            sharedElectronPair.gameObject.SetActive(false);
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (bondCompleted || electronsAccepted >= 2 || Time.timeScale <= 0f)
            return;

        GameObject droppedObject = eventData.pointerDrag;

        if (droppedObject == null)
            return;

        H2DraggableElectron electron =
            droppedObject.GetComponent<H2DraggableElectron>();

        // Only an available electron can be placed in this slot.
        if (electron == null || !electron.enabled || !electron.CanDrag || electron.IsHydrogenPuzzleElectron)
        {
            Debug.Log("Invalid object dropped on water bond zone!");
            return;
        }

        electronsAccepted++;
        if (electron.IsOxygenElectron) oxygenElectrons++;

        electron.MarkAccepted();
        droppedObject.SetActive(false);

        Debug.Log(
            (isLeftBond ? "Left" : "Right") +
            " water bond: " + electronsAccepted + "/2"
        );

        if (sharedElectronPair != null)
        {
            sharedElectronPair.text = (new string('O', oxygenElectrons) +
                new string('H', electronsAccepted - oxygenElectrons)).PadRight(2, '○').Insert(1, "  ");
            sharedElectronPair.gameObject.SetActive(true);
        }
    }

    public void ConfirmPlacement()
    {
        if (bondCompleted)
            return;

        bondCompleted = true;

        if (bondDropZoneImage != null)
        {
            bondDropZoneImage.color =
                new Color32(56, 189, 248, 255);
        }

        if (sharedElectronPair != null)
            sharedElectronPair.gameObject.SetActive(true);

        if (puzzleManager != null)
        {
            puzzleManager.BondCompleted(isLeftBond);
        }
        else
        {
            Debug.LogWarning(
                "H2OWaterPuzzleManager is not assigned!"
            );
        }
    }
}
