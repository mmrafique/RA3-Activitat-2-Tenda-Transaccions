using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Controlador de UI para gestión de usuarios (listar y borrar)
/// </summary>
public class UserManagementUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Transform userListContainer;
    [SerializeField] private GameObject userItemPrefab;
    [SerializeField] private Button backButton;
    [SerializeField] private Button deleteAllButton;
    [SerializeField] private Button refreshButton;
    [SerializeField] private TextMeshProUGUI userCountText;
    [SerializeField] private GameObject noUsersMessage;

    [Header("Popup Confirmation")]
    [SerializeField] private GameObject confirmationPopup;
    [SerializeField] private TextMeshProUGUI confirmationText;
    [SerializeField] private Button confirmYesButton;
    [SerializeField] private Button confirmNoButton;

    private UserRepository userRepo;
    private List<GameObject> spawnedItems = new List<GameObject>();

    // Almacena el ID del usuario a eliminar (para confirmación)
    private int userToDeleteId = -1;
    private bool deleteAllPending = false;

    private void Start()
    {
        // Obtener repositorio desde DatabaseManager
        userRepo = DatabaseManager.Instance.UserRepo;

        // Configurar botones
        backButton.onClick.AddListener(OnBackClicked);
        deleteAllButton.onClick.AddListener(OnDeleteAllClicked);
        refreshButton.onClick.AddListener(LoadUserList);

        // Configurar popup de confirmación
        if (confirmationPopup != null)
        {
            confirmationPopup.SetActive(false);
            confirmYesButton.onClick.AddListener(OnConfirmYes);
            confirmNoButton.onClick.AddListener(OnConfirmNo);
        }

        // Cargar lista al inicio
        LoadUserList();
    }

    /// <summary>
    /// Cargar y mostrar la lista de usuarios
    /// </summary>
    private void LoadUserList()
    {
        // Limpiar lista anterior
        ClearUserList();

        // Obtener usuarios desde BD con ORM
        List<User> users = userRepo.GetAllUsers();
        int count = users.Count;

        // Actualizar contador
        if (userCountText != null)
        {
            userCountText.text = $"Total usuarios: {count}";
        }

        // Mostrar/ocultar mensaje de "no hay usuarios"
        if (noUsersMessage != null)
        {
            noUsersMessage.SetActive(count == 0);
        }

        // Instanciar un prefab por cada usuario
        foreach (var user in users)
        {
            GameObject itemGO = Instantiate(userItemPrefab, userListContainer);
            UserItemUI itemUI = itemGO.GetComponent<UserItemUI>();

            if (itemUI != null)
            {
                itemUI.Setup(user, OnDeleteUserClicked);
            }

            spawnedItems.Add(itemGO);
        }

        Debug.Log($"[UserManagementUI] {count} usuarios cargados desde BD");
    }

    /// <summary>
    /// Limpiar lista visual
    /// </summary>
    private void ClearUserList()
    {
        foreach (var item in spawnedItems)
        {
            if (item != null)
                Destroy(item);
        }
        spawnedItems.Clear();
    }

    /// <summary>
    /// Callback cuando se pulsa eliminar un usuario
    /// </summary>
    private void OnDeleteUserClicked(User user)
    {
        userToDeleteId = user.UserId;
        deleteAllPending = false;

        ShowConfirmation($"¿Eliminar usuario '{user.Username}'?");
    }

    /// <summary>
    /// Callback cuando se pulsa "Eliminar todos"
    /// </summary>
    private void OnDeleteAllClicked()
    {
        int count = userRepo.CountUsers();
        if (count == 0)
        {
            Debug.Log("[UserManagementUI] No hay usuarios para eliminar");
            return;
        }

        userToDeleteId = -1;
        deleteAllPending = true;

        ShowConfirmation($"¿Eliminar TODOS los {count} usuarios?\n(Esta acción no se puede deshacer)");
    }

    /// <summary>
    /// Mostrar popup de confirmación
    /// </summary>
    private void ShowConfirmation(string message)
    {
        if (confirmationPopup != null)
        {
            confirmationText.text = message;
            confirmationPopup.SetActive(true);
        }
    }

    /// <summary>
    /// Confirmar eliminación
    /// </summary>
    private void OnConfirmYes()
    {
        if (confirmationPopup != null)
            confirmationPopup.SetActive(false);

        // Obtener ID del usuario actualmente en sesión
        int currentUserId = PlayerPrefs.GetInt("CurrentUserId", -1);

        if (deleteAllPending)
        {
            // Eliminar TODOS los usuarios → siempre volver a LoginScene
            if (userRepo.DeleteAllUsers(out string errorMsg))
            {
                Debug.Log("[UserManagementUI] Todos los usuarios eliminados");
                PlayerPrefs.DeleteKey("CurrentUser");
                PlayerPrefs.DeleteKey("CurrentUserId");
                SceneManager.LoadScene("LoginScene");
            }
            else
            {
                Debug.LogError($"[UserManagementUI] Error al eliminar todos: {errorMsg}");
            }
        }
        else if (userToDeleteId > 0)
        {
            // Eliminar usuario individual
            if (userRepo.DeleteUser(userToDeleteId, out string errorMsg))
            {
                Debug.Log($"[UserManagementUI] Usuario ID={userToDeleteId} eliminado");

                // Si se eliminó el usuario actual → volver a LoginScene
                if (userToDeleteId == currentUserId)
                {
                    Debug.Log("[UserManagementUI] Usuario actual eliminado. Redirigiendo a Login...");
                    PlayerPrefs.DeleteKey("CurrentUser");
                    PlayerPrefs.DeleteKey("CurrentUserId");
                    SceneManager.LoadScene("LoginScene");
                }
                else
                {
                    // Si es otro usuario → solo refrescar la lista
                    Debug.Log("[UserManagementUI] Se eliminó otro usuario. Actualizando lista...");
                    LoadUserList();
                }
            }
            else
            {
                Debug.LogError($"[UserManagementUI] Error al eliminar: {errorMsg}");
            }
        }

        // Reset
        userToDeleteId = -1;
        deleteAllPending = false;
    }

    /// <summary>
    /// Cancelar eliminación
    /// </summary>
    private void OnConfirmNo()
    {
        if (confirmationPopup != null)
            confirmationPopup.SetActive(false);

        userToDeleteId = -1;
        deleteAllPending = false;
    }

    /// <summary>
    /// Volver al dashboard
    /// </summary>
    private void OnBackClicked()
    {
        SceneManager.LoadScene("DashboardScene");
    }
}
