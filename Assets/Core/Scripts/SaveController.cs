using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement; 

public class SaveController : MonoBehaviour
{
    public static SaveController Instance;

    [Header("UI Transiciones")]
    public CanvasGroup transitionGroup;
    public float fadeDuration = 1.0f;
    
    [Header("Configuración Game Over")]
    public float waitBeforeReload = 3.0f; 

    private string saveLocation;
    private InventoryController inventoryController;
    private HotBarController hotBarController;
    private Chest[] chests;
    private PlayerStats playerStats; 

    // --- NUEVO: Lista de items recolectados ---
    public List<string> collectedItems = new List<string>(); 
    public List<string> solvedPuzzles = new List<string>(); 

    public event System.Action OnDataLoaded; 
    public bool isDataLoaded = false; 

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void OnEnable()
    {
        PlayerHealth.OnPlayerDied += StartReloadSequence;
    }

    private void OnDisable()
    {
        PlayerHealth.OnPlayerDied -= StartReloadSequence;
    }

    IEnumerator Start()
    {
        if (transitionGroup != null)
        {
            transitionGroup.alpha = 1f; 
            transitionGroup.blocksRaycasts = true; 
        }

        yield return null; 

        yield return new WaitForSeconds(0.5f);

        InitializeComponents();
        LoadGame(); 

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

    private void StartReloadSequence()
    {
        StartCoroutine(ReloadGameRoutine());
    }

    IEnumerator ReloadGameRoutine()
    {
        yield return new WaitForSeconds(waitBeforeReload);
        
        // Reusamos la lógica de fade out
        yield return StartCoroutine(FadeOutSequence());

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // --- NUEVO: Función auxiliar para no repetir código de Fade Out ---
    IEnumerator FadeOutSequence()
    {
        if (transitionGroup != null)
        {
            transitionGroup.blocksRaycasts = true;
            float timer = 0f;
            while (timer < fadeDuration)
            {
                timer += Time.deltaTime;
                transitionGroup.alpha = Mathf.Lerp(0f, 1f, timer / fadeDuration);
                yield return null;
            }
            transitionGroup.alpha = 1f;
        }
    }

    // =========================================================
    // === NUEVA FUNCIONALIDAD: ELIMINAR PARTIDA Y REINICIAR ===
    // =========================================================

    // 1. Asigna esta función a tu botón de "Reiniciar Partida" o "Borrar Datos"
    public void DeleteSaveAndRestart()
    {
        StartCoroutine(DeleteSaveRoutine());
    }

    IEnumerator DeleteSaveRoutine()
    {
        // 1. Hacemos un Fade Out para que se vea elegante
        yield return StartCoroutine(FadeOutSequence());

        // 2. Aseguramos que la ruta existe (por si acaso InitializeComponents no corrió)
        if (string.IsNullOrEmpty(saveLocation))
        {
            saveLocation = Path.Combine(Application.persistentDataPath, "saveData.json");
        }

        // 3. ELIMINAMOS EL ARCHIVO
        if (File.Exists(saveLocation))
        {
            File.Delete(saveLocation);
            Debug.Log("Archivo de guardado eliminado exitosamente.");
        }
        else
        {
            Debug.LogWarning("No se encontró archivo para borrar.");
        }

        // 4. Recargamos la escena
        // Al recargar, entrará en Start() -> LoadGame() -> NO encontrará archivo -> Creará Nueva Partida
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    // =========================================================

    public void InitializeComponents()
    {
        saveLocation = Path.Combine(Application.persistentDataPath, "saveData.json");
        inventoryController = FindAnyObjectByType<InventoryController>();
        hotBarController = FindAnyObjectByType<HotBarController>();
        chests = FindObjectsByType<Chest>(FindObjectsSortMode.None);
        playerStats = FindAnyObjectByType<PlayerStats>();
    }

    public void SaveGame()
    {
        // (Tu lógica de guardado sigue igual...)
        SaveData saveData = new SaveData
        {
            playerPosition = GameObject.FindGameObjectWithTag("Player").transform.position,
            mabBoundary = FindAnyObjectByType<CinemachineConfiner2D>().BoundingShape2D.name,
            inventorySaveData = inventoryController.GetInventoryItems(),
            hotBarSaveData = hotBarController.GetHotBarItems(),
            chestSaveData = GetChestsStates(),
            questProgressSaveData = QuestController.Instance.activeQuests,
            handinQuestIDs = QuestController.Instance.handingQuestIDs,
            visitedMapAreas = MapController_Dynamic.Instance != null ? MapController_Dynamic.Instance.GetVisitedAreasData() : new List<string>(),
            collectedItems = collectedItems,
            solvedPuzzles = solvedPuzzles, // --- NUEVO ---
            playerStats = playerStats != null ? playerStats.GetStatsData() : new PlayerStatsSaveData()
        };

        File.WriteAllText(saveLocation, JsonUtility.ToJson(saveData));
        Debug.Log("Juego Guardado en: " + saveLocation); 
    }

    private List<ChestSaveData> GetChestsStates()
    {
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
        if (File.Exists(saveLocation))
        {
            // (Tu lógica de carga normal...)
            SaveData saveData = JsonUtility.FromJson<SaveData>(File.ReadAllText(saveLocation));
            
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) player.transform.position = saveData.playerPosition;

            GameObject boundaryObj = GameObject.Find(saveData.mabBoundary);
            if (boundaryObj != null)
            {
                 PolygonCollider2D saveMapBoundary = boundaryObj.GetComponent<PolygonCollider2D>();
                 FindAnyObjectByType<CinemachineConfiner2D>().BoundingShape2D = saveMapBoundary;
                 MapController_Dynamic.Instance?.GenerateMap(saveMapBoundary);
                 if (saveData.visitedMapAreas != null)
                 {
                     MapController_Dynamic.Instance?.LoadVisitedAreasData(saveData.visitedMapAreas);
                 }
            }
            
            if (playerStats != null && saveData.playerStats != null)
            {
                playerStats.LoadStatsData(saveData.playerStats);
            }
            
            inventoryController.SetInventoryItems(saveData.inventorySaveData);
            hotBarController.SetHotBarItems(saveData.hotBarSaveData);
            LoadChestsStates(saveData.chestSaveData);
            QuestController.Instance.LoadQuestProgress(saveData.questProgressSaveData);
            QuestController.Instance.handingQuestIDs = saveData.handinQuestIDs;
            
            // Cargamos items recolectados
            collectedItems = saveData.collectedItems ?? new List<string>();
            solvedPuzzles = saveData.solvedPuzzles ?? new List<string>(); // --- NUEVO ---
            
            // Eliminamos los items ya recolectados de la escena
            RemoveCollectedItems();
        }
        else
        {
            // --- AQUÍ ENTRARÁ AUTOMÁTICAMENTE CUANDO BORRES EL ARCHIVO ---
            Debug.Log("No se encontró guardado. Iniciando Nueva Partida...");
            
            inventoryController.SetInventoryItems(new List<InventorySaveData>());
            hotBarController.SetHotBarItems(new List<InventorySaveData>());
            collectedItems = new List<string>(); // Reiniciamos lista
            solvedPuzzles = new List<string>(); // Reiniciamos lista
            MapController_Dynamic.Instance?.GenerateMap();
            
            // Opcional: ¿Quieres guardar inmediatamente al empezar de cero?
            SaveGame(); 
        }

        isDataLoaded = true;
        OnDataLoaded?.Invoke();
        Debug.Log("Datos cargados y notificados.");
    }

    private void LoadChestsStates(List<ChestSaveData> chestStates)
    {
        foreach (Chest chest in chests)
        {
            ChestSaveData chestSaveData = chestStates.FirstOrDefault(c => c.chestID == chest.ChestID);
            if (chestSaveData != null)
            {
                chest.SetOpened(chestSaveData.isOpened);
            }
        }
    }

    public void LoadSavedGame()
    {
        // Primero verificamos si existe un archivo para cargar
        // (Para no reiniciar la escena por gusto si no hay nada guardado)
        if (string.IsNullOrEmpty(saveLocation))
        {
            saveLocation = Path.Combine(Application.persistentDataPath, "saveData.json");
        }

        if (File.Exists(saveLocation))
        {
            StartCoroutine(LoadGameRoutine());
        }
        else
        {
            Debug.LogWarning("¡No hay partida guardada para cargar!");
            // Opcional: Aquí podrías mostrar un mensajito en UI que diga "No hay datos guardados"
            // Por ejemplo: uiManager.ShowMessage("No hay partida guardada");
        }
    }

    IEnumerator LoadGameRoutine()
    {
        // 1. Fade Out (Pantalla a negro)
        yield return StartCoroutine(FadeOutSequence());

        // 2. Recargar la escena
        // Al recargar, el método Start() se ejecuta, llama a LoadGame(),
        // encuentra el archivo JSON y pone a Chuy donde estaba.
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ExitGame()
    {
        StartCoroutine(ExitGameRoutine());
    }

    IEnumerator ExitGameRoutine()
    {
        // 1. (Opcional) ¿Quieres guardar automáticamente al salir?
        // Si sí, descomenta la siguiente línea:
        // SaveGame(); 

        // 2. Hacemos el Fade Out para que se vea elegante antes de cerrar
        yield return StartCoroutine(FadeOutSequence());

        Debug.Log("Cerrando el juego...");

        // 3. Lógica para cerrar la aplicación
        #if UNITY_EDITOR
            // Si estamos en el editor de Unity, detenemos el modo Play
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            // Si es el juego compilado (.exe), cerramos la ventana
            Application.Quit();
        #endif
    }

    // --- NUEVO: Métodos para Items ---
    public bool IsItemCollected(string id)
    {
        return collectedItems.Contains(id);
    }

    public void MarkItemAsCollected(string id)
    {
        if (!collectedItems.Contains(id))
        {
            collectedItems.Add(id);
        }
    }

    private void RemoveCollectedItems()
    {
        Item[] allItems = FindObjectsByType<Item>(FindObjectsSortMode.None);
        foreach (Item item in allItems)
        {
            // Aseguramos que tenga ID (por si acaso Item.Start no corrió o algo falló)
            if (string.IsNullOrEmpty(item.worldID))
            {
                item.worldID = GlobalHelper.GenerateUniqueID(item.gameObject);
            }

            if (collectedItems.Contains(item.worldID))
            {
                Destroy(item.gameObject);
            }
        }
    }

    // --- NUEVO: Métodos para Puzzles ---
    public bool IsPuzzleSolved(string id)
    {
        return solvedPuzzles.Contains(id);
    }

    public void MarkPuzzleAsSolved(string id)
    {
        if (!solvedPuzzles.Contains(id))
        {
            solvedPuzzles.Add(id);
        }
    }
}