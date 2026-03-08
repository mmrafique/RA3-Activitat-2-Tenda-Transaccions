using SQLite4Unity3d;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Repositorio para gestionar operaciones CRUD de usuarios usando ORM SQLite4Unity3d
/// </summary>
public class UserRepository
{
    private SQLiteConnection _connection;

    public UserRepository(string dbPath)
    {
        // Abrir conexión con SQLite usando ORM
        _connection = new SQLiteConnection(dbPath);

        // Crear tabla automáticamente si no existe (usando atributos del modelo)
        _connection.CreateTable<User>();

        Debug.Log($"[UserRepository] Tabla 'Users' inicializada en: {dbPath}");
    }

    /// <summary>
    /// Registrar un nuevo usuario
    /// </summary>
    public bool RegisterUser(string username, string password, out string errorMsg)
    {
        errorMsg = string.Empty;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            errorMsg = "Username and password cannot be empty";
            return false;
        }

        if (password.Length < 8)
        {
            errorMsg = "Password must be at least 8 characters";
            return false;
        }

        try
        {
            // Comprobar si ya existe
            var existingUser = _connection.Table<User>()
                .Where(u => u.Username == username)
                .FirstOrDefault();

            if (existingUser != null)
            {
                errorMsg = $"User '{username}' already exists";
                return false;
            }

            // Insertar nuevo usuario usando ORM
            var newUser = new User(username, password);
            int rows = _connection.Insert(newUser);

            if (rows > 0)
            {
                Debug.Log($"[UserRepository] User registered: {newUser}");
                return true;
            }
            else
            {
                errorMsg = "Failed to insert user into database";
                return false;
            }
        }
        catch (Exception ex)
        {
            errorMsg = $"Database error: {ex.Message}";
            Debug.LogError($"[UserRepository] Register error: {ex}");
            return false;
        }
    }

    /// <summary>
    /// Login: validar credenciales
    /// </summary>
    public bool LoginUser(string username, string password, out string errorMsg)
    {
        errorMsg = string.Empty;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            errorMsg = "Username and password cannot be empty";
            return false;
        }

        try
        {
            // Buscar usuario con ORM (LINQ)
            var user = _connection.Table<User>()
                .Where(u => u.Username == username && u.Password == password)
                .FirstOrDefault();

            if (user != null)
            {
                Debug.Log($"[UserRepository] Login successful: {user}");
                return true;
            }
            else
            {
                errorMsg = "Invalid username or password";
                return false;
            }
        }
        catch (Exception ex)
        {
            errorMsg = $"Database error: {ex.Message}";
            Debug.LogError($"[UserRepository] Login error: {ex}");
            return false;
        }
    }

    /// <summary>
    /// Obtener todos los usuarios registrados
    /// </summary>
    public List<User> GetAllUsers()
    {
        try
        {
            // Query automático con ORM
            return _connection.Table<User>().OrderBy(u => u.UserId).ToList();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserRepository] GetAllUsers error: {ex}");
            return new List<User>();
        }
    }

    /// <summary>
    /// Obtener usuario por ID
    /// </summary>
    public User GetUserById(int userId)
    {
        try
        {
            return _connection.Get<User>(userId);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserRepository] GetUserById error: {ex}");
            return null;
        }
    }

    /// <summary>
    /// Obtener usuario por nombre
    /// </summary>
    public User GetUserByUsername(string username)
    {
        try
        {
            return _connection.Table<User>()
                .Where(u => u.Username == username)
                .FirstOrDefault();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserRepository] GetUserByUsername error: {ex}");
            return null;
        }
    }

    /// <summary>
    /// Eliminar usuario por ID (persiste en BD)
    /// </summary>
    public bool DeleteUser(int userId, out string errorMsg)
    {
        errorMsg = string.Empty;

        try
        {
            var user = GetUserById(userId);
            if (user == null)
            {
                errorMsg = $"User with ID {userId} not found";
                return false;
            }

            int rows = _connection.Delete<User>(userId);

            if (rows > 0)
            {
                Debug.Log($"[UserRepository] User deleted: ID={userId}, Username={user.Username}");
                return true;
            }
            else
            {
                errorMsg = "Failed to delete user from database";
                return false;
            }
        }
        catch (Exception ex)
        {
            errorMsg = $"Database error: {ex.Message}";
            Debug.LogError($"[UserRepository] DeleteUser error: {ex}");
            return false;
        }
    }

    /// <summary>
    /// Eliminar TODOS los usuarios (¡cuidado!)
    /// </summary>
    public bool DeleteAllUsers(out string errorMsg)
    {
        errorMsg = string.Empty;

        try
        {
            int rows = _connection.DeleteAll<User>();
            Debug.Log($"[UserRepository] {rows} users deleted from database");
            return true;
        }
        catch (Exception ex)
        {
            errorMsg = $"Database error: {ex.Message}";
            Debug.LogError($"[UserRepository] DeleteAllUsers error: {ex}");
            return false;
        }
    }

    /// <summary>
    /// Contar usuarios registrados
    /// </summary>
    public int CountUsers()
    {
        try
        {
            return _connection.Table<User>().Count();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[UserRepository] CountUsers error: {ex}");
            return 0;
        }
    }

    /// <summary>
    /// Cerrar conexión (llamar al salir de la app)
    /// </summary>
    public void CloseConnection()
    {
        _connection?.Close();
        Debug.Log("[UserRepository] Connection closed");
    }
}
