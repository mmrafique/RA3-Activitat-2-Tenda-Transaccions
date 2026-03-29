using UnityEngine;

/// <summary>
/// Gestor centralizado de errores y excepciones
/// </summary>
public class ErrorHandler : MonoBehaviour
{
    private static ErrorHandler instance;

    public static ErrorHandler Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject obj = new GameObject("ErrorHandler");
                instance = obj.AddComponent<ErrorHandler>();
                DontDestroyOnLoad(obj);
            }
            return instance;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// Registra un error en la consola y opcionalmente lo notifica al usuario
    /// </summary>
    public void LogError(string source, string errorMessage, bool notifyUser = false)
    {
        Debug.LogError($"[{source}] {errorMessage}");

        if (notifyUser && NotificationPanel.Instance != null)
        {
            NotificationPanel.Instance.ShowError(errorMessage);
        }
    }

    /// <summary>
    /// Registra una advertencia
    /// </summary>
    public void LogWarning(string source, string warningMessage)
    {
        Debug.LogWarning($"[{source}] {warningMessage}");
    }

    /// <summary>
    /// Registra información
    /// </summary>
    public void LogInfo(string source, string message)
    {
        Debug.Log($"[{source}] {message}");
    }

    /// <summary>
    /// Maneja excepciones de base de datos
    /// </summary>
    public void HandleDatabaseException(System.Exception ex, string operation, bool notifyUser = true)
    {
        string errorMsg = $"Database error during '{operation}': {ex.Message}";
        LogError("Database", errorMsg, notifyUser);
    }

    /// <summary>
    /// Maneja excepciones de transacciones
    /// </summary>
    public void HandleTransactionException(System.Exception ex, string transactionType, bool notifyUser = true)
    {
        string errorMsg = $"Transaction error ({transactionType}): {ex.Message}";
        LogError("Transaction", errorMsg, notifyUser);
    }
}
