using System.Collections.Generic;
using System.Data;
using Mono.Data.Sqlite;
using UnityEngine;

/// <summary>
/// Gestor de inventario del jugador en la base de datos
/// </summary>
public class InventoryStore
{
    private CatalogManager catalogManager = new CatalogManager();

    /// <summary>
    /// Carga el inventario completo de un usuario
    /// </summary>
    public List<InventoryItem> GetUserInventory(int userId)
    {
        List<InventoryItem> inventory = new List<InventoryItem>();

        string query = @"
            SELECT inv.id_inventario, inv.id_usuario, inv.id_item, inv.cantidad,
                   inv.equipado, inv.fecha_adquisicion
            FROM inventarios inv
            WHERE inv.id_usuario = @userId
            ORDER BY inv.fecha_adquisicion DESC";

        IDataReader reader = PersistenceService.Instance.ExecuteQuery(query,
            new SqliteParameter("@userId", userId));

        while (reader.Read())
        {
            int idItem = reader.GetInt32(2);
            Item item = catalogManager.GetItemById(idItem);

            InventoryItem invItem = new InventoryItem(
                reader.GetInt32(0), // id_inventario
                reader.GetInt32(1), // id_usuario
                item,
                reader.GetInt32(3), // cantidad
                reader.GetInt32(4) == 1, // equipado
                reader.GetString(5) // fecha_adquisicion
            );

            inventory.Add(invItem);
        }

        reader.Close();
        return inventory;
    }

    /// <summary>
    /// Añade un item al inventario del usuario
    /// Si el item ya existe y es acumulable, suma la cantidad
    /// </summary>
    public bool AddItemToInventory(int userId, int itemId, int cantidad = 1)
    {
        try
        {
            // Verificar si el item existe
            Item item = catalogManager.GetItemById(itemId);
            if (item == null)
            {
                Debug.LogError("Item no existe!");
                return false;
            }

            // Verificar si ya existe en el inventario
            string checkQuery = @"
                SELECT id_inventario, cantidad
                FROM inventarios
                WHERE id_usuario = @userId AND id_item = @itemId";

            IDataReader reader = PersistenceService.Instance.ExecuteQuery(checkQuery,
                new SqliteParameter("@userId", userId),
                new SqliteParameter("@itemId", itemId));

            if (reader.Read())
            {
                // Ya existe, actualizar cantidad si es acumulable
                if (item.es_acumulable)
                {
                    int currentCantidad = reader.GetInt32(1);
                    int newCantidad = currentCantidad + cantidad;
                    reader.Close();

                    UpdateItemQuantity(userId, itemId, newCantidad);
                    Debug.Log($"Item {item.nombre} cantidad actualizada a {newCantidad}");
                    return true;
                }
                else
                {
                    reader.Close();
                    Debug.LogWarning("Item no acumulable ya existe en inventario");
                    return false;
                }
            }
            else
            {
                reader.Close();

                // No existe, insertar nuevo
                string insertQuery = @"
                    INSERT INTO inventarios (id_usuario, id_item, cantidad, equipado)
                    VALUES (@userId, @itemId, @cantidad, 0)";

                PersistenceService.Instance.ExecuteNonQuery(insertQuery,
                    new SqliteParameter("@userId", userId),
                    new SqliteParameter("@itemId", itemId),
                    new SqliteParameter("@cantidad", cantidad));

                Debug.Log($"Item {item.nombre} x{cantidad} añadido al inventario");
                return true;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error al añadir item al inventario: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// Actualiza la cantidad de un item en el inventario
    /// </summary>
    public bool UpdateItemQuantity(int userId, int itemId, int newQuantity)
    {
        if (newQuantity <= 0)
        {
            return RemoveItemFromInventory(userId, itemId);
        }

        try
        {
            string query = @"
                UPDATE inventarios
                SET cantidad = @cantidad
                WHERE id_usuario = @userId AND id_item = @itemId";

            PersistenceService.Instance.ExecuteNonQuery(query,
                new SqliteParameter("@cantidad", newQuantity),
                new SqliteParameter("@userId", userId),
                new SqliteParameter("@itemId", itemId));

            Debug.Log($"Cantidad de item {itemId} actualizada a {newQuantity}");
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error al actualizar cantidad: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// Obtiene la cantidad de un item específico en el inventario del usuario
    /// </summary>
    public int GetItemQuantity(int userId, int itemId)
    {
        string query = @"
            SELECT cantidad FROM inventarios
            WHERE id_usuario = @userId AND id_item = @itemId";

        try
        {
            int quantity = PersistenceService.Instance.ExecuteScalar<int>(query,
                new SqliteParameter("@userId", userId),
                new SqliteParameter("@itemId", itemId));

            return quantity;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>
    /// Elimina un item del inventario
    /// </summary>
    public bool RemoveItemFromInventory(int userId, int itemId)
    {
        try
        {
            string query = @"
                DELETE FROM inventarios
                WHERE id_usuario = @userId AND id_item = @itemId";

            PersistenceService.Instance.ExecuteNonQuery(query,
                new SqliteParameter("@userId", userId),
                new SqliteParameter("@itemId", itemId));

            Debug.Log($"Item {itemId} eliminado del inventario");
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error al eliminar item: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// Verifica si el usuario tiene un item específico
    /// </summary>
    public bool HasItem(int userId, int itemId, int quantity = 1)
    {
        return GetItemQuantity(userId, itemId) >= quantity;
    }

    /// <summary>
    /// Vacía completamente el inventario del usuario
    /// </summary>
    public bool ClearInventory(int userId)
    {
        try
        {
            string query = "DELETE FROM inventarios WHERE id_usuario = @userId";
            PersistenceService.Instance.ExecuteNonQuery(query,
                new SqliteParameter("@userId", userId));

            Debug.Log($"Inventario del usuario {userId} vaciado");
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Error al vaciar inventario: {e.Message}");
            return false;
        }
    }
}
