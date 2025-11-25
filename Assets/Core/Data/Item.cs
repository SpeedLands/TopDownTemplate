using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 1. Definimos los tipos de efectos posibles fuera de la clase
public enum ItemEffectType
{
    None,   // No hace nada (ej. una llave, basura)
    Heal,   // Cura vida
    Damage  // Daña vida (ej. comida podrida, veneno)
}

public class Item : MonoBehaviour
{
    [Header("Data")]
    public DiceItem diceData;
    public int ID;
    public string itemName;
    public int quantity = 1;

    [Header("Configuración de Uso")] // --- NUEVO ---
    [Tooltip("¿Qué hace este objeto al usarse?")]
    public ItemEffectType effectType; 
    [Tooltip("Cantidad de vida que cura o quita.")]
    public int effectAmount = 1; // Por defecto 1 (un cuarto de corazón)

    private TMP_Text quantityText;
    private Collider2D itemColider;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        quantityText = GetComponentInChildren<TMP_Text>();
        updateQuantityDisplay();
        itemColider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Collect()
    {
        if (itemColider != null) itemColider.enabled = false;
        else Debug.LogWarning("Se llamó a Collect() en un item sin Collider2D.");
        
        StartCoroutine(CollectAnimationRoutine());
    }

    private IEnumerator CollectAnimationRoutine()
    {
        if (spriteRenderer == null)
        {
            Destroy(gameObject);
            yield break;
        }

        float duration = 0.3f;
        float timer = 0f;
        Vector3 origialScale = transform.localScale;
        Vector3 targetScale = origialScale * 1.5f;
        Color originalColor = spriteRenderer.color;
        Color targetColor = new Color(originalColor.r, originalColor.g, originalColor.b, 0f);

        while (timer < duration)
        {
            transform.localScale = Vector3.Lerp(origialScale, targetScale, timer / duration);
            spriteRenderer.color = Color.Lerp(originalColor, targetColor, timer / duration);
            timer += Time.deltaTime;
            yield return null;
        }

        Destroy(gameObject);
    }

    public void updateQuantityDisplay()
    {
        if (quantityText != null)
        {
            quantityText.text = quantity > 1 ? quantity.ToString() : "";
        }
    }

    public void AddToStack(int amount = 1)
    {
        quantity += amount;
        updateQuantityDisplay();
    }

    public int RemoveStack(int amount = 1)
    {
        int removed = Mathf.Min(amount, quantity);
        quantity -= removed;
        updateQuantityDisplay();
        return removed;
    }

    public GameObject CloneItem(int newQuantity)
    {
        GameObject clone = Instantiate(gameObject);
        Item cloneItem = clone.GetComponent<Item>();
        cloneItem.quantity = newQuantity;
        cloneItem.updateQuantityDisplay();
        return clone;
    }

    public virtual void ShowPopUp()
    {
        Sprite itemIcon = GetComponent<Image>().sprite;
        if (ItemPickupUIController.Instance != null)
        {
            ItemPickupUIController.Instance.ShowItemPickup(itemName, itemIcon);
        }
    }

    // --- AQUÍ ESTÁ LA MAGIA ---
    public virtual void UseItem()
    {
        Debug.Log($"Usando item: {itemName}");

        // 1. Buscamos al jugador (PlayerHealth)
        // Usamos FindFirstObjectByType (es el nuevo nombre de FindAnyObjectByType en versiones nuevas, ambos sirven)
        PlayerHealth playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (playerHealth != null)
        {
            bool usedSuccessfully = false;

            // 2. Aplicamos el efecto según lo que configuraste en el Inspector
            switch (effectType)
            {
                case ItemEffectType.Heal:
                    // Opcional: Solo usar si no tiene la vida llena
                    // if (playerHealth.currentHealth < playerHealth.maxHealth) { ... }
                    
                    playerHealth.Heal(effectAmount);
                    SoundEffectManager.Play("Heal"); // Sonido
                    Debug.Log($"¡{itemName} curó {effectAmount} de vida!");
                    usedSuccessfully = true;
                    break;

                case ItemEffectType.Damage:
                    playerHealth.TakeDamage(effectAmount);
                    // El sonido de daño ya lo maneja PlayerHealth
                    Debug.Log($"¡Auch! {itemName} te hizo {effectAmount} de daño.");
                    usedSuccessfully = true;
                    break;

                case ItemEffectType.None:
                    Debug.Log($"{itemName} no tiene un efecto de uso directo.");
                    SoundEffectManager.Play("Error"); // Sonido de que no se puede usar
                    break;
            }

            // 3. Si se usó con éxito (era consumible), lo gastamos del inventario
            if (usedSuccessfully)
            {
                ConsumeItem();
            }
        }
    }

    // Función auxiliar para restar 1 al inventario
    private void ConsumeItem()
    {
        // Si este item es parte del inventario global, debemos avisarle al controlador
        if (InventoryController.Instance != null)
        {
            // Opción A: Si tienes un método para usar items en el Controller
            // InventoryController.Instance.ConsumeItem(this);
            
            // Opción B (Más directa según tu lógica actual):
            // Restamos cantidad visualmente
            RemoveStack(1);

            // Si la cantidad llega a 0, el InventoryController debería encargarse de destruir el objeto UI
            // O podemos forzar la actualización aquí:
            if (quantity <= 0)
            {
                Destroy(gameObject); 
                // Nota: Asegúrate de que el InventoryController sepa que este slot quedó vacío
                // para que no intente guardar un item fantasma.
            }
        }
    }
}