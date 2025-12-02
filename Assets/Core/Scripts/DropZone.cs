using UnityEngine;
using UnityEngine.EventSystems;

// This script remains on the "Execution Area" panel.
// Its sole responsibility is to validate and accept dropped commands.
public class DropZone : MonoBehaviour, IDropHandler
{
    public int maxCommands = 4;

    public void OnDrop(PointerEventData eventData)
    {
        // La lógica de soltar ahora se maneja centralizadamente en PuzzleUIController.HandleEndDrag
        // Este método se mantiene para cumplir con la interfaz IDropHandler y detectar el evento.
    }
}