using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class DashboardUI : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private TMP_Text welcomeText;
    [SerializeField] private Button logoutButton;
    [SerializeField] private Button inventoryButton;
    [SerializeField] private Button userManagementButton; // NUEVO: Bot\u00f3n para gesti\u00f3n de usuarios (RA3)

    private void Start()
    {
        string currentUser = PlayerPrefs.GetString("CurrentUser", "Usuario");
        welcomeText.text = "Welcome, " + currentUser;

        // Configurar botones
        logoutButton.onClick.AddListener(OnLogoutButtonClicked);

        // NUEVO: Conectar botón de inventario
        if (inventoryButton != null)
        {
            inventoryButton.onClick.AddListener(OnInventoryButtonClicked);
        }
        // NUEVO: Conectar bot\u00f3n de gesti\u00f3n de usuarios (RA3)
        if (userManagementButton != null)
        {
            userManagementButton.onClick.AddListener(OnUserManagementButtonClicked);
        }    }

    private void OnLogoutButtonClicked()
    {
        PlayerPrefs.DeleteKey("CurrentUser");
        SceneManager.LoadScene("LoginScene");
    }

    // NUEVO: Método para abrir la escena de inventario
    private void OnInventoryButtonClicked()
    {
        SceneManager.LoadScene("InventoryScene");
    }
    // NUEVO: M\u00e9todo para abrir gesti\u00f3n de usuarios (RA3)
    private void OnUserManagementButtonClicked()
    {
        SceneManager.LoadScene("UserManagementScene");
    }}
