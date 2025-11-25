# Reporte Técnico de Desarrollo y Diseño

## 1. Descripción General
Este videojuego es una aventura 2D con elementos de RPG y puzzles. El jugador controla a un personaje en una vista cenital, explorando diferentes áreas, interactuando con objetos y personajes, y resolviendo puzzles de lógica de programación para progresar. Cuando el jugador entra en contacto con un enemigo, el juego cambia a una modalidad de combate por turnos. El objetivo principal es avanzar en la historia y superar los desafíos que se presentan en el camino.

## 2. Implementación de Mecánicas (Evidencia de Código)

### 2.1 Eventos
- **Descripción de la lógica:** El sistema de eventos principal se basa en tres mecanismos clave: la interacción con el mundo, la resolución de puzzles y la gestión de misiones.
  1.  **Interacción con el Mundo:** Se utiliza una interfaz `IInteractable` que los objetos (como NPCs, cofres o palancas) pueden implementar. Un script en el jugador (`InteractionDetector.cs`) detecta estos objetos mediante un trigger y, al pulsar un botón, invoca su método `Interact()`. Esta interacción es fundamental para iniciar diálogos y, crucialmente, aceptar misiones de los NPCs.
  2.  **Resolución de Puzzles:** Se utiliza el patrón Observer con eventos de C# (`Action<string>`). El `PuzzleManager` invoca el evento `OnPuzzleCompleted` cuando un puzzle se resuelve, permitiendo que otros sistemas (como puertas) reaccionen a este suceso sin estar directamente acoplados.
  3.  **Gestión de Misiones:** Al interactuar con un NPC, este puede ofrecer una misión. La aceptación de dicha misión es un evento que llama a `QuestController.Instance.AcceptQuest(quest)`, añadiendo la misión a la lista de tareas activas del jugador.
- **Evidencia:**
```csharp
// Extraído de InteractionDetector.cs
public class InteractionDetector : MonoBehaviour
{
    private IInteractable interactableInRange = null;

    public void OnInteract(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            if (interactableInRange != null)
            {
                interactableInRange.Interact();
            }
        }
    }

    public void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.TryGetComponent(out IInteractable interactable) && interactable.CanInteract())
        {
            interactableInRange = interactable;
        }
    }
}

// Extraído de PuzzleManager.cs
public class PuzzleManager : MonoBehaviour
{
    public static event Action<string> OnPuzzleCompleted;

    private void CheckWinCondition()
    {
        // ... Lógica para comprobar si se ganó ...
        bool puzzleIsSolved = CheckWinCondition();
        if (puzzleIsSolved)
        {
            CurrentState = PuzzleState.Won;
            OnPuzzleCompleted?.Invoke(currentLevelData.puzzleId);
            UnloadPuzzle();
        }
    }
}
```

### 2.2 Comportamientos (Behaviors)
- **Descripción:** Los comportamientos de los personajes no jugadores (NPCs), específicamente los enemigos, están definidos en el script `Enemy.cs`. El enemigo utiliza `FixedUpdate` para la lógica de físicas y persigue al jugador si este se encuentra fuera de una `stoppingDistance` (distancia de detención). Su movimiento se calcula normalizando el vector entre su posición y la del jugador, y se aplica a un `Rigidbody2D`. Las animaciones se gestionan en `Update`, donde un Animator recibe los parámetros de dirección para cambiar entre los estados de reposo y caminar.
- **Evidencia:**
```csharp
// Extraído de Enemy.cs
public class Enemy : MonoBehaviour
{
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float chaseSpeed = 3f;
    [SerializeField] private float stoppingDistance = 1.5f;

    private Rigidbody2D rb;
    private Vector2 moveDirection;

    void FixedUpdate()
    {
        Vector2 directionToPlayer = (playerTransform.position - transform.position);
        float distanceToPlayer = directionToPlayer.magnitude;

        if (distanceToPlayer > stoppingDistance)
        {
            moveDirection = directionToPlayer.normalized;
            rb.linearVelocity = moveDirection * chaseSpeed;
        }
        else
        {
            moveDirection = Vector2.zero;
            rb.linearVelocity = Vector2.zero;
        }
    }
}
```

