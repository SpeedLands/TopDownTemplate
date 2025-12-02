using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    [Header("Player Attributes")]
    [Tooltip("The player's current level.")]
    public int level = 1;

    [Tooltip("The player's programming skill level.")]
    public int programmingSkill = 1;

    [Tooltip("Vida base INICIAL (sin contar nivel ni dados).")]
    public int baseMaxHealth = 12;
    [HideInInspector] public int maxHealth; // Vida TOTAL calculada

    [Tooltip("Daño base INICIAL (sin contar nivel ni dados).")]
    public int baseAttack = 1;  
    [HideInInspector] public int baseDamage; // Daño TOTAL calculado

    [Header("Progression")]
    public int currentExperience = 0;
    public int experienceForNextLevel = 100;

    // Variable interna para guardar cuánto reducen los dados el error
    private float currentFailureReduction = 0f; 

    private InventoryController inventory;

    public event System.Action OnStatsChanged;

    void Awake()
    {
        inventory = FindAnyObjectByType<InventoryController>();
    }

    void Start()
    {
        RecalculateStats();
    }

    public void RecalculateStats()
    {
        // 1. CÁLCULO BASE (CORREGIDO)
        // Usamos baseMaxHealth y baseAttack (los fijos), NO los acumulados.
        int currentTotalHealth = baseMaxHealth + ((level - 1) * 4);
        
        // ¡AQUÍ ESTABA EL ERROR DEL 9! 
        // Antes usabas 'baseDamage', ahora usamos 'baseAttack'.
        int currentTotalDamage = baseAttack + (level - 1); 
        
        float currentTotalReduction = 0f;
        
        // 2. SUMAR DADOS
        if (inventory != null && inventory.inventoryPanel != null) 
        {
            foreach (Transform slotTransform in inventory.inventoryPanel.transform) 
            {
                Slot slot = slotTransform.GetComponent<Slot>();
                if (slot != null && slot.currentItem != null) 
                {
                    Item item = slot.currentItem.GetComponent<Item>();
                    if (item != null && item.diceData != null) 
                    {
                        currentTotalDamage += item.diceData.damageBonus;
                        currentTotalHealth += item.diceData.maxHealthBonus;
                        
                        // Ahora sí sumamos la reducción de error
                        currentTotalReduction += item.diceData.failureChanceReduction;
                    }
                }
            }
        }

        // 3. APLICAR RESULTADOS
        this.maxHealth = currentTotalHealth;
        this.baseDamage = currentTotalDamage;
        this.currentFailureReduction = currentTotalReduction; // Guardamos la reducción para usarla luego

        // 4. ACTUALIZAR SALUD REAL
        if (GetComponent<PlayerHealth>() != null)
            GetComponent<PlayerHealth>().UpdateMaxHealthInBattle(this.maxHealth);

        // 5. ACTUALIZAR UI
        OnStatsChanged?.Invoke();

        // Debug para que veas en consola que los números ahora sí cuadran
        Debug.Log($"STATS: Nivel {level} | Vida: {maxHealth} | Daño: {baseDamage} | Reducción Error: {currentFailureReduction:P0}");
    }

    public void AddExperience(int amount)
    {
        currentExperience += amount;
        while (currentExperience >= experienceForNextLevel)
        {
            LevelUp();
        }
        OnStatsChanged?.Invoke();
    }

    private void LevelUp()
    {
        currentExperience -= experienceForNextLevel;
        level++;
        programmingSkill++;
        
        // NOTA: Ya no sumamos manualmente vida ni daño aquí.
        // RecalculateStats usará el nuevo 'level' para hacer la matemática correcta.
        
        experienceForNextLevel = Mathf.RoundToInt(experienceForNextLevel * 1.5f);

        Debug.Log($"LEVEL UP! Player is now level {level}.");
        RecalculateStats(); 
    }

    public float GetCommandFailureChance()
    {
        // 1. Probabilidad Base según Skill
        float baseChance = 0.25f - (programmingSkill * 0.02f);
        
        // 2. Restamos lo que nos dan los dados (CORREGIDO)
        float finalChance = baseChance - currentFailureReduction;

        // 3. Nunca menos de 5%
        return Mathf.Max(0.05f, finalChance);
    }

    public PlayerStatsSaveData GetStatsData()
    {
        return new PlayerStatsSaveData
        {
            level = this.level,
            programmingSkill = this.programmingSkill,
            maxHealth = this.maxHealth,
            baseDamage = this.baseDamage,
            currentExperience = this.currentExperience,
            experienceForNextLevel = this.experienceForNextLevel
        };
    }

    public void LoadStatsData(PlayerStatsSaveData data)
    {
        if (data == null) return;
        if (data.level <= 0) return;

        this.level = data.level;
        this.programmingSkill = data.programmingSkill;
        this.currentExperience = data.currentExperience;
        this.experienceForNextLevel = data.experienceForNextLevel;

        // Al cargar, recalculamos para asegurarnos que los dados se apliquen bien
        RecalculateStats(); 
    }
}