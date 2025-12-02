using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class BattleUIManager : MonoBehaviour
{
    [Header("Referencias Principales")]
    [SerializeField] private GameObject battleUIPanel;
    [SerializeField] private Image enemyImage;
    [SerializeField] private TMP_InputField commandInput;
    [SerializeField] private Button commandListButton;
    [SerializeField] private Button executeButton;

    [Header("Ayuda de Comandos")]
    [SerializeField] private CommandHelperUI commandHelperUI; // --- NUEVO ---

    [Header("Nuevos Elementos UI")]
    [SerializeField] private Slider timeLimitSlider;
    [SerializeField] private Image timerFillImage; 
    [SerializeField] private GameObject consolePanel;
    private Animator enemyAnimator;

    [Header("Contenedor de Información")]
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text playerLevelText;
    [SerializeField] private HeartUI heartUI;

    [Header("Contenedor de Estado")]
    [SerializeField] private Transform statusEffectContainer;
    [SerializeField] private GameObject commandIconPrefab; 

    [Header("Contenedor de Errores")]
    [SerializeField] private Transform errorContainer;  
    private Vector3 originalErrorPos; 

    [Header("Consola de Depuración")]
    [SerializeField] private TMP_Text consoleText;
    [Tooltip("Velocidad a la que aparecen las letras (segundos por letra).")]
    [SerializeField] private float typewriterSpeed = 0.02f; 

    // Variables internas para efectos
    private Coroutine typingCoroutine;

    [Header("Barras de Vida")]
    [SerializeField] private TMP_Text enemyHealthText; 

    public void UpdateEnemyHealthBar(int currentHealth, int maxHealth)
    {
        if (enemyHealthText != null)
        {
            enemyHealthText.text = $"{currentHealth} / {maxHealth}";
        }
    }

    void Awake()
    {
        if (enemyImage != null) enemyAnimator = enemyImage.GetComponent<Animator>();
    }

    void Start()
    {
        executeButton.onClick.AddListener(OnExecutePressed);
        if (battleUIPanel != null) battleUIPanel.SetActive(false);

        // --- NUEVO: Configurar botón de ayuda ---
        if (commandListButton != null && commandHelperUI != null)
        {
            commandListButton.onClick.AddListener(() => commandHelperUI.Toggle());
        }
    }

    // --- NUEVO: Método para inicializar la lista de comandos (llamado desde BattleManager) ---
    public void InitializeCommandHelper(List<Comand> commands)
    {
        if (commandHelperUI != null)
        {
            commandHelperUI.Initialize(commands, OnCommandSelectedFromHelper);
        }
    }

    private void OnCommandSelectedFromHelper(string commandKeyword)
    {
        if (commandInput != null)
        {
            // Agregamos el comando al input. 
            // Si ya hay texto, añadimos una coma y espacio.
            if (string.IsNullOrEmpty(commandInput.text))
            {
                commandInput.text = commandKeyword;
            }
            else
            {
                commandInput.text += ", " + commandKeyword;
            }
            
            // Opcional: Cerrar el panel al seleccionar
            // commandHelperUI.Hide(); 
        }
    }

    public void UpdateCommandStatusUI(List<Comand> playerCommands, Comand activeBuffCmd = null, int turnsLeft = 0)
    {
        // 1. Limpiar
        foreach (Transform child in statusEffectContainer) Destroy(child.gameObject);
        foreach (Transform child in errorContainer) Destroy(child.gameObject);

        // 2. Repartir
        foreach (var cmd in playerCommands)
        {
            Transform targetContainer;
            Sprite targetSprite;
            Color targetColor;

            // Determinar caja (Estado vs Error)
            if (cmd.isBroken)
            {
                targetContainer = errorContainer;
                targetSprite = (cmd.brokenIcon != null) ? cmd.brokenIcon : cmd.icon;
                targetColor = (cmd.brokenIcon != null) ? Color.white : Color.gray;
            }
            else
            {
                targetContainer = statusEffectContainer;
                targetSprite = cmd.icon;
                targetColor = Color.white;
            }

            // Instanciar
            GameObject newIcon = Instantiate(commandIconPrefab, targetContainer);
            Image iconImage = newIcon.GetComponent<Image>();
            
            // --- NUEVO: Buscar el componente de texto dentro del icono ---
            TMP_Text turnsText = newIcon.GetComponentInChildren<TMP_Text>();

            if (iconImage != null)
            {
                iconImage.sprite = targetSprite;
                iconImage.color = targetColor;
            }

            // --- LÓGICA DEL NÚMERO ---
            if (turnsText != null)
            {
                // Si este comando es el que está dando el buff actualmente Y no está roto
                if (cmd == activeBuffCmd && !cmd.isBroken && turnsLeft > 0)
                {
                    turnsText.text = turnsLeft.ToString(); // Muestra "3", "2", "1"
                    turnsText.gameObject.SetActive(true);
                }
                else
                {
                    turnsText.text = ""; // No mostrar nada
                    turnsText.gameObject.SetActive(false);
                }
            }
        }
    }

    private void OnExecutePressed() 
    {
        string playerInput = commandInput.text;
        if (!string.IsNullOrEmpty(playerInput))
        {
            BattleManager.Instance.ProcessPlayerCommands(playerInput);
            commandInput.text = ""; 
            commandInput.ActivateInputField(); 
        }
    }

    // --- MÉTODOS VISUALES MEJORADOS ---

    public void ShowBattleUI(bool show)
    {
        if (battleUIPanel != null)
        {
            battleUIPanel.SetActive(show);
            // Si lo activamos, reseteamos el color del timer
            if(show && timerFillImage != null) timerFillImage.color = Color.green;
        }
    }

    public void UpdateEnemySprite(Sprite sprite)
    {
        if (enemyImage != null) enemyImage.sprite = sprite;
    }

    // --- MEJORA 1: EFECTO MÁQUINA DE ESCRIBIR ---
    public void LogToConsole(string message)
    {
        if (consoleText != null)
        {
            // Si ya había un texto escribiéndose, lo detenemos
            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            
            // Iniciamos la nueva escritura
            typingCoroutine = StartCoroutine(TypewriterEffect(message));
        }
    }

    private IEnumerator TypewriterEffect(string message)
    {
        consoleText.text = ""; // Limpiamos el texto
        foreach (char letter in message.ToCharArray())
        {
            consoleText.text += letter; // Añadimos letra por letra
            yield return new WaitForSeconds(typewriterSpeed);
        }
    }

    public void UpdatePlayerInfo(string playerName, int level)
    {
        if (playerNameText != null) playerNameText.text = playerName;
        if (playerLevelText != null) playerLevelText.text = "LV. " + level;
    }

    // --- MEJORA 3: TIMER CON CAMBIO DE COLOR ---
    public void UpdateTimer(float value)
    {
        if (timeLimitSlider != null)
        {
            timeLimitSlider.value = value;

            if (timerFillImage != null)
            {
                if (value > 0.5f)
                    timerFillImage.color = Color.green; // Tiempo de sobra
                else if (value > 0.2f)
                    timerFillImage.color = Color.yellow; // ¡Cuidado!
                else
                    timerFillImage.color = Color.red; // ¡PÁNICO!
            }
        }
    }

    public void ShowConsole(bool show)
    {
        if (consolePanel != null) consolePanel.SetActive(show);
    }

    // --- MEJORA 4: FLASH AL ENEMIGO CUANDO RECIBE DAÑO ---
    public void TriggerEnemyAnimation(string triggerName)
    {
        if (enemyAnimator != null)
        {
            enemyAnimator.SetTrigger(triggerName);

            // Si es daño, hagamos que parpadee rojo
            if (triggerName == "Damage" || triggerName == "TakeDamage")
            {
                StartCoroutine(FlashEnemyRed());
            }
        }
    }

    private IEnumerator FlashEnemyRed()
    {
        if (enemyImage != null)
        {
            Color original = Color.white;
            enemyImage.color = Color.red; // Se pone rojo
            yield return new WaitForSeconds(0.1f);
            enemyImage.color = original; // Vuelve a la normalidad
            yield return new WaitForSeconds(0.1f);
            enemyImage.color = Color.red; 
            yield return new WaitForSeconds(0.1f);
            enemyImage.color = original;
        }
    }
}