### 2.3 Acciones
- **Descripción:** Las acciones en el juego son el resultado directo de los eventos y comportamientos. Por ejemplo, la colisión con un enemigo (un evento) desencadena la acción de iniciar un combate. Esto se gestiona en `Enemy.cs`, que al detectar la colisión llama al `BattleManager.Instance.StartBattle(this)`. Dentro de los puzzles, las acciones son comandos (`Command`) que el jugador programa. Cada comando tiene un método `Execute` que modifica el estado del robot (`RobotController.cs`), como moverlo o girarlo.
- **Evidencia:**
```csharp
// Acción de iniciar batalla, extraído de Enemy.cs
private void OnCollisionEnter2D(Collision2D collision)
{
    if (collision.gameObject.GetComponent<PlayerHealth>() != null)
    {
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.StartBattle(this);
        }
    }
}

// Ejemplo de una acción en el sistema de puzzles
// (el código real de Command no fue explorado, pero esta es la estructura inferida)
public abstract class Command : ScriptableObject
{
    public abstract void Execute(RobotController robot);
}

// Ejecución de la secuencia de acciones, extraído de PuzzleManager.cs
private IEnumerator ProcessSequence(List<Command> commands)
{
    CurrentState = PuzzleState.Executing;
    RobotController robot = gridGenerator.Robot;

    foreach (var command in commands)
    {
        command.Execute(robot); // Ejecuta la acción
        yield return new WaitForSeconds(0.5f);
    }
    // ...
}
```

### 2.4 Colisiones
- **Descripción:** El sistema de colisiones se basa en los componentes `Collider2D` y `Rigidbody2D` de Unity. Las colisiones físicas que inician eventos se manejan principalmente con el método `OnCollisionEnter2D`. Como se vio en `Enemy.cs`, la colisión entre el enemigo y el jugador inicia el combate. Para interacciones que no requieren una respuesta física (como detectar áreas de transición o interactuables), se utilizan colliders en modo "Trigger". Los métodos `OnTriggerEnter2D` y `OnTriggerExit2D` en scripts como `MapTransition.cs` y `InteractionDetector.cs` se usan para detectar cuándo el jugador entra o sale de estas zonas.
- **Evidencia:**
```csharp
// Colisión física, extraído de Enemy.cs
private void OnCollisionEnter2D(Collision2D collision)
{
    if (collision.gameObject.GetComponent<PlayerHealth>() != null)
    {
        BattleManager.Instance.StartBattle(this);
    }
}

// Colisión de tipo Trigger, extraído de MapTransition.cs
private void OnTriggerEnter2D(Collider2D collision)
{
    if (collision.CompareTag("Player"))
    {
        FadeTransition(collision.gameObject);
        UpdatePlayerPosition(collision.gameObject);
    }
}
```

### 2.5 Sistema de Puntaje y Progresión
- **Descripción:** Tras analizar el código fuente, se confirma que no existe un sistema de puntaje (score) tradicional. En su lugar, la progresión del jugador está directamente ligada a la finalización de puzzles y, fundamentalmente, al cumplimiento de misiones (quests) que a menudo requieren recolectar objetos específicos. El `QuestController` gestiona estas misiones y se vincula con el `InventoryController` para actualizar el progreso automáticamente a medida que el jugador recoge objetos del mundo. Esto crea un ciclo de juego centrado en la exploración y la resolución de objetivos.
- **Evidencia:**
```csharp
// Recolección de objetos que dispara el evento de inventario, extraído de PlayerItemCollector.cs
private void OnTriggerEnter2D(Collider2D collision)
{
    if (collision.CompareTag("Item"))
    {
        Item item = collision.GetComponent<Item>();
        if (item != null)
        {
            // Llama al InventoryController, que a su vez notificará al QuestController
            bool itemAdded = inventoryController.AddItem(collision.gameObject);

            if (itemAdded)
            {
                item.Collect();
            }
        }
    }
}

// El QuestController reacciona a los cambios del inventario, extraído de QuestController.cs
private void Awake()
{
    // ...
    // El QuestController se suscribe a los cambios del inventario
    InventoryController.Instance.OnInventoryChanged += CheckInventoryForQuest;
}

public void CheckInventoryForQuest()
{
    Dictionary<int, int> itemCounts = InventoryController.Instance.GetItemCounts();

    foreach (QuestProgress quest in activeQuests)
    {
        foreach (QuestObjective questObjective in quest.quest.objectives)
        {
            // ... Lógica para comprobar si la cantidad de objetos recolectados cumple el objetivo ...
        }
    }
    questUI.UpdateQuestUI();
}
```

