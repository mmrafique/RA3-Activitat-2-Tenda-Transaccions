using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class InventoryController : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI titleText;
    public Transform itemsContainer;
    public GameObject itemPrefab;
    public GameObject addItemPanel;
    public TMP_Dropdown itemsDropdown;
    public TMP_InputField quantityInput;
    public GameObject itemDetailsPanel;
    public TextMeshProUGUI detailsText;

    [Header("Stats")]
    public TextMeshProUGUI totalWeightText;
    public TextMeshProUGUI totalValueText;
    public TextMeshProUGUI itemCountText;

    [Header("Buttons")]
    public Button addItemButton;
    public Button confirmAddButton;
    public Button cancelAddButton;
    public Button closeDetailsButton;
    public Button backButton;

    private InventoryDAO inventoryDAO;
    private ItemDAO itemDAO;
    private CategoryDAO categoryDAO;
    private List<InventoryItem> currentInventory;
    private List<Item> allItems;
    private int currentUserId;

    private void OnEnable()
    {
        StoreUI.InventoryUpdated += OnStoreInventoryUpdated;
    }

    private void OnDisable()
    {
        StoreUI.InventoryUpdated -= OnStoreInventoryUpdated;
    }

    void Start()
    {
        // Inicializar DAOs
        inventoryDAO = new InventoryDAO();
        itemDAO = new ItemDAO();
        categoryDAO = new CategoryDAO();

        // Obtener usuario actual del login
        currentUserId = PlayerPrefs.GetInt("CurrentUserId", 1);
        string username = PlayerPrefs.GetString("CurrentUsername", "Jugador");

        if (titleText != null)
            titleText.text = $"Inventario de {username}";

        // Configurar botones
        if (addItemButton != null)
            addItemButton.onClick.AddListener(ShowAddItemPanel);

        if (confirmAddButton != null)
            confirmAddButton.onClick.AddListener(AddItem);

        if (cancelAddButton != null)
            cancelAddButton.onClick.AddListener(HideAddItemPanel);

        if (closeDetailsButton != null)
            closeDetailsButton.onClick.AddListener(HideItemDetails);

        if (backButton != null)
            backButton.onClick.AddListener(GoBack);

        // Inicializar
        LoadInventory();
        LoadItemsForDropdown();

        if (addItemPanel != null)
            addItemPanel.SetActive(false);

        if (itemDetailsPanel != null)
            itemDetailsPanel.SetActive(false);
    }

    /// <summary>
    /// Carga todo el inventario del usuario desde la base de datos
    /// </summary>
    public void LoadInventory()
    {
        // Limpiar items actuales
        foreach (Transform child in itemsContainer)
        {
            Destroy(child.gameObject);
        }

        // Cargar inventario desde BD
        currentInventory = inventoryDAO.GetUserInventory(currentUserId);

        // Crear UI para cada item
        foreach (InventoryItem invItem in currentInventory)
        {
            GameObject itemObj = Instantiate(itemPrefab, itemsContainer);
            InventoryItemUI itemUI = itemObj.GetComponent<InventoryItemUI>();

            if (itemUI != null)
            {
                itemUI.Setup(invItem, this);
            }
            else
            {
                Debug.LogError("InventoryItemUI component not found in prefab!");
            }
        }

        UpdateStats();
    }

    /// <summary>
    /// Carga todos los items disponibles en el dropdown
    /// </summary>
    private void LoadItemsForDropdown()
    {
        if (itemsDropdown == null)
        {
            Debug.LogWarning("itemsDropdown no está asignado");
            return;
        }

        allItems = itemDAO.GetAllItems();

        if (allItems == null || allItems.Count == 0)
        {
            Debug.LogWarning("No se encontraron items en la base de datos. Asegúrate de que la base de datos esté inicializada correctamente.");
        }
        else
        {
            Debug.Log($"Items cargados: {allItems.Count}");
        }

        itemsDropdown.ClearOptions();

        List<string> options = new List<string>();
        foreach (Item item in allItems)
        {
            options.Add(item.nombre);
        }

        itemsDropdown.AddOptions(options);
    }

    /// <summary>
    /// Muestra el panel para añadir un nuevo item
    /// </summary>
    public void ShowAddItemPanel()
    {
        if (addItemPanel != null)
        {
            addItemPanel.SetActive(true);
            if (quantityInput != null)
                quantityInput.text = "1";
        }
    }

    /// <summary>
    /// Oculta el panel de añadir item
    /// </summary>
    public void HideAddItemPanel()
    {
        if (addItemPanel != null)
            addItemPanel.SetActive(false);
    }

    /// <summary>
    /// Añade el item seleccionado al inventario
    /// </summary>
    public void AddItem()
    {
        if (itemsDropdown == null || allItems == null || allItems.Count == 0)
        {
            Debug.LogError("No items available!");
            return;
        }

        if (itemsDropdown.value < 0 || itemsDropdown.value >= allItems.Count)
        {
            Debug.LogError("Invalid dropdown selection!");
            return;
        }

        Item selectedItem = allItems[itemsDropdown.value];

        int quantity = 1;
        if (quantityInput != null && !string.IsNullOrEmpty(quantityInput.text))
        {
            if (!int.TryParse(quantityInput.text, out quantity) || quantity <= 0)
            {
                Debug.LogWarning("Cantidad debe ser un número mayor a 0");
                return;
            }
        }

        bool success = inventoryDAO.AddItemToInventory(currentUserId, selectedItem.id_item, quantity);

        if (success)
        {
            Debug.Log($"Item {selectedItem.nombre} añadido correctamente!");
            LoadInventory();
            HideAddItemPanel();
        }
        else
        {
            Debug.LogError("No se pudo añadir el item");
        }
    }

    /// <summary>
    /// Elimina o reduce la cantidad de un item
    /// </summary>
    public void RemoveItem(InventoryItem invItem)
    {
        if (invItem == null || invItem.item == null) return;

        if (invItem.item.es_acumulable && invItem.cantidad > 1)
        {
            // Reducir cantidad en 1
            inventoryDAO.UpdateItemQuantity(currentUserId, invItem.item.id_item, invItem.cantidad - 1);
        }
        else
        {
            // Eliminar completamente
            inventoryDAO.RemoveItemFromInventory(currentUserId, invItem.item.id_item);
        }

        LoadInventory();
    }

    /// <summary>
    /// Muestra los detalles completos de un item
    /// </summary>
    public void ShowItemDetails(InventoryItem invItem)
    {
        if (itemDetailsPanel == null || detailsText == null || invItem == null) return;

        itemDetailsPanel.SetActive(true);

        // Obtener categorías del item
        List<Category> categories = categoryDAO.GetCategoriesForItem(invItem.item.id_item);
        string categoriesStr = "";

        if (categories.Count > 0)
        {
            foreach (Category cat in categories)
            {
                categoriesStr += $"• {cat.nombre_categoria} ({cat.bonus_categoria})\n";
            }
        }
        else
        {
            categoriesStr = "Sin categorías\n";
        }

        // Construir texto de detalles
        detailsText.text = $"<b>{invItem.item.nombre}</b>\n\n" +
                          $"<i>{invItem.item.descripcion}</i>\n\n" +
                          $"<b>Tipo:</b> {invItem.item.tipo}\n" +
                          $"<b>Rareza:</b> {invItem.item.rareza}\n" +
                          $"<b>Precio:</b> {invItem.item.precio_base} oro\n" +
                          $"<b>Peso:</b> {invItem.item.peso} kg\n" +
                          $"<b>Cantidad:</b> {invItem.cantidad}\n" +
                          $"<b>Equipado:</b> {(invItem.equipado ? "Sí" : "No")}\n" +
                          $"<b>Acumulable:</b> {(invItem.item.es_acumulable ? "Sí" : "No")}\n" +
                          $"<b>Fecha adquisición:</b> {invItem.fecha_adquisicion}\n\n" +
                          $"<b>Categorías:</b>\n{categoriesStr}";
    }

    /// <summary>
    /// Oculta el panel de detalles
    /// </summary>
    public void HideItemDetails()
    {
        if (itemDetailsPanel != null)
            itemDetailsPanel.SetActive(false);
    }

    /// <summary>
    /// Actualiza las estadísticas del inventario
    /// </summary>
    private void UpdateStats()
    {
        if (totalWeightText != null)
        {
            float totalWeight = inventoryDAO.GetTotalWeight(currentUserId);
            totalWeightText.text = $"Peso: {totalWeight:F1} kg";
        }

        if (totalValueText != null)
        {
            int totalValue = inventoryDAO.GetTotalValue(currentUserId);
            totalValueText.text = $"Valor: {totalValue} oro";
        }

        if (itemCountText != null)
        {
            int itemCount = currentInventory != null ? currentInventory.Count : 0;
            itemCountText.text = $"Items: {itemCount}";
        }
    }

    /// <summary>
    /// Vuelve al Dashboard
    /// </summary>
    public void GoBack()
    {
        SceneManager.LoadScene("DashboardScene");
    }

    private void OnStoreInventoryUpdated(int userId)
    {
        if (userId != currentUserId)
            return;

        LoadInventory();
    }
}
