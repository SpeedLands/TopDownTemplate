using UnityEngine;
using System.Collections;

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance;
    private AudioSource audioSource;

    [Header("Configuración")]
    public float fadeDuration = 1.0f; // Tiempo que tarda en cambiar la música

    // Variables para recordar la música anterior
    private AudioClip musicBeforeCombat;
    private float timeBeforeCombat;
    private bool isCombatMusicPlaying = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            audioSource = GetComponent<AudioSource>();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        // Si ya hay un clip asignado en el AudioSource al inicio, asegúrate de que suene
        if (audioSource.clip != null && !audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    // --- FUNCIONES PÚBLICAS ---

    // 1. Para cambiar música normal (niveles, menús)
    public static void PlayMusic(AudioClip newClip)
    {
        if (Instance.audioSource.clip == newClip) return; // Si es la misma, no hace nada
        
        Instance.StartCoroutine(Instance.FadeToNewMusic(newClip, 0));
        Instance.isCombatMusicPlaying = false;
    }

    // 2. Para entrar en combate
    public static void EnterCombat(AudioClip combatClip)
    {
        if (Instance.isCombatMusicPlaying) return; // Si ya estamos en combate, ignorar

        // Guardamos qué sonaba y en qué segundo iba
        Instance.musicBeforeCombat = Instance.audioSource.clip;
        Instance.timeBeforeCombat = Instance.audioSource.time;
        Instance.isCombatMusicPlaying = true;

        // Cambiamos a música de batalla (empezando desde el inicio: 0)
        Instance.StartCoroutine(Instance.FadeToNewMusic(combatClip, 0));
    }

    // 3. Para salir del combate y reanudar
    public static void ExitCombat()
    {
        if (!Instance.isCombatMusicPlaying) return; // Si no estamos en combate, ignorar

        if (Instance.musicBeforeCombat != null)
        {
            // Volvemos a la música guardada en el tiempo guardado
            Instance.StartCoroutine(Instance.FadeToNewMusic(Instance.musicBeforeCombat, Instance.timeBeforeCombat));
        }
        else
        {
            // Si no había música antes, solo paramos o bajamos volumen
            Instance.audioSource.Stop();
        }
        
        Instance.isCombatMusicPlaying = false;
    }

    // --- RUTINA DE TRANSICIÓN (FADE) ---
    
    private IEnumerator FadeToNewMusic(AudioClip newClip, float startTime)
    {
        // 1. Bajar volumen gradualmente
        float startVolume = audioSource.volume;
        
        while (audioSource.volume > 0)
        {
            audioSource.volume -= startVolume * Time.deltaTime / (fadeDuration / 2);
            yield return null;
        }

        // 2. Cambiar la canción y el tiempo
        audioSource.Stop();
        audioSource.clip = newClip;
        audioSource.time = startTime; // <--- AQUÍ ES DONDE OCURRE LA MAGIA DE REANUDAR
        audioSource.Play();

        // 3. Subir volumen gradualmente
        while (audioSource.volume < startVolume)
        {
            audioSource.volume += startVolume * Time.deltaTime / (fadeDuration / 2);
            yield return null;
        }
        
        audioSource.volume = startVolume; // Asegurar que quede al volumen original
    }
}