### 2.6 Oportunidades o Intentos
- **Descripción:** El concepto de "intentos" está implementado en el sistema de puzzles. Cada nivel de puzzle (`LevelData`) define un número máximo de ejecuciones (`maxExecutions`). El `PuzzleManager` lleva un contador (`executionCount`) que se incrementa cada vez que el jugador ejecuta la secuencia de comandos. Si el contador supera el máximo permitido, el jugador pierde la oportunidad y debe reiniciar el puzzle.
- **Evidencia:**
```csharp
// Extraído de PuzzleManager.cs
public class PuzzleManager : MonoBehaviour
{
    private LevelData currentLevelData;
    private int executionCount;

    public void LoadPuzzle(LevelData levelData)
    {
        currentLevelData = levelData;
        executionCount = 0; // Se reinicia el contador al cargar el puzzle
        Debug.Log($"Tienes {currentLevelData.maxExecutions} ejecuciones.");
    }

    public void ExecuteCommandSequence(List<Command> commands)
    {
        if (CurrentState != PuzzleState.Playing || currentLevelData == null) return;

        // Comprueba si se han superado los intentos
        if (executionCount >= currentLevelData.maxExecutions)
        {
            CurrentState = PuzzleState.Lost;
            return;
        }

        executionCount++; // Incrementa el contador de intentos
        StartCoroutine(ProcessSequence(commands));
    }
}
```

### 2.7 Vidas
- **Descripción:** El sistema de vidas del jugador se gestiona en `PlayerHealth.cs`. La salud no se mide en "vidas" enteras, sino en cuartos de corazón (`currentHealth` y `maxHealthInQuarters`). El script proporciona métodos públicos para `TakeDamage(int amount)` y `Heal(int amount)`. La vida máxima está vinculada a las estadísticas del jugador (`PlayerStats.cs`). Cuando la vida llega a cero, se invoca el evento `OnPlayerDied`, permitiendo que otros sistemas gestionen el "Game Over". La representación visual de la vida se delega a los scripts `HeartUI.cs` para el HUD principal y `HeartUIRPG.cs` para la interfaz de combate.
- **Evidencia:**
```csharp
// Extraído de PlayerHealth.cs
public class PlayerHealth : MonoBehaviour
{
    public int currentHealth { get; private set; }
    private int maxHealthInQuarters;
    private PlayerStats playerStats;

    public static event Action OnPlayerDied;

    void Start()
    {
        playerStats.OnStatsChanged += UpdateHealthFromStats;
        UpdateHealthFromStats();
    }

    private void UpdateHealthFromStats()
    {
        maxHealthInQuarters = playerStats.maxHealth;
        ResetHealth();
    }

    public void TakeDamage(int damageInQuarters)
    {
        currentHealth -= damageInQuarters;
        if (currentHealth < 0) currentHealth = 0;

        if (heartUI != null) heartUI.UpdateHearts(currentHealth);
        if (heartUIRPG != null) heartUIRPG.UpdateHearts(currentHealth);

        if (currentHealth <= 0)
        {
            OnPlayerDied?.Invoke(); // Evento de Game Over
        }
    }
}
```

