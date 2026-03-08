using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

/// <summary>
/// Componente para cada elemento de la lista de usuarios
/// </summary>
public class UserItemUI : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private TextMeshProUGUI usernameText;
    [SerializeField] private TextMeshProUGUI userIdText;
    [SerializeField] private TextMeshProUGUI createdAtText;
    [SerializeField] private Button deleteButton;

    private User currentUser;
    private Action<User> onDeleteCallback;

    /// <summary>
    /// Configurar el item con datos del usuario
    /// </summary>
    public void Setup(User user, Action<User> onDelete)
    {
        currentUser = user;
        onDeleteCallback = onDelete;

        // Actualizar textos
        if (usernameText != null)
            usernameText.text = user.Username;

        if (userIdText != null)
            userIdText.text = $"ID: {user.UserId}";

        if (createdAtText != null)
            createdAtText.text = $"Created: {user.CreatedAt:dd/MM/yyyy HH:mm}";

        // Configurar botón eliminar
        if (deleteButton != null)
        {
            deleteButton.onClick.RemoveAllListeners();
            deleteButton.onClick.AddListener(OnDeleteClicked);
        }
    }

    private void OnDeleteClicked()
    {
        onDeleteCallback?.Invoke(currentUser);
    }
}
