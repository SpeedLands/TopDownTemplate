using UnityEngine;

public class MusicZone : MonoBehaviour
{
    [Tooltip("La música que sonará cuando el jugador entre en esta zona.")]
    public AudioClip zoneMusic;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Solo el jugador activa el cambio de música
        if (other.CompareTag("Player"))
        {
            if (MusicManager.Instance != null)
            {
                MusicManager.PlayMusic(zoneMusic);
            }
        }
    }
}