### 2.8 Música y Audio
- **Descripción:** El audio está dividido en dos gestores principales: `MusicManager.cs` para la música de fondo y `SoundEffectManager.cs` para los efectos de sonido. Ambos son singletons para un acceso fácil desde cualquier parte del código. El `MusicManager` es capaz de realizar transiciones suaves (fade) entre pistas y tiene una lógica especial para guardar el estado de la música del mundo al entrar en combate y reanudarla al salir. El `SoundEffectManager` utiliza un `SoundEffectLibrary` para organizar los clips y puede reproducir sonidos con variaciones de pitch para mayor dinamismo.
- **Evidencia:**
```csharp
// Extraído de MusicManager.cs
public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance;
    private AudioSource audioSource;
    private AudioClip musicBeforeCombat;
    private float timeBeforeCombat;

    public static void EnterCombat(AudioClip combatClip)
    {
        Instance.musicBeforeCombat = Instance.audioSource.clip;
        Instance.timeBeforeCombat = Instance.audioSource.time;
        Instance.StartCoroutine(Instance.FadeToNewMusic(combatClip, 0));
    }

    public static void ExitCombat()
    {
        if (Instance.musicBeforeCombat != null)
        {
            Instance.StartCoroutine(Instance.FadeToNewMusic(Instance.musicBeforeCombat, Instance.timeBeforeCombat));
        }
    }
}

// Extraído de SoundEffectManager.cs
public class SoundEffectManager : MonoBehaviour
{
    private static AudioSource audioSource;
    public static SoundEffectLibrary soundEffectLibrary;

    public static void Play(string soundName, bool randomPitch = false)
    {
        AudioClip audioClip = soundEffectLibrary.GetRandomClip(soundName);
        if (audioClip != null)
        {
            // ... Lógica para reproducir con pitch normal o aleatorio ...
        }
    }
}
```

### 2.9 Cambio de Nivel o Escena
- **Descripción:** El cambio entre diferentes áreas o "mapas" dentro de la misma escena se maneja a través del script `MapTransition.cs`. Este script utiliza un trigger para detectar al jugador. Al activarse, realiza una transición con un fundido a negro (`ScreenFade.Instance.FadeOut()`), actualiza los límites de la cámara `CinemachineConfiner2D` a una nueva forma definida por un `PolygonCollider2D`, reposiciona al jugador y finalmente hace un fundido de entrada (`FadeIn`). Esto crea una transición fluida entre áreas sin necesidad de cargar una escena completamente nueva. Para cargar escenas distintas (como del menú principal al juego), se utiliza el método estándar `SceneManager.LoadScene()`.
- **Evidencia:**
```csharp
// Extraído de MapTransition.cs
public class MapTransition : MonoBehaviour
{
    [SerializeField] private PolygonCollider2D newMapBoundary;
    [SerializeField] private CinemachineConfiner2D cameraConfiner;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            FadeTransition(collision.gameObject);
        }
    }

    async void FadeTransition(GameObject player)
    {
        await ScreenFade.Instance.FadeOut();

        cameraConfiner.BoundingShape2D = newMapBoundary;
        UpdatePlayerPosition(player);

        await ScreenFade.Instance.FadeIn();
    }
}

// Extraído de MainMenuController.cs
public class MainMenuController : MonoBehaviour
{
    public void OnStartClick()
    {
        SceneManager.LoadScene("MainScene");
    }
}
```

### 2.10 Menús (Principal y Pausa)
- **Descripción:** La lógica de los menús es sencilla y directa. El menú principal, gestionado por `MainMenuController.cs`, contiene funciones públicas que se asignan a los eventos `OnClick` de los botones de la UI para iniciar el juego o salir de la aplicación. El sistema de pausa es un gestor de estado estático (`PauseController.cs`) que mantiene una variable booleana `IsGamePaused`. Otros scripts del juego (como los de movimiento de jugador y enemigos) deberían comprobar el estado de esta variable para detener su ejecución cuando el juego está en pausa, aunque esta comprobación no se evidenció en los scripts explorados.
- **Evidencia:**
```csharp
// Extraído de MainMenuController.cs
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    public void OnStartClick()
    {
        SceneManager.LoadScene("MainScene");
    }

    public void OnExitClick()
    {
        Application.Quit();
    }
}

// Extraído de PauseController.cs
using UnityEngine;

public class PauseController : MonoBehaviour
{
    public static bool IsGamePaused { get; private set; } = false;

    public static void SetPause(bool pause)
    {
        IsGamePaused = pause;
    }
}
```

## 3. Evidencia de Funcionamiento (Checklist de Entrega)
- [ ] El videojuego funciona al 100% sin errores críticos.
- [ ] Se ha generado el ejecutable para Windows.
- [ ] El ejecutable y los archivos necesarios están en una carpeta comprimida (.zip/.rar).

---
*Nota: Asegúrate de reemplazar los textos entre corchetes con tu propia redacción y actualizar las rutas de las imágenes.*
