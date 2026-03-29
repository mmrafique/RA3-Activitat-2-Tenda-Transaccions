using UnityEngine;
using System.Data;
using Mono.Data.Sqlite;
using System.IO;
using System;

public class PersistenceService : MonoBehaviour
{
    private static PersistenceService instance;
    private string connectionString;
    private const string DATABASE_NAME = "users.db";

    // Repositorio ORM para usuarios
    public AuthService AuthService { get; private set; }

    public static PersistenceService Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject dbObject = new GameObject("PersistenceService");
                instance = dbObject.AddComponent<PersistenceService>();
                DontDestroyOnLoad(dbObject);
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

        InitializeDatabase();
    }

    public void InitializeDatabase()
    {
        string dbPath = Path.Combine(Application.persistentDataPath, DATABASE_NAME);
        connectionString = "URI=file:" + dbPath;

        using (var connection = new SqliteConnection(connectionString))
        {
            connection.Open();

            using (var command = connection.CreateCommand())
            {
                // Tabla de usuarios
                command.CommandText = @"
                    CREATE TABLE IF NOT EXISTS Users (
                        UserID INTEGER PRIMARY KEY AUTOINCREMENT,
                        Username TEXT UNIQUE NOT NULL,
                        Password TEXT NOT NULL,
                        CreatedAt TEXT DEFAULT CURRENT_TIMESTAMP,
                        diners INTEGER DEFAULT 100
                    )";
                command.ExecuteNonQuery();

                // Agregar columna diners si no existe (para BD existentes)
                try
                {
                    command.CommandText = @"SELECT diners FROM Users LIMIT 1";
                    command.ExecuteScalar();
                }
                catch
                {
                    command.CommandText = @"ALTER TABLE Users ADD COLUMN diners INTEGER DEFAULT 100";
                    try { command.ExecuteNonQuery(); } catch { }
                }

                // Tabla de categorías
                command.CommandText = @"
                    CREATE TABLE IF NOT EXISTS categorias (
                        id_categoria INTEGER PRIMARY KEY AUTOINCREMENT,
                        nombre_categoria TEXT NOT NULL UNIQUE,
                        descripcion_categoria TEXT,
                        bonus_categoria TEXT
                    )";
                command.ExecuteNonQuery();

                // Tabla de items (catálogo)
                command.CommandText = @"
                    CREATE TABLE IF NOT EXISTS items (
                        id_item INTEGER PRIMARY KEY AUTOINCREMENT,
                        nombre TEXT NOT NULL UNIQUE,
                        descripcion TEXT,
                        tipo TEXT NOT NULL,
                        rareza TEXT DEFAULT 'Común',
                        precio_base INTEGER DEFAULT 0,
                        es_acumulable INTEGER DEFAULT 1,
                        icono TEXT,
                        peso REAL DEFAULT 0.0
                    )";
                command.ExecuteNonQuery();

                // Tabla de inventarios (relación usuario-items)
                command.CommandText = @"
                    CREATE TABLE IF NOT EXISTS inventarios (
                        id_inventario INTEGER PRIMARY KEY AUTOINCREMENT,
                        id_usuario INTEGER NOT NULL,
                        id_item INTEGER NOT NULL,
                        cantidad INTEGER DEFAULT 1,
                        equipado INTEGER DEFAULT 0,
                        fecha_adquisicion TEXT DEFAULT CURRENT_TIMESTAMP,
                        FOREIGN KEY (id_usuario) REFERENCES Users(UserID) ON DELETE CASCADE,
                        FOREIGN KEY (id_item) REFERENCES items(id_item) ON DELETE CASCADE,
                        UNIQUE(id_usuario, id_item)
                    )";
                command.ExecuteNonQuery();

                // Tabla intermedia item-categorías (N:M)
                command.CommandText = @"
                    CREATE TABLE IF NOT EXISTS item_categorias (
                        id_item INTEGER NOT NULL,
                        id_categoria INTEGER NOT NULL,
                        PRIMARY KEY (id_item, id_categoria),
                        FOREIGN KEY (id_item) REFERENCES items(id_item) ON DELETE CASCADE,
                        FOREIGN KEY (id_categoria) REFERENCES categorias(id_categoria) ON DELETE CASCADE
                    )";
                command.ExecuteNonQuery();

                // Tabla de transacciones (para auditoría)
                command.CommandText = @"
                    CREATE TABLE IF NOT EXISTS transacciones (
                        id_transaccion INTEGER PRIMARY KEY AUTOINCREMENT,
                        id_usuario INTEGER NOT NULL,
                        tipo_transaccion TEXT NOT NULL,
                        id_item INTEGER,
                        cantidad INTEGER,
                        precio INTEGER,
                        dinero_anterior INTEGER,
                        dinero_posterior INTEGER,
                        fecha TEXT DEFAULT CURRENT_TIMESTAMP,
                        estado TEXT DEFAULT 'exitosa',
                        FOREIGN KEY (id_usuario) REFERENCES Users(UserID) ON DELETE CASCADE,
                        FOREIGN KEY (id_item) REFERENCES items(id_item)
                    )";
                command.ExecuteNonQuery();
            }

            // Insertar datos iniciales
            InsertInitialData(connection);

            connection.Close();
        }

        Debug.Log("PersistenceService initialized at: " + dbPath);

        // Inicializar servicio de autenticación
        AuthService = new AuthService(dbPath);
        Debug.Log("[PersistenceService] AuthService initialized");
    }

    private void InsertInitialData(SqliteConnection connection)
    {
        // Insertar categorías
        InsertCategoryIfNotExists(connection, "Consumibles", "Items que se consumen al usar", "+10% recuperación");
        InsertCategoryIfNotExists(connection, "Armas", "Equipamiento ofensivo", "+5% daño");
        InsertCategoryIfNotExists(connection, "Armaduras", "Equipamiento defensivo", "+5% defensa");
        InsertCategoryIfNotExists(connection, "Quest", "Items de misión", "No vendibles");
        InsertCategoryIfNotExists(connection, "Materiales", "Recursos para crafteo", "Apilables");

        // Insertar items de ejemplo
        InsertItemIfNotExists(connection, "Poción de Salud", "Restaura 50 HP", "Consumible", "Común", 10, 1, "potion_health", 0.1f);
        InsertItemIfNotExists(connection, "Poción de Maná", "Restaura 30 MP", "Consumible", "Común", 15, 1, "potion_mana", 0.1f);
        InsertItemIfNotExists(connection, "Espada de Hierro", "Espada básica de hierro", "Arma", "Común", 100, 0, "sword_iron", 2.5f);
        InsertItemIfNotExists(connection, "Escudo de Madera", "Escudo ligero de madera", "Armadura", "Común", 50, 0, "shield_wood", 1.5f);
        InsertItemIfNotExists(connection, "Llave Oxidada", "Llave antigua y oxidada", "Quest", "Rara", 0, 0, "key_rusty", 0.2f);
        InsertItemIfNotExists(connection, "Madera", "Madera común para construcción", "Material", "Común", 5, 1, "wood", 1.0f);
        InsertItemIfNotExists(connection, "Espada Legendaria", "Espada forjada por dioses", "Arma", "Legendaria", 5000, 0, "sword_legendary", 3.0f);
        InsertItemIfNotExists(connection, "Elixir Mágico", "Poción extremadamente rara", "Consumible", "Épica", 500, 1, "elixir_magic", 0.2f);
        InsertItemIfNotExists(connection, "Armadura de Dragón", "Armadura forjada con escamas de dragón", "Armadura", "Legendaria", 10000, 0, "armor_dragon", 15.0f);

        // Asignar categorías a items
        AssignItemToCategory(connection, "Poción de Salud", "Consumibles");
        AssignItemToCategory(connection, "Poción de Maná", "Consumibles");
        AssignItemToCategory(connection, "Elixir Mágico", "Consumibles");
        AssignItemToCategory(connection, "Espada de Hierro", "Armas");
        AssignItemToCategory(connection, "Espada Legendaria", "Armas");
        AssignItemToCategory(connection, "Escudo de Madera", "Armaduras");
        AssignItemToCategory(connection, "Armadura de Dragón", "Armaduras");
        AssignItemToCategory(connection, "Llave Oxidada", "Quest");
        AssignItemToCategory(connection, "Madera", "Materiales");
    }

    private void InsertCategoryIfNotExists(SqliteConnection connection, string nombre, string descripcion, string bonus)
    {
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT COUNT(*) FROM categorias WHERE nombre_categoria = @nombre";
            command.Parameters.AddWithValue("@nombre", nombre);
            int count = (int)(long)command.ExecuteScalar();

            if (count == 0)
            {
                command.CommandText = "INSERT INTO categorias (nombre_categoria, descripcion_categoria, bonus_categoria) VALUES (@nombre, @desc, @bonus)";
                command.Parameters.Clear();
                command.Parameters.AddWithValue("@nombre", nombre);
                command.Parameters.AddWithValue("@desc", descripcion);
                command.Parameters.AddWithValue("@bonus", bonus);
                command.ExecuteNonQuery();
            }
        }
    }

    private void InsertItemIfNotExists(SqliteConnection connection, string nombre, string desc, string tipo, string rareza, int precio, int acumulable, string icono, float peso)
    {
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT COUNT(*) FROM items WHERE nombre = @nombre";
            command.Parameters.AddWithValue("@nombre", nombre);
            int count = (int)(long)command.ExecuteScalar();

            if (count == 0)
            {
                command.CommandText = @"INSERT INTO items (nombre, descripcion, tipo, rareza, precio_base, es_acumulable, icono, peso)
                                       VALUES (@nombre, @desc, @tipo, @rareza, @precio, @acumulable, @icono, @peso)";
                command.Parameters.Clear();
                command.Parameters.AddWithValue("@nombre", nombre);
                command.Parameters.AddWithValue("@desc", desc);
                command.Parameters.AddWithValue("@tipo", tipo);
                command.Parameters.AddWithValue("@rareza", rareza);
                command.Parameters.AddWithValue("@precio", precio);
                command.Parameters.AddWithValue("@acumulable", acumulable);
                command.Parameters.AddWithValue("@icono", icono);
                command.Parameters.AddWithValue("@peso", peso);
                command.ExecuteNonQuery();
            }
        }
    }

    private void AssignItemToCategory(SqliteConnection connection, string itemNombre, string categoriaNombre)
    {
        using (var command = connection.CreateCommand())
        {
            command.CommandText = @"
                INSERT OR IGNORE INTO item_categorias (id_item, id_categoria)
                SELECT i.id_item, c.id_categoria
                FROM items i, categorias c
                WHERE i.nombre = @item AND c.nombre_categoria = @cat";
            command.Parameters.AddWithValue("@item", itemNombre);
            command.Parameters.AddWithValue("@cat", categoriaNombre);
            command.ExecuteNonQuery();
        }
    }

    // Métodos públicos para ejecutar queries personalizadas
    public IDbConnection GetConnection()
    {
        var conn = new SqliteConnection(connectionString);
        conn.Open();
        return conn;
    }

    public void ExecuteNonQuery(string query, params SqliteParameter[] parameters)
    {
        using (var connection = new SqliteConnection(connectionString))
        {
            connection.Open();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = query;
                foreach (var param in parameters)
                {
                    command.Parameters.Add(param);
                }
                command.ExecuteNonQuery();
            }
        }
    }

    public T ExecuteScalar<T>(string query, params SqliteParameter[] parameters)
    {
        using (var connection = new SqliteConnection(connectionString))
        {
            connection.Open();
            using (var command = connection.CreateCommand())
            {
                command.CommandText = query;
                foreach (var param in parameters)
                {
                    command.Parameters.Add(param);
                }
                object result = command.ExecuteScalar();
                return result != null ? (T)System.Convert.ChangeType(result, typeof(T)) : default(T);
            }
        }
    }

    public IDataReader ExecuteQuery(string query, params SqliteParameter[] parameters)
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        var command = connection.CreateCommand();
        command.CommandText = query;
        foreach (var param in parameters)
        {
            command.Parameters.Add(param);
        }
        return command.ExecuteReader();
    }

    public bool RegisterUser(string username, string password)
    {
        // Delegar al servicio de autenticación
        return AuthService.RegisterUser(username, password, out _);
    }

    public bool LoginUser(string username, string password)
    {
        return AuthService.LoginUser(username, password, out _);
    }

    public User GetUserByUsername(string username)
    {
        return AuthService.GetUserByUsername(username);
    }
}
