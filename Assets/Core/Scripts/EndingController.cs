using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class EndingController : MonoBehaviour
{
    [Header("Ending Settings")]
    [Tooltip("Assign the TextMeshPro UI component here.")]
    public TMP_Text endingText;

    [Tooltip("The message to display.")]
    [TextArea]
    public string endingMessage = "Has llegado al final, ya no hay nada más que hacer. Este mundo dejará de existir...";

    [Tooltip("Time in seconds between each character.")]
    public float typingSpeed = 0.05f;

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

        // 2. Show the Narrative Text with Typewriter Effect
        if (endingText != null)
        {
            endingText.gameObject.SetActive(true);
            endingText.text = ""; // Clear any existing text (like "Loading...")

            foreach (char letter in endingMessage.ToCharArray())
            {
                endingText.text += letter;
                yield return new WaitForSeconds(typingSpeed);
            }
        }

        // 3. Wait for the player to read
        yield return new WaitForSeconds(waitTime);

        // 4. Return to Main Menu
        SceneManager.LoadScene(menuSceneName);
    }
}
