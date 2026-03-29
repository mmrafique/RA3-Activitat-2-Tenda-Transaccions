using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

/// <summary>
/// Interfaz de usuario para la tienda (compra/venta de items)
/// </summary>
public class StoreUI : MonoBehaviour
{
    public static event Action<int> InventoryUpdated;

    private TransactionHandler transactionHandler;
    private CatalogManager catalogManager;
    private InventoryStore inventoryStore;
    private AuthService authService;

    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text moneyText;
    [SerializeField] private TMP_Dropdown itemDropdown;
    [SerializeField] private TMP_InputField quantityInput;
    [SerializeField] private Button buyButton;
    [SerializeField] private Button sellButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text itemDescriptionText;
    [SerializeField] private TMP_Text itemPriceText;

    private int currentUserId = -1;

    private void Start()
    {
        // Inicializar referencias
        transactionHandler = TransactionHandler.Instance;
        catalogManager = new CatalogManager();
        inventoryStore = new InventoryStore();
        authService = PersistenceService.Instance.AuthService;

        // Conectar eventos de botones
        if (buyButton != null)
            buyButton.onClick.AddListener(OnBuyClick);
        if (sellButton != null)
            sellButton.onClick.AddListener(OnSellClick);
        if (closeButton != null)
            closeButton.onClick.AddListener(OnCloseClick);
        if (itemDropdown != null)
            itemDropdown.onValueChanged.AddListener(OnItemSelected);
        if (quantityInput != null)
            quantityInput.onEndEdit.AddListener(OnQuantityChanged);

        // Cargar lista de items
        LoadItemList();
    }

    /// <summary>
    /// Abre la tienda para un usuario específico
    /// </summary>
    public void OpenStore(int userId)
    {
        currentUserId = userId;
        gameObject.SetActive(true);
        RefreshUI();
    }

    /// <summary>
    /// Cierra la tienda
    /// </summary>
    public void CloseStore()
    {
        gameObject.SetActive(false);
        currentUserId = -1;
    }

    private void OnCloseClick()
    {
        CloseStore();
    }

    /// <summary>
    /// Realiza la compra del item seleccionado
    /// </summary>
    private void OnBuyClick()
    {
        if (currentUserId < 0)
        {
            NotificationPanel.Instance?.ShowError("Usuario no valido");
            return;
        }

        if (itemDropdown == null || itemDropdown.value < 0)
        {
            NotificationPanel.Instance?.ShowError("Selecciona un item primero");
            return;
        }

        if (!int.TryParse(quantityInput?.text ?? "1", out int quantity) || quantity <= 0)
        {
            NotificationPanel.Instance?.ShowError("Cantidad no valida");
            return;
        }

        // Obtener el item seleccionado
        var allItems = catalogManager.GetAllItems();
        if (itemDropdown.value >= allItems.Count)
        {
            NotificationPanel.Instance?.ShowError("Item no encontrado");
            return;
        }

        Item selectedItem = allItems[itemDropdown.value];

        // Realizar transacción de compra
        if (transactionHandler.BuyItem(currentUserId, selectedItem.id_item, quantity, out string errorMsg))
        {
            NotificationPanel.Instance?.ShowSuccess($"¡Compra exitosa! {quantity}x {selectedItem.nombre}");
            RefreshUI();
            InventoryUpdated?.Invoke(currentUserId);
        }
        else
        {
            NotificationPanel.Instance?.ShowError($"Compra fallida: {errorMsg}");
        }
    }

    /// <summary>
    /// Realiza la venta del item seleccionado
    /// </summary>
    private void OnSellClick()
    {
        if (currentUserId < 0)
        {
            NotificationPanel.Instance?.ShowError("Usuario no valido");
            return;
        }

        if (itemDropdown == null || itemDropdown.value < 0)
        {
            NotificationPanel.Instance?.ShowError("Selecciona un item primero");
            return;
        }

        if (!int.TryParse(quantityInput?.text ?? "1", out int quantity) || quantity <= 0)
        {
            NotificationPanel.Instance?.ShowError("Cantidad no valida");
            return;
        }

        // Obtener el item seleccionado
        var allItems = catalogManager.GetAllItems();
        if (itemDropdown.value >= allItems.Count)
        {
            NotificationPanel.Instance?.ShowError("Item no encontrado");
            return;
        }

        Item selectedItem = allItems[itemDropdown.value];

        // Realizar transacción de venta
        if (transactionHandler.SellItem(currentUserId, selectedItem.id_item, quantity, out string errorMsg))
        {
            NotificationPanel.Instance?.ShowSuccess($"¡Venta exitosa! {quantity}x {selectedItem.nombre}");
            RefreshUI();
            InventoryUpdated?.Invoke(currentUserId);
        }
        else
        {
            NotificationPanel.Instance?.ShowError($"Venta fallida: {errorMsg}");
        }
    }

    /// <summary>
    /// Se ejecuta cuando se selecciona un item del dropdown
    /// </summary>
    private void OnItemSelected(int index)
    {
        UpdateItemInfo(index);
    }

    /// <summary>
    /// Se ejecuta cuando cambia la cantidad
    /// </summary>
    private void OnQuantityChanged(string value)
    {
        // Validar que sea un número positivo
        if (!int.TryParse(value, out int quantity) || quantity < 0)
        {
            if (quantityInput != null)
                quantityInput.text = "1";
        }
    }

    /// <summary>
    /// Carga la lista de items disponibles en el dropdown
    /// </summary>
    private void LoadItemList()
    {
        if (itemDropdown == null)
            return;

        itemDropdown.ClearOptions();
        var items = catalogManager.GetAllItems();

        var options = new System.Collections.Generic.List<TMP_Dropdown.OptionData>();
        foreach (var item in items)
        {
            options.Add(new TMP_Dropdown.OptionData(item.nombre));
        }

        itemDropdown.AddOptions(options);

        if (options.Count > 0)
            UpdateItemInfo(0);
    }

    /// <summary>
    /// Actualiza la información del item seleccionado
    /// </summary>
    private void UpdateItemInfo(int index)
    {
        var items = catalogManager.GetAllItems();
        if (index < 0 || index >= items.Count)
            return;

        Item item = items[index];

        if (itemDescriptionText != null)
            itemDescriptionText.text = item.descripcion;

        if (itemPriceText != null)
            itemPriceText.text = $"Precio: {item.precio_base} dinero (Venta: {Mathf.FloorToInt(item.precio_base * 0.8f)})";

        if (quantityInput != null)
            quantityInput.text = "1";
    }

    /// <summary>
    /// Refresca la interfaz con la información actual del usuario
    /// </summary>
    private void RefreshUI()
    {
        if (currentUserId < 0)
            return;

        User user = authService.GetUserById(currentUserId);
        if (user != null && moneyText != null)
        {
            moneyText.text = $"Dinero: {user.Money}";
        }
    }
}
