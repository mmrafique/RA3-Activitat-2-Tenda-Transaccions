using System.Collections.Generic;
using System.Data;
using Mono.Data.Sqlite;
using UnityEngine;

/// <summary>
/// Gestor del catálogo de items disponibles en la tienda
/// </summary>
public class CatalogManager
{
    /// <summary>
    /// Obtiene todos los items disponibles en el catálogo
    /// </summary>
    public List<Item> GetAllItems()
    {
        List<Item> items = new List<Item>();
        string query = "SELECT * FROM items ORDER BY nombre";

        IDataReader reader = PersistenceService.Instance.ExecuteQuery(query);

        while (reader.Read())
        {
            Item item = new Item(
                reader.GetInt32(0), // id_item
                reader.GetString(1), // nombre
                reader.GetString(2), // descripcion
                reader.GetString(3), // tipo
                reader.GetString(4), // rareza
                reader.GetInt32(5), // precio_base
                reader.GetInt32(6) == 1, // es_acumulable
                reader.GetString(7), // icono
                (float)reader.GetDouble(8) // peso
            );
            items.Add(item);
        }

        reader.Close();
        return items;
    }

    /// <summary>
    /// Obtiene un item específico por su ID
    /// </summary>
    public Item GetItemById(int itemId)
    {
        string query = "SELECT * FROM items WHERE id_item = @id";
        IDataReader reader = PersistenceService.Instance.ExecuteQuery(query,
            new SqliteParameter("@id", itemId));

        Item item = null;
        if (reader.Read())
        {
            item = new Item(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetInt32(5),
                reader.GetInt32(6) == 1,
                reader.GetString(7),
                (float)reader.GetDouble(8)
            );
        }

        reader.Close();
        return item;
    }

    /// <summary>
    /// Obtiene un item por su nombre
    /// </summary>
    public Item GetItemByName(string nombre)
    {
        string query = "SELECT * FROM items WHERE nombre = @nombre";
        IDataReader reader = PersistenceService.Instance.ExecuteQuery(query,
            new SqliteParameter("@nombre", nombre));

        Item item = null;
        if (reader.Read())
        {
            item = new Item(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetInt32(5),
                reader.GetInt32(6) == 1,
                reader.GetString(7),
                (float)reader.GetDouble(8)
            );
        }

        reader.Close();
        return item;
    }

    /// <summary>
    /// Obtiene items por tipo
    /// </summary>
    public List<Item> GetItemsByType(string tipo)
    {
        List<Item> items = new List<Item>();
        string query = "SELECT * FROM items WHERE tipo = @tipo ORDER BY nombre";

        IDataReader reader = PersistenceService.Instance.ExecuteQuery(query,
            new SqliteParameter("@tipo", tipo));

        while (reader.Read())
        {
            Item item = new Item(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetInt32(5),
                reader.GetInt32(6) == 1,
                reader.GetString(7),
                (float)reader.GetDouble(8)
            );
            items.Add(item);
        }

        reader.Close();
        return items;
    }

    /// <summary>
    /// Obtiene items por rareza
    /// </summary>
    public List<Item> GetItemsByRarity(string rareza)
    {
        List<Item> items = new List<Item>();
        string query = "SELECT * FROM items WHERE rareza = @rareza ORDER BY nombre";

        IDataReader reader = PersistenceService.Instance.ExecuteQuery(query,
            new SqliteParameter("@rareza", rareza));

        while (reader.Read())
        {
            Item item = new Item(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetInt32(5),
                reader.GetInt32(6) == 1,
                reader.GetString(7),
                (float)reader.GetDouble(8)
            );
            items.Add(item);
        }

        reader.Close();
        return items;
    }

    /// <summary>
    /// Obtiene el precio de un item
    /// </summary>
    public int GetItemPrice(int itemId)
    {
        Item item = GetItemById(itemId);
        return item?.precio_base ?? 0;
    }
}
