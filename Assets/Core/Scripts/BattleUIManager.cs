using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections; // Necesario para las corrutinas
using System.Collections.Generic;

public class BattleUIManager : MonoBehaviour
{
    [Header("Referencias Principales")]
    [SerializeField] private GameObject battleUIPanel;
    [SerializeField] private Image enemyImage;
    [SerializeField] private TMP_InputField commandInput;
    [SerializeField] private Button commandListButton;
    [SerializeField] private Button executeButton;

    [Header("Nuevos Elementos UI")]
    [SerializeField] private Slider timeLimitSlider;
    [SerializeField] private Image timerFillImage; // --- NUEVO: Arrastra aquí la imagen "Fill" dentro del Slider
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
    // [SerializeField] private TMP_Text errorCountText;
    [SerializeField] private Transform errorContainer;  
    private Vector3 originalErrorPos; // Para guardar la posición original y poder "temblar"

    [Header("Consola de Depuración")]
    [SerializeField] private TMP_Text consoleText;
    [Tooltip("Velocidad a la que aparecen las letras (segundos por letra).")]
    [SerializeField] private float typewriterSpeed = 0.02f; // --- NUEVO

    // Variables internas para efectos
    private Coroutine typingCoroutine;

    [Header("Barras de Vida")]
    // [SerializeField] private Slider enemyHealthSlider; // Arrastra aquí el slider del enemigo
    [SerializeField] private TMP_Text enemyHealthText; 

    public void UpdateEnemyHealthBar(int currentHealth, int maxHealth)
    {
        // 1. Actualizar el Slider (Visual)
        // if (enemyHealthSlider != null)
        // {
        //     float value = (float)currentHealth / maxHealth; 
        //     enemyHealthSlider.value = value;
        // }

        // 2. Actualizar el Texto Numérico (Precisión)
        // --- AQUÍ ESTÁ EL CAMBIO ---
        if (enemyHealthText != null)
        {
            // Esto escribirá algo como: "15 / 50"
            enemyHealthText.text = $"{currentHealth} / {maxHealth}";
            
            // O si prefieres que diga "HP: 15", usa esta línea:
            // enemyHealthText.text = $"HP: {currentHealth}";
        }
    }

    void Awake()
    {
        if (enemyImage != null) enemyAnimator = enemyImage.GetComponent<Animator>();
        // if (errorCountText != null) originalErrorPos = errorCountText.transform.localPosition;
    }

    void Start()
    {
        executeButton.onClick.AddListener(OnExecutePressed);
        if (battleUIPanel != null) battleUIPanel.SetActive(false);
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

    // --- MEJORA 2: SHAKE (TEMBLOR) EN ERRORES ---
    // public void UpdateErrorCount(int count)
    // {
    //     if (errorCountText != null)
    //     {
    //         errorCountText.text = count.ToString();
            
    //         // Hacemos que el texto tiemble y se ponga rojo momentáneamente
    //         StartCoroutine(ShakeElement(errorCountText.transform, originalErrorPos));
    //     }
    // }

    // private IEnumerator ShakeElement(Transform target, Vector3 originalPos)
    // {
    //     float duration = 0.3f;
    //     float magnitude = 10f; // Qué tan fuerte tiembla
    //     float elapsed = 0f;

    //     // Cambiar color a rojo (feedback visual rápido)
    //     Color originalColor = errorCountText.color;
    //     errorCountText.color = Color.red;

    //     while (elapsed < duration)
    //     {
    //         float x = Random.Range(-1f, 1f) * magnitude;
    //         float y = Random.Range(-1f, 1f) * magnitude;

    //         target.localPosition = originalPos + new Vector3(x, y, 0);

    //         elapsed += Time.deltaTime;
    //         yield return null;
    //     }

    //     target.localPosition = originalPos; // Regresar al sitio
    //     errorCountText.color = originalColor; // Regresar al color
    // }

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
            // if (triggerName == "Damage" || triggerName == "TakeDamage")
            // {
            //     StartCoroutine(FlashEnemyRed());
            // }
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