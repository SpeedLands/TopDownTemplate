using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EndingController : MonoBehaviour
{
    [Header("Ending Settings")]
    [Tooltip("Assign the UI GameObject that contains the ending text here. It will be enabled when the player enters the zone.")]
    public GameObject endingTextObject;

    [Tooltip("How long to wait after the text appears before returning to the menu.")]
    public float waitTime = 5f;

    [Tooltip("Name of the menu scene to load.")]
    public string menuSceneName = "Menu";

    private bool isTriggered = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isTriggered) return;

        // Check for Player tag to ensure only the player triggers the ending
        if (other.CompareTag("Player"))
        {
            isTriggered = true;
            StartCoroutine(PlayEndingSequence());
        }
    }

    private IEnumerator PlayEndingSequence()
    {
        // 1. Fade to Black
        // We use the existing ScreenFade singleton if it exists.
        if (ScreenFade.Instance != null)
        {
            // Call the async method. Since we are in a coroutine, we just fire it.
            // We wait for 1 second to ensure the fade completes visually.
            var _ = ScreenFade.Instance.FadeOut();
        }

        // Wait for the fade to finish (ScreenFade usually takes 0.5s, so 1s is safe)
        yield return new WaitForSeconds(1.0f);

        // 2. Show the Narrative Text
        if (endingTextObject != null)
        {
            endingTextObject.SetActive(true);
        }

        // 3. Wait for the player to read
        yield return new WaitForSeconds(waitTime);

        // 4. Return to Main Menu
        SceneManager.LoadScene(menuSceneName);
    }
}
