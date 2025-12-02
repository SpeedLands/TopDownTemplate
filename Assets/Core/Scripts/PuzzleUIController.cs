using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using TMPro;

public class PuzzleUIController : MonoBehaviour
{
    public static PuzzleUIController Instance { get; private set; }

    [Header("UI Panels & Areas")]
    [SerializeField] private GameObject puzzleScreen;
    [SerializeField] private Transform commandPalette;
    [SerializeField] private Transform executionArea;
    [SerializeField] private Button executeButton;
    [SerializeField] private Button closeButton; // Botón para cerrar
    [SerializeField] private Button resetButton; // Botón para reiniciar
    [SerializeField] private TextMeshProUGUI attemptsText; // Texto para intentos

    void Awake()
    {
        if (Instance != null && Instance != this) Destroy(gameObject);
        else Instance = this;

        executeButton.onClick.AddListener(OnExecuteButtonPressed);
        // --- LÓGICA AÑADIDA ---
        closeButton.onClick.AddListener(OnCloseButtonPressed);
        if (resetButton != null) resetButton.onClick.AddListener(OnResetButtonPressed);
    }

    // --- NUEVO MÉTODO ---
    private void OnCloseButtonPressed()
    {
        // El PuzzleManager se encarga de la lógica de descarga.
        PuzzleManager.Instance.UnloadPuzzle();
    }

    private void OnResetButtonPressed()
    {
        PuzzleManager.Instance.ResetPuzzle();
    }

    public void UpdateAttemptsText(int current, int max)
    {
        if (attemptsText != null)
        {
            attemptsText.text = $"Intentos: {current}/{max}";
            // Opcional: Cambiar color si se acerca al límite
            if (current >= max) attemptsText.color = Color.red;
            else attemptsText.color = Color.white;
        }
    }

    public void ShowPuzzleScreen(bool show, LevelData levelData = null)
    {
        puzzleScreen.SetActive(show);
        if (show && levelData != null)
        {
            PopulateCommandPalette(levelData.allowedCommands);
        }
        else
        {
            ClearCommandPalette();
            ClearExecutionArea();
        }
    }

    private void PopulateCommandPalette(List<GameObject> allowedCommands)
    {
        ClearCommandPalette();
        foreach (GameObject commandPrefab in allowedCommands)
        {
            Instantiate(commandPrefab, commandPalette);
        }
    }

    private void ClearCommandPalette()
    {
        foreach (Transform child in commandPalette) Destroy(child.gameObject);
    }

    private void ClearExecutionArea()
    {
        foreach (Transform child in executionArea) Destroy(child.gameObject);
    }

    public void OnExecuteButtonPressed()
    {
        List<Command> commandSequence = new List<Command>();
        foreach (Transform child in executionArea)
        {
            CommandUIMetadata metadata = child.GetComponent<CommandUIMetadata>();
            if (metadata != null)
            {
                Command command = CreateCommandFromType(metadata.commandType);
                if (command != null) commandSequence.Add(command);
            }
        }

        if (commandSequence.Count > 0)
        {
            PuzzleManager.Instance.ExecuteCommandSequence(commandSequence);
        }
    }

    private Command CreateCommandFromType(CommandType type)
    {
        switch (type)
        {
            case CommandType.MoveForward: return new MoveForwardCommand();
            case CommandType.TurnRight:   return new TurnRightCommand();
            case CommandType.TurnLeft:    return new TurnLeftCommand();
            case CommandType.ToggleSpikes: return new ToggleSpikesCommand();
            default: return null;
        }
    }

    // --- Lógica de Arrastrar y Soltar con Placeholder ---

    private GameObject placeholder;

    public void HandleBeginDrag(DraggableCommandUI command)
    {
        // Crear placeholder
        placeholder = new GameObject("Placeholder");
        LayoutElement le = placeholder.AddComponent<LayoutElement>();
        le.preferredWidth = command.GetComponent<LayoutElement>() ? command.GetComponent<LayoutElement>().preferredWidth : 100;
        le.preferredHeight = command.GetComponent<LayoutElement>() ? command.GetComponent<LayoutElement>().preferredHeight : 50;
        le.flexibleWidth = 0;
        le.flexibleHeight = 0;

        placeholder.transform.SetParent(command.transform.parent);
        placeholder.transform.SetSiblingIndex(command.transform.GetSiblingIndex());

        // Mover comando al root para arrastrar libremente
        command.transform.SetParent(transform.root);
        command.GetCanvasGroup().blocksRaycasts = false;
        command.GetCanvasGroup().alpha = 0.6f;
    }

