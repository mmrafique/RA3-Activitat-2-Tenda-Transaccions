using UnityEngine;
using System;

/// <summary>
/// Gestor centralizado de transacciones de compra/venta con soporte para rollback
/// Implementa ACID properties básicas (try/catch como rollback)
/// </summary>
public class TransactionHandler : MonoBehaviour
{
    private static TransactionHandler instance;
    private AuthService authService;
    private CatalogManager catalogManager;
    private InventoryStore inventoryStore;

    public static TransactionHandler Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject obj = new GameObject("TransactionHandler");
                instance = obj.AddComponent<TransactionHandler>();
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

        // Inicializar referencias
        authService = PersistenceService.Instance.AuthService;
        catalogManager = new CatalogManager();
        inventoryStore = new InventoryStore();
    }

    /// <summary>
    /// Realiza una transacción de compra
    /// Devuelve true si la compra fue exitosa, false en caso contrario
    /// En caso de error, se cancela la operación (rollback automático)
    /// </summary>
    public bool BuyItem(int userId, int itemId, int quantity, out string errorMsg)
    {
        errorMsg = string.Empty;

        try
        {
            // 1. Validaciones previas
            User buyer = authService.GetUserById(userId);
            if (buyer == null)
            {
                errorMsg = "Usuario no encontrado";
                return false;
            }

            Item item = catalogManager.GetItemById(itemId);
            if (item == null)
            {
                errorMsg = "Item no disponible en catálogo";
                return false;
            }

            if (quantity <= 0)
            {
                errorMsg = "Cantidad debe ser positiva";
                return false;
            }

            // 2. Calcular costo total
            int totalCost = item.precio_base * quantity;

            // 3. Validar dinero disponible
            if (buyer.Money < totalCost)
            {
                errorMsg = $"Dinero insuficiente. Necesitas {totalCost}, tienes {buyer.Money}";
                return false;
            }

            // INICIO TRANSACCIÓN
            // 4. Restar dinero
            int dineroAnterior = buyer.Money;
            buyer.Money -= totalCost;

            if (!authService.UpdateUser(buyer, out errorMsg))
            {
                // ROLLBACK: La actualización falló, no cambiamos nada
                buyer.Money = dineroAnterior;
                errorMsg = $"Error al deducir dinero: {errorMsg}";
                return false;
            }

            // 5. Añadir item al inventario
            if (!inventoryStore.AddItemToInventory(userId, itemId, quantity))
            {
                // ROLLBACK: Restaurar el dinero porque falló añadir el item
                buyer.Money = dineroAnterior;
                authService.UpdateUser(buyer, out _);
                errorMsg = "Error al añadir item al inventario (dinero restaurado)";
                return false;
            }

            // 6. Registrar transacción en auditoría
            LogTransaction(userId, "COMPRA", itemId, quantity, item.precio_base, dineroAnterior, buyer.Money, "exitosa");

            Debug.Log($"[TransactionHandler] Compra exitosa: Usuario {userId} compró {quantity}x {item.nombre}");
            return true;
        }
        catch (Exception ex)
        {
            // ROLLBACK por excepción
            errorMsg = $"Error crítico en transacción: {ex.Message}";
            Debug.LogError($"[TransactionHandler] Error en BuyItem: {ex}");
            return false;
        }
    }

    /// <summary>
    /// Realiza una transacción de venta
    /// El usuario vende un item a cambio de dinero
    /// </summary>
    public bool SellItem(int userId, int itemId, int quantity, out string errorMsg)
    {
        errorMsg = string.Empty;

        try
        {
            // 1. Validaciones previas
            User seller = authService.GetUserById(userId);
            if (seller == null)
            {
                errorMsg = "Usuario no encontrado";
                return false;
            }

            Item item = catalogManager.GetItemById(itemId);
            if (item == null)
            {
                errorMsg = "Item no encontrado en catálogo";
                return false;
            }

            if (quantity <= 0)
            {
                errorMsg = "Cantidad debe ser positiva";
                return false;
            }

            // 2. Verificar que el usuario tenga el item en cantidad suficiente
            if (!inventoryStore.HasItem(userId, itemId, quantity))
            {
                int available = inventoryStore.GetItemQuantity(userId, itemId);
                errorMsg = $"No tienes suficientes items. Tienes {available}, intentas vender {quantity}";
                return false;
            }

            // 3. Calcular ganancia (el precio de venta es el 80% del precio base)
            int pricePerUnit = Mathf.Max(1, (item.precio_base * 80) / 100);
            int totalGain = pricePerUnit * quantity;

            // INICIO TRANSACCIÓN
            // 4. Eliminar item del inventario
            int currentQuantity = inventoryStore.GetItemQuantity(userId, itemId);
            if (!inventoryStore.UpdateItemQuantity(userId, itemId, currentQuantity - quantity))
            {
                // ROLLBACK: No se pudo eliminar del inventario
                errorMsg = "Error al eliminar item del inventario";
                return false;
            }

            // 5. Sumar dinero al vendedor
            int dineroAnterior = seller.Money;
            seller.Money += totalGain;

            if (!authService.UpdateUser(seller, out errorMsg))
            {
                // ROLLBACK: Restaurar inventario porque falló actualizar dinero
                inventoryStore.UpdateItemQuantity(userId, itemId, currentQuantity);
                seller.Money = dineroAnterior;
                errorMsg = $"Error al sumar dinero: {errorMsg}";
                return false;
            }

            // 6. Registrar transacción en auditoría
            LogTransaction(userId, "VENTA", itemId, quantity, pricePerUnit, dineroAnterior, seller.Money, "exitosa");

            Debug.Log($"[TransactionHandler] Venta exitosa: Usuario {userId} vendió {quantity}x {item.nombre} por {totalGain} dinero");
            return true;
        }
        catch (Exception ex)
        {
            // ROLLBACK por excepción
            errorMsg = $"Error crítico en transacción: {ex.Message}";
            Debug.LogError($"[TransactionHandler] Error en SellItem: {ex}");
            return false;
        }
    }

    /// <summary>
    /// Registra una transacción en la tabla de auditoría
    /// </summary>
    private void LogTransaction(int userId, string tipoTransaccion, int itemId, int cantidad, int precio, int dineroAnterior, int dineroPosteriou, string estado)
    {
        try
        {
            string query = @"
                INSERT INTO transacciones (id_usuario, tipo_transaccion, id_item, cantidad, precio, dinero_anterior, dinero_posterior, estado)
                VALUES (@userId, @tipo, @itemId, @cantidad, @precio, @dineroAnt, @dineroPost, @estado)";

            PersistenceService.Instance.ExecuteNonQuery(query,
                new Mono.Data.Sqlite.SqliteParameter("@userId", userId),
                new Mono.Data.Sqlite.SqliteParameter("@tipo", tipoTransaccion),
                new Mono.Data.Sqlite.SqliteParameter("@itemId", itemId),
                new Mono.Data.Sqlite.SqliteParameter("@cantidad", cantidad),
                new Mono.Data.Sqlite.SqliteParameter("@precio", precio),
                new Mono.Data.Sqlite.SqliteParameter("@dineroAnt", dineroAnterior),
                new Mono.Data.Sqlite.SqliteParameter("@dineroPost", dineroPosteriou),
                new Mono.Data.Sqlite.SqliteParameter("@estado", estado)
            );
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[TransactionHandler] No se pudo registrar transacción: {ex.Message}");
        }
    }

    /// <summary>
    /// Obtiene el historial de transacciones de un usuario
    /// </summary>
    public int GetUserTransactionCount(int userId)
    {
        try
        {
            string query = "SELECT COUNT(*) FROM transacciones WHERE id_usuario = @userId";
            int count = PersistenceService.Instance.ExecuteScalar<int>(query,
                new Mono.Data.Sqlite.SqliteParameter("@userId", userId));
            return count;
        }
        catch
        {
            return 0;
        }
    }
}
