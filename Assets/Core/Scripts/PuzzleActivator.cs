using UnityEngine;

// Este componente solo necesita una referencia al LevelData.
// Su única tarea es activar el puzzle a través del PuzzleManager.
public class PuzzleActivator : MonoBehaviour, IInteractable
{
    [SerializeField] private LevelData puzzleToLoad;
    private bool isSolved = false;

    private void Start()
    {
        if (SaveController.Instance != null && SaveController.Instance.isDataLoaded)
        {
            CheckSolvedState();
        }
    }

    private void OnEnable()
    {
        if (SaveController.Instance != null)
        {
            SaveController.Instance.OnDataLoaded += CheckSolvedState;
        }
    }

    private void OnDisable()
    {
        if (SaveController.Instance != null)
        {
            SaveController.Instance.OnDataLoaded -= CheckSolvedState;
        }
    }

    private void CheckSolvedState()
    {
        if (puzzleToLoad != null && SaveController.Instance.IsPuzzleSolved(puzzleToLoad.puzzleId))
        {
            isSolved = true;
            // Opcional: Cambiar visualmente el objeto (ej. apagar pantalla)
            // GetComponent<SpriteRenderer>().color = Color.gray; 
        }
    }

    public bool CanInteract()
    {
        // Solo se puede interactuar si no hay otro puzzle activo Y no está resuelto.
        return !isSolved && PuzzleManager.Instance.CurrentState == PuzzleManager.PuzzleState.Inactive;
    }

    public void Interact()
    {
        if (CanInteract() && puzzleToLoad != null)
        {
            // Llama al singleton PuzzleManager para que se encargue de todo.
            PuzzleManager.Instance.LoadPuzzle(puzzleToLoad);
        }
        else if (isSolved)
        {
            Debug.Log("Este sistema ya ha sido hackeado.");
        }
        else
        {
            Debug.LogWarning("No se puede interactuar o no hay un LevelData asignado.", this);
        }
    }
}