using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class AuthUIController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject loginPanel;
    [SerializeField] private GameObject registerPanel;

    [Header("Login UI")]
    [SerializeField] private TMP_InputField loginUsername;
    [SerializeField] private TMP_InputField loginPassword;
    [SerializeField] private Button loginButton;
    [SerializeField] private Button goRegisterButton;
    [SerializeField] private Button quitButton;

    [Header("Register UI")]
    [SerializeField] private TMP_InputField registerUsername;
    [SerializeField] private TMP_InputField registerPassword;
    [SerializeField] private TMP_InputField registerConfirm;
    [SerializeField] private Button registerNowButton;
    [SerializeField] private Button backButton;

    [Header("Popup")]
    [SerializeField] private GameObject errorPopupObject;

    private DatabaseManager dbManager;
    private UserRepository userRepo;
    private ErrorPopup errorPopup;

    private void Start()
    {
        dbManager = DatabaseManager.Instance;
        userRepo = dbManager.UserRepo; // Obtener repositorio ORM
        if (errorPopupObject != null)
        {
            errorPopup = errorPopupObject.GetComponent<ErrorPopup>();
        }

        ShowLogin();

        loginButton.onClick.AddListener(OnLoginClicked);
        goRegisterButton.onClick.AddListener(ShowRegister);
        quitButton.onClick.AddListener(OnQuitClicked);
        registerNowButton.onClick.AddListener(OnRegisterClicked);
        backButton.onClick.AddListener(ShowLogin);
    }

    private void ShowLogin()
    {
        loginPanel.SetActive(true);
        registerPanel.SetActive(false);
        ClearLogin();
        ClearRegister();
    }

    private void ShowRegister()
    {
        loginPanel.SetActive(false);
        registerPanel.SetActive(true);
        ClearRegister();
    }

    private void OnLoginClicked()
    {
        if (errorPopup == null) return;

        string u = loginUsername.text;
        string p = loginPassword.text;

        if (string.IsNullOrEmpty(u) || string.IsNullOrEmpty(p))
        {
            errorPopup.ShowError("Please fill in all fields");
            return;
        }

        // Usar repositorio ORM con mensajes de error detallados
        if (userRepo.LoginUser(u, p, out string errorMsg))
        {
            // Obtener el usuario para guardar también su ID
            User loggedInUser = userRepo.GetUserByUsername(u);
            if (loggedInUser != null)
            {
                PlayerPrefs.SetString("CurrentUser", u);
                PlayerPrefs.SetInt("CurrentUserId", loggedInUser.UserId);
                Debug.Log($"[AuthUIController] Login exitoso: {u} (ID: {loggedInUser.UserId})");
                SceneManager.LoadScene("DashboardScene");
            }
            else
            {
                errorPopup.ShowError("Usuario no encontrado después del login");
            }
        }
        else
        {
            errorPopup.ShowError(errorMsg);
            loginPassword.text = string.Empty;
        }
    }

    private void OnRegisterClicked()
    {
        if (errorPopup == null) return;

        string u = registerUsername.text;
        string p = registerPassword.text;
        string c = registerConfirm.text;

        if (string.IsNullOrEmpty(u) || string.IsNullOrEmpty(p))
        {
            errorPopup.ShowError("Please fill in all fields");
            return;
        }
        if (p != c)
        {
            errorPopup.ShowError("Passwords do not match");
            return;
        }
        if (p.Length < 8)
        {
            errorPopup.ShowError("Password must be at least 8 characters long");
            return;
        }

        // Usar repositorio ORM con mensajes de error detallados
        if (userRepo.RegisterUser(u, p, out string errorMsg))
        {
            errorPopup.ShowError("Registration successful! Returning to login...");
            Invoke(nameof(ShowLogin), 1.5f);
        }
        else
        {
            errorPopup.ShowError(errorMsg);
        }
    }

    private void ClearLogin()
    {
        loginUsername.text = string.Empty;
        loginPassword.text = string.Empty;
    }

    private void ClearRegister()
    {
        registerUsername.text = string.Empty;
        registerPassword.text = string.Empty;
        registerConfirm.text = string.Empty;
    }

    private void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
