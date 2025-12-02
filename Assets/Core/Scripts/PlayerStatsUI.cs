using UnityEngine;
using TMPro;      
using UnityEngine.UI; 

public class PlayerStatsUI : MonoBehaviour
{
    [Header("Referencias")]
    public PlayerStats playerStats; 

    [Header("Textos Solicitados")]
    public TextMeshProUGUI nivelText;    // Texto: "NIVEL: 1"
    public TextMeshProUGUI danoText;     // Texto: "DAÑO: 1"
    public TextMeshProUGUI bugText;      // Texto: "TASA DE BUGS: 25%"
    public TextMeshProUGUI xpText;       // Ej: "0 / 100 XP"

    [Header("Barra de Progreso")]
    public Slider barraXP;               // Solo la barra visual

    void Start()
    {
        if (playerStats != null)
        {
            playerStats.OnStatsChanged += ActualizarUI;
            ActualizarUI();
        }
    }

    void OnDestroy()
    {
        if (playerStats != null)
            playerStats.OnStatsChanged -= ActualizarUI;
    }

    void ActualizarUI()
    {
        // 1. Nivel
        if (nivelText) 
            nivelText.text = "NIVEL: " + playerStats.level;

        // 2. Daño Base
        if (danoText) 
            danoText.text = "ATAQUE: " + playerStats.baseDamage;

        // 3. Tasa de Bugs (Probabilidad de fallo en %)
        if (bugText) 
            bugText.text = "RANGO DE ERROR: " + playerStats.GetCommandFailureChance().ToString("P0"); 

        if(xpText) xpText.text = $"{playerStats.currentExperience} / {playerStats.experienceForNextLevel} XP";

        // 4. Barra de XP (Solo visual)
        if (barraXP)
        {
            barraXP.maxValue = playerStats.experienceForNextLevel;
            barraXP.value = playerStats.currentExperience;
        }
    }
}