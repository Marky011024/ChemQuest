using UnityEngine;
using UnityEngine.EventSystems;

public class Stage3Level3PairDropZone : MonoBehaviour, IDropHandler
{
    public bool RequiresBondPair;
    [HideInInspector] public Stage3Level3Game Game;
    private Stage3Level3PairDrag placedPair;
    public bool IsCorrect => placedPair != null && placedPair.IsBondPair == RequiresBondPair;

    public void ResetZone() { placedPair=null; }

    public void OnDrop(PointerEventData eventData)
    {
        if (placedPair!=null || Game==null || !Game.CanInteract) return;
        var token=eventData.pointerDrag==null?null:
            eventData.pointerDrag.GetComponent<Stage3Level3PairDrag>();
        if(token==null || token.Accepted || token.Game!=Game) return;
        placedPair=token;
        token.Accept();
        Game.PairPlaced(this, token.IsBondPair);
    }
}