    public void HandleDrag(DraggableCommandUI command, PointerEventData eventData)
    {
        command.GetComponent<RectTransform>().position = eventData.position;

        // Detectar si estamos sobre una DropZone válida
        DropZone dropZone = null;
        if (eventData.pointerEnter != null)
        {
            dropZone = eventData.pointerEnter.GetComponentInParent<DropZone>();
        }

        if (dropZone != null)
        {
            if (placeholder.transform.parent != dropZone.transform)
            {
                placeholder.transform.SetParent(dropZone.transform);
            }
            
            // Calcular índice basado en posición Y
            int newSiblingIndex = dropZone.transform.childCount;
            for (int i = 0; i < dropZone.transform.childCount; i++)
            {
                // Ignorar el placeholder mismo al calcular el índice
                if (dropZone.transform.GetChild(i) == placeholder.transform) continue;

                if (command.transform.position.y > dropZone.transform.GetChild(i).position.y)
                {
                    newSiblingIndex = i;
                    if (placeholder.transform.GetSiblingIndex() < newSiblingIndex)
                        newSiblingIndex--;
                    break;
                }
            }
            placeholder.transform.SetSiblingIndex(newSiblingIndex);
            placeholder.SetActive(true); // Mostrar placeholder
        }
        else
        {
            // Si no estamos sobre una DropZone, ocultar placeholder (indicador de eliminación)
            placeholder.SetActive(false);
            if (placeholder.transform.parent != transform.root) // Mover fuera para no afectar layout
                placeholder.transform.SetParent(transform.root);
        }
    }

    public void HandleEndDrag(DraggableCommandUI command, PointerEventData eventData)
    {
        command.GetCanvasGroup().blocksRaycasts = true;
        command.GetCanvasGroup().alpha = 1f;

        // Si el placeholder está activo y en una DropZone, mover el comando allí
        if (placeholder != null && placeholder.activeSelf && placeholder.transform.parent.GetComponent<DropZone>() != null)
        {
            command.transform.SetParent(placeholder.transform.parent);
            command.transform.SetSiblingIndex(placeholder.transform.GetSiblingIndex());
            Destroy(placeholder);
        }
        else
        {
            // Lógica de "Safe Drag":
            // 1. Si se suelta sobre la CommandPalette -> Eliminar (Devolver a la paleta)
            // 2. Si se suelta en el vacío -> Cancelar (Volver a posición original)
            
            bool droppedOnPalette = false;
            if (eventData.pointerEnter != null)
            {
                // Comprobamos si el objeto bajo el puntero es la paleta o hijo de ella
                if (eventData.pointerEnter.transform == commandPalette || eventData.pointerEnter.transform.IsChildOf(commandPalette))
                {
                    droppedOnPalette = true;
                }
            }

            if (droppedOnPalette)
            {
                // Eliminar explícitamente
                // Destroy(command.gameObject);
                command.transform.SetParent(commandPalette.transform);
                // command.transform.SetSiblingIndex(placeholder.transform.GetSiblingIndex());
            
            }
            else
            {
                // Soltado en el vacío (o lugar inválido)
                if (command.IsSpawned())
                {
                    // Si era un comando nuevo (arrastrado desde la paleta), cancelamos la creación
                    Destroy(command.gameObject);
                }
                else
                {
                    // Si era un comando existente, cancelamos el movimiento (vuelve a su sitio)
                    command.ReturnToOriginalParent();
                }
            }
            
            if (placeholder != null) Destroy(placeholder);
        }
    }

    public void SpawnCommandForDragging(GameObject commandPrefab, PointerEventData eventData)
    {
        GameObject newCommandInstance = Instantiate(commandPrefab, transform.root);
        DraggableCommandUI draggable = newCommandInstance.GetComponent<DraggableCommandUI>();
        draggable.MarkAsSpawned();

        // Iniciar arrastre manualmente
        eventData.pointerDrag = newCommandInstance;
        // Importante: Llamar a HandleBeginDrag para crear el placeholder inmediatamente
        HandleBeginDrag(draggable); 
        // No llamamos a ExecuteEvents.beginDragHandler porque ya lo estamos manejando nosotros
    }
}