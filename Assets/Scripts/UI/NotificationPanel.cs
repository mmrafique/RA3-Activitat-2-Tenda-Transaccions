using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

/// <summary>
/// Panel de notificaciones para mostrar mensajes al usuario
/// </summary>
public class NotificationPanel : MonoBehaviour
{
    private static NotificationPanel instance;

    [SerializeField] private Transform notificationContainer;
    [SerializeField] private float notificationDuration = 3f;
    [SerializeField] private Color successColor = Color.green;
    [SerializeField] private Color errorColor = Color.red;
    [SerializeField] private Color infoColor = Color.white;
    [SerializeField] private float notificationWidth = 560f;
    [SerializeField] private float notificationHeight = 120f;
    [SerializeField] private float textPaddingHorizontal = 18f;
    [SerializeField] private float textPaddingVertical = 12f;
    [SerializeField] private int notificationFontSize = 22;

    public static NotificationPanel Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<NotificationPanel>();
                if (instance == null)
                {
                    GameObject obj = new GameObject("NotificationPanel");
                    instance = obj.AddComponent<NotificationPanel>();
                }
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
        EnsureNotificationContainer();
    }

    private void EnsureNotificationContainer()
    {
        if (notificationContainer != null)
            return;

        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("[NotificationPanel] No se encontro Canvas en la escena");
            return;
        }

        Transform existing = canvas.transform.Find("NotificationsRoot");
        if (existing != null)
        {
            notificationContainer = existing;
            return;
        }

        GameObject containerObj = new GameObject("NotificationsRoot", typeof(RectTransform), typeof(VerticalLayoutGroup));
        containerObj.transform.SetParent(canvas.transform, false);

        RectTransform rect = containerObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -20f);
        rect.sizeDelta = new Vector2(620f, 420f);

        VerticalLayoutGroup layout = containerObj.GetComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.spacing = 12f;
        layout.childControlHeight = false;
        layout.childControlWidth = false;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = false;

        notificationContainer = containerObj.transform;
    }

    /// <summary>
    /// Muestra un mensaje de notificación éxitosa
    /// </summary>
    public void ShowSuccess(string message)
    {
        ShowNotification(message, successColor);
    }

    /// <summary>
    /// Muestra un mensaje de error
    /// </summary>
    public void ShowError(string message)
    {
        ShowNotification(message, errorColor);
    }

    /// <summary>
    /// Muestra un mensaje de información
    /// </summary>
    public void ShowInfo(string message)
    {
        ShowNotification(message, infoColor);
    }

    /// <summary>
    /// Muestra una notificación genérica
    /// </summary>
    private void ShowNotification(string message, Color color)
    {
        EnsureNotificationContainer();

        if (notificationContainer == null)
        {
            Debug.LogWarning("[NotificationPanel] Container no configurado, mostrando en consola: " + message);
            return;
        }

        StartCoroutine(DisplayNotificationCoroutine(message, color));
    }

    private IEnumerator DisplayNotificationCoroutine(string message, Color color)
    {
        // Crear notificación con UI básico (texto + fondo)
        GameObject notif = new GameObject("Notification");
        notif.transform.SetParent(notificationContainer);

        RectTransform rectTransform = notif.AddComponent<RectTransform>();
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.sizeDelta = new Vector2(notificationWidth, notificationHeight);

        // Fondo del mensaje
        Image background = notif.AddComponent<Image>();
        background.color = new Color(0, 0, 0, 0.8f);

        // Componente de layout para centrar el texto
        LayoutElement layout = notif.AddComponent<LayoutElement>();
        layout.preferredWidth = notificationWidth;
        layout.preferredHeight = notificationHeight;

        // Texto del mensaje (hijo independiente para evitar conflictos de layout/render)
        GameObject textObj = new GameObject("Message", typeof(RectTransform));
        textObj.transform.SetParent(notif.transform, false);

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(textPaddingHorizontal, textPaddingVertical);
        textRect.offsetMax = new Vector2(-textPaddingHorizontal, -textPaddingVertical);

        // Si TMP no tiene font por defecto configurada, usar Text clasico como fallback.
        if (TMP_Settings.defaultFontAsset != null)
        {
            TextMeshProUGUI textComponent = textObj.AddComponent<TextMeshProUGUI>();
            textComponent.text = message;
            textComponent.font = TMP_Settings.defaultFontAsset;
            textComponent.fontSize = notificationFontSize;
            textComponent.fontStyle = FontStyles.Bold;
            textComponent.alignment = TextAlignmentOptions.Center;
            textComponent.color = color;
            textComponent.enableWordWrapping = true;
        }
        else
        {
            Text fallbackText = textObj.AddComponent<Text>();
            fallbackText.text = message;
            fallbackText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            fallbackText.fontSize = notificationFontSize;
            fallbackText.fontStyle = FontStyle.Bold;
            fallbackText.alignment = TextAnchor.MiddleCenter;
            fallbackText.color = color;
            fallbackText.horizontalOverflow = HorizontalWrapMode.Wrap;
            fallbackText.verticalOverflow = VerticalWrapMode.Truncate;
        }

        // Esperar antes de destruir
        yield return new WaitForSeconds(notificationDuration);

        Destroy(notif);
    }
}
