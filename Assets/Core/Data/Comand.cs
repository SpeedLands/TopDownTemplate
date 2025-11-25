using UnityEngine;

[CreateAssetMenu(fileName = "Nuevo Comando", menuName = "Batalla/Comando")]
public class Comand : ScriptableObject
{
    [Header("Información Básica")]
    public string comandKeyword; 
    [TextArea] public string description; 
    
    [Header("Iconos")]
    public Sprite icon;       
    public Sprite brokenIcon; 

    [Header("Reglas del Comando")]
    public bool isBroken = false; 
    public int maxUses = 1; 
    
    [Header("Efectos")]
    public int power; // Daño, Curación o Cantidad de aumento
    
    // --- NUEVO: DURACIÓN DEL EFECTO ---
    [Tooltip("Si es 0, es instantáneo. Si es mayor a 0, dura X turnos (ej. Potenciación).")]
    public int effectDuration = 0; 

    public void Reset()
    {
        isBroken = false;
        // (Aquí podrías resetear cosas futuras si lo necesitas)
    }
}