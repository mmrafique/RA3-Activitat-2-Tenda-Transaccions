using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controlador de pestañas Inventario/Tienda para evitar configurar multiples OnClick manualmente.
/// </summary>
public class InventoryStoreTabsController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private GameObject storePanel;
    [SerializeField] private bool storeOverlayOnInventory = true;

    [Header("Buttons")]
    [SerializeField] private Button inventoryButton;
    [SerializeField] private Button storeButton;

    [Header("Store")]
    [SerializeField] private StoreUI storeUI;
    [SerializeField] private bool usePlayerPrefsUserId = true;
    [SerializeField] private int fallbackUserId = 1;

    private void Start()
    {
        if (inventoryButton != null)
            inventoryButton.onClick.AddListener(ShowInventory);

        if (storeButton != null)
            storeButton.onClick.AddListener(ShowStore);

        // Estado inicial recomendado en InventoryScene.
        ShowInventory();
    }

    public void ShowInventory()
    {
        if (inventoryPanel != null)
            inventoryPanel.SetActive(true);

        if (storePanel != null)
            storePanel.SetActive(false);
    }

    public void ShowStore()
    {
        if (!storeOverlayOnInventory && inventoryPanel != null)
            inventoryPanel.SetActive(false);

        if (storePanel != null)
            storePanel.SetActive(true);

        int userId = ResolveUserId();
        if (storeUI != null)
            storeUI.OpenStore(userId);
        else
            Debug.LogWarning("[InventoryStoreTabsController] Falta asignar StoreUI en el inspector");
    }

    private int ResolveUserId()
    {
        if (usePlayerPrefsUserId)
            return PlayerPrefs.GetInt("CurrentUserId", fallbackUserId);

        return fallbackUserId;
    }
}
