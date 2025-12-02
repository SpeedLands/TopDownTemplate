using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MapController_Dynamic : MonoBehaviour
{
    public static MapController_Dynamic Instance { get; private set; }

    [Header("Referencias UI")]
    public RectTransform mapParent;      // El contenedor que se mueve
    public RectTransform playerIcon;     // La carita de Chuy
    public GameObject areaPrefab;        // El prefab del cuadrito de sala
    
    [Header("Referencias Mundo")]
    public GameObject mapBounds;         // El objeto padre con los Colliders en el juego
    public PolygonCollider2D initialArea;

    [Header("Configuración Visual")]
    public float mapScale = 10f;
    public float iconSpeed = 10f;        // Velocidad de movimiento de la carita

    [Header("Colores de Estado")]
    public Color colorCurrent = Color.green;   // Donde estás ahora
    public Color colorVisited = Color.gray;    // Donde ya fuiste
    public Color colorLocked  = new Color(0,0,0,0.5f); // Donde no has ido (o invisible)

    // Diccionarios para buscar rápido
    private Dictionary<string, RectTransform> uiAreas = new Dictionary<string, RectTransform>();
    private Dictionary<string, Image> uiImages = new Dictionary<string, Image>();
    
    // Historial de exploración
    private HashSet<string> visitedAreas = new HashSet<string>();

    // Variables de movimiento suave
    private Vector2 targetIconPos;

    private void Awake()
    {
        // Singleton mejorado
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        // Opcional: Generar el mapa al inicio si ya tienes las referencias
        if(mapBounds != null) GenerateMap();
    }

    private void Update()
    {
        // MEJORA 1: Movimiento Suave del Icono
        if (playerIcon != null)
        {
            playerIcon.anchoredPosition = Vector2.Lerp(playerIcon.anchoredPosition, targetIconPos, Time.deltaTime * iconSpeed);
        }
    }

    public void GenerateMap(PolygonCollider2D startArea = null)
    {
        ClearMap();

        // Obtener todas las áreas del mundo real
        PolygonCollider2D[] worldAreas = mapBounds.GetComponentsInChildren<PolygonCollider2D>();
        
        foreach (PolygonCollider2D area in worldAreas)
        {
            CreateAreaUI(area);
        }

        // Definir zona inicial
        PolygonCollider2D current = startArea != null ? startArea : initialArea;
        if (current != null)
        {
            UpdateCurrentArea(current.name);
        }
    }

    private void ClearMap()
    {
        foreach (Transform child in mapParent) Destroy(child.gameObject);
        uiAreas.Clear();
        uiImages.Clear();
    }

    private void CreateAreaUI(PolygonCollider2D area)
    {
        // Instanciar UI
        GameObject newUI = Instantiate(areaPrefab, mapParent);
        RectTransform rect = newUI.GetComponent<RectTransform>();
        Image img = newUI.GetComponent<Image>();

        // Calcular posición y tamaño basado en el Collider real
        Bounds bounds = area.bounds;
        rect.sizeDelta = new Vector2(bounds.size.x * mapScale, bounds.size.y * mapScale);
        
        // Invertimos Y si el mapa sale al revés (pasa mucho en UI), si no, quita el menos (-)
        rect.anchoredPosition = new Vector2(bounds.center.x, bounds.center.y) * mapScale;

        newUI.name = area.name;

        // Guardar referencias
        uiAreas[area.name] = rect;
        uiImages[area.name] = img;

        // Estado inicial: Bloqueado/No visitado
        img.color = colorLocked; 
        
        // Opcional: Si quieres que las no visitadas sean invisibles:
        // newUI.SetActive(false); 
    }

    public void UpdateCurrentArea(string areaName)
    {
        // Agregamos al historial de visitados
        if (!visitedAreas.Contains(areaName))
        {
            visitedAreas.Add(areaName);
        }

        // MEJORA 2: Actualizar colores (Logica de Niebla de Guerra)
        foreach (var kvp in uiImages)
        {
            string id = kvp.Key;
            Image img = kvp.Value;

            if (id == areaName)
            {
                img.color = colorCurrent;     // Estás aquí
                
                // Si ocultaste las salas, activala:
                // img.gameObject.SetActive(true);
            }
            else if (visitedAreas.Contains(id))
            {
                img.color = colorVisited;     // Ya pasaste por aquí
                // img.gameObject.SetActive(true);
            }
            else
            {
                img.color = colorLocked;      // No has ido
            }
        }

        MovePlayerIcon(areaName);
    }

    private void MovePlayerIcon(string areaName)
    {
        if (uiAreas.TryGetValue(areaName, out RectTransform targetRect))
        {
            // En lugar de moverlo de golpe, establecemos el destino
            targetIconPos = targetRect.anchoredPosition;

            // MEJORA 3: Centrar el mapa (Opcional)
            // Esto mueve todo el mapa para que la sala actual quede en el centro de la pantalla
            // mapParent.anchoredPosition = -targetIconPos; 
        }
    }

    public List<string> GetVisitedAreasData()
    {
        return new List<string>(visitedAreas);
    }

    // 2. Para CARGAR: Recibe la lista guardada y actualiza el mapa
    public void LoadVisitedAreasData(List<string> loadedAreas)
    {
        if (loadedAreas == null) return;

        // Convertimos la lista de vuelta a HashSet
        visitedAreas = new HashSet<string>(loadedAreas);

        // Forzamos una actualización visual de todos los cuadritos
        foreach (var kvp in uiImages)
        {
            string id = kvp.Key;
            Image img = kvp.Value;

            if (visitedAreas.Contains(id))
            {
                // Si no es la actual pero ya la visité, ponla gris
                if (img.color != colorCurrent) 
                    img.color = colorVisited;
            }
            // (Opcional) Si ocultaste las salas no visitadas, aquí las activas
        }
    }
}