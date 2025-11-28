using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement; // <--- NECESARIO 1: Para recargar la escena

public class SaveController : MonoBehaviour
{
    [Header("UI Transiciones")]
    public CanvasGroup transitionGroup;
    public float fadeDuration = 1.0f;
    
    // Configuración para el Game Over
    [Header("Configuración Game Over")]
    public float waitBeforeReload = 3.0f; // Tiempo de espera tras morir

    private string saveLocation;
    private InventoryController inventoryController;
    private HotBarController hotBarController;
    private Chest[] chests;

    // --- NUEVO 2: Suscribirse al evento de muerte ---
    private void OnEnable()
    {
        // Si tienes el script PlayerHealth con el evento estático:
        PlayerHealth.OnPlayerDied += StartReloadSequence;
    }

    private void OnDisable()
    {
        // Siempre desuscribirse para evitar errores al cambiar de escena
        PlayerHealth.OnPlayerDied -= StartReloadSequence;
    }

    IEnumerator Start()
    {
        // (Tu código de Fade In original se mantiene igual)
        if (transitionGroup != null)
        {
            transitionGroup.alpha = 1f; 
            transitionGroup.blocksRaycasts = true; 
        }

        yield return null; 

        yield return new WaitForSeconds(0.5f);

        InitializeComponents();
        LoadGame(); // <--- Aquí carga los datos al iniciar

        if (transitionGroup != null)
        {
            float timer = 0f;
            while (timer < fadeDuration)
            {
                timer += Time.deltaTime;
                transitionGroup.alpha = Mathf.Lerp(1f, 0f, timer / fadeDuration);
                yield return null;
            }

            transitionGroup.alpha = 0f;
            transitionGroup.blocksRaycasts = false;
            PauseController.SetPause(false);
        }
    }

    // --- NUEVO 3: La secuencia de recarga ---
    // Esta función se llama automáticamente cuando el jugador muere
    private void StartReloadSequence()
    {
        StartCoroutine(ReloadGameRoutine());
    }

    IEnumerator ReloadGameRoutine()
    {
        // 1. Esperamos un poco para que el jugador vea que murió
        yield return new WaitForSeconds(waitBeforeReload);

        // 2. Fade Out (Pantalla a negro)
        if (transitionGroup != null)
        {
            transitionGroup.blocksRaycasts = true; // Bloquear clicks
            float timer = 0f;
            while (timer < fadeDuration)
            {
                timer += Time.deltaTime;
                // Lerp de 0 (transparente) a 1 (negro)
                transitionGroup.alpha = Mathf.Lerp(0f, 1f, timer / fadeDuration);
                yield return null;
            }
            transitionGroup.alpha = 1f;
        }

        // 3. Recargamos la escena actual
        // Esto reinicia todo y disparará el Start() de nuevo, cargando el JSON guardado.
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // ---------------------------------------------------------
    // --- EL RESTO DE TU CÓDIGO SIGUE IGUAL ---
    // ---------------------------------------------------------

    public void InitializeComponents()
    {
        saveLocation = Path.Combine(Application.persistentDataPath, "saveData.json");
        inventoryController = FindAnyObjectByType<InventoryController>();
        hotBarController = FindAnyObjectByType<HotBarController>();
        chests = FindObjectsByType<Chest>(FindObjectsSortMode.None);
    }

    public void SaveGame()
    {
        // (Tu lógica de guardar...)
        SaveData saveData = new SaveData
        {
            playerPosition = GameObject.FindGameObjectWithTag("Player").transform.position,
            mabBoundary = FindAnyObjectByType<CinemachineConfiner2D>().BoundingShape2D.name,
            inventorySaveData = inventoryController.GetInventoryItems(),
            hotBarSaveData = hotBarController.GetHotBarItems(),
            chestSaveData = GetChestsStates(),
            questProgressSaveData = QuestController.Instance.activeQuests,
            handinQuestIDs = QuestController.Instance.handingQuestIDs
        };

        File.WriteAllText(saveLocation, JsonUtility.ToJson(saveData));
        Debug.Log("Juego Guardado en: " + saveLocation); // Debug opcional
    }

    private List<ChestSaveData> GetChestsStates()
    {
        // (Tu lógica de cofres...)
        List<ChestSaveData> chestsStates = new List<ChestSaveData>();
        foreach (Chest chest in chests)
        {
            ChestSaveData chestSaveData = new ChestSaveData
            {
                chestID = chest.ChestID,
                isOpened = chest.IsOpened
            };
            chestsStates.Add(chestSaveData);
        }
        return chestsStates;
    }

    public void LoadGame()
    {
        // (Tu lógica de cargar...)
        if (File.Exists(saveLocation))
        {
            SaveData saveData = JsonUtility.FromJson<SaveData>(File.ReadAllText(saveLocation));
            
            // Verificamos si el jugador existe antes de moverlo (por seguridad)
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                player.transform.position = saveData.playerPosition;

            // ... resto de tu lógica de carga ...
            GameObject boundaryObj = GameObject.Find(saveData.mabBoundary);
            if (boundaryObj != null)
            {
                 PolygonCollider2D saveMapBoundary = boundaryObj.GetComponent<PolygonCollider2D>();
                 FindAnyObjectByType<CinemachineConfiner2D>().BoundingShape2D = saveMapBoundary;
                 MapController_Manual.Instance?.HighLightArea(saveData.mabBoundary);
                 MapController_Dynamic.Instance?.GenerateMap(saveMapBoundary);
            }
            
            inventoryController.SetInventoryItems(saveData.inventorySaveData);
            hotBarController.SetHotBarItems(saveData.hotBarSaveData);
            LoadChestsStates(saveData.chestSaveData);
            QuestController.Instance.LoadQuestProgress(saveData.questProgressSaveData);
            QuestController.Instance.handingQuestIDs = saveData.handinQuestIDs;
        }
        else
        {
            // Si no hay guardado, iniciamos uno nuevo
            SaveGame();
            inventoryController.SetInventoryItems(new List<InventorySaveData>());
            hotBarController.SetHotBarItems(new List<InventorySaveData>());
            MapController_Dynamic.Instance?.GenerateMap();
        }
    }

    private void LoadChestsStates(List<ChestSaveData> chestStates)
    {
        // (Tu lógica de cofres...)
        foreach (Chest chest in chests)
        {
            ChestSaveData chestSaveData = chestStates.FirstOrDefault(c => c.chestID == chest.ChestID);
            if (chestSaveData != null)
            {
                chest.SetOpened(chestSaveData.isOpened);
            }
        }
    }
}