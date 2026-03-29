using SQLite4Unity3d;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Servicio de autenticación para gestionar operaciones CRUD de usuarios usando ORM
/// </summary>
public class AuthService
{
    private SQLiteConnection _connection;

    public AuthService(string dbPath)
    {
        // Abrir conexión con SQLite usando ORM
        _connection = new SQLiteConnection(dbPath);

        // Crear tabla automáticamente si no existe (usando atributos del modelo)
        _connection.CreateTable<User>();

        Debug.Log($"[AuthService] Tabla 'Users' inicializada en: {dbPath}");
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
                Debug.Log($"[AuthService] User registered: {newUser}");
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
            Debug.LogError($"[AuthService] Register error: {ex}");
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
                Debug.Log($"[AuthService] Login successful: {user}");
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
            Debug.LogError($"[AuthService] Login error: {ex}");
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
            Debug.LogError($"[AuthService] GetAllUsers error: {ex}");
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
            Debug.LogError($"[AuthService] GetUserById error: {ex}");
            return null;
        }
    }

    /// <summary>
    /// Obtener usuario por nombre de usuario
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
            Debug.LogError($"[AuthService] GetUserByUsername error: {ex}");
            return null;
        }
    }

    /// <summary>
    /// Actualizar información del usuario
    /// </summary>
    public bool UpdateUser(User user, out string errorMsg)
    {
        errorMsg = string.Empty;
        try
        {
            int rows = _connection.Update(user);
            if (rows > 0)
            {
                Debug.Log($"[AuthService] User updated: {user}");
                return true;
            }
            else
            {
                errorMsg = "No rows updated";
                return false;
            }
        }
        catch (Exception ex)
        {
            errorMsg = $"Database error: {ex.Message}";
            Debug.LogError($"[AuthService] UpdateUser error: {ex}");
            return false;
        }
    }

    /// <summary>
    /// Obtener dinero actual del usuario
    /// </summary>
    public int GetUserMoney(int userId)
    {
        try
        {
            var user = GetUserById(userId);
            return user?.Money ?? 0;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AuthService] GetUserMoney error: {ex}");
            return 0;
        }
    }

    /// <summary>
    /// Actualizar dinero del usuario
    /// </summary>
    public bool UpdateUserMoney(int userId, int newMoney, out string errorMsg)
    {
        errorMsg = string.Empty;
        try
        {
            var user = GetUserById(userId);
            if (user == null)
            {
                errorMsg = "User not found";
                return false;
            }

            user.Money = newMoney;
            return UpdateUser(user, out errorMsg);
        }
        catch (Exception ex)
        {
            errorMsg = $"Database error: {ex.Message}";
            Debug.LogError($"[AuthService] UpdateUserMoney error: {ex}");
            return false;
        }
    }

    /// <summary>
    /// Sumar dinero al usuario
    /// </summary>
    public bool AddMoney(int userId, int amount, out string errorMsg)
    {
        errorMsg = string.Empty;
        try
        {
            var user = GetUserById(userId);
            if (user == null)
            {
                errorMsg = "User not found";
                return false;
            }

            user.Money += amount;
            if (user.Money < 0)
                user.Money = 0;

            return UpdateUser(user, out errorMsg);
        }
        catch (Exception ex)
        {
            errorMsg = $"Database error: {ex.Message}";
            return false;
        }
    }

    /// <summary>
    /// Restar dinero del usuario
    /// </summary>
    public bool SubtractMoney(int userId, int amount, out string errorMsg)
    {
        errorMsg = string.Empty;
        try
        {
            var user = GetUserById(userId);
            if (user == null)
            {
                errorMsg = "User not found";
                return false;
            }

            if (user.Money < amount)
            {
                errorMsg = "Insufficient funds";
                return false;
            }

            user.Money -= amount;
            return UpdateUser(user, out errorMsg);
        }
        catch (Exception ex)
        {
            errorMsg = $"Database error: {ex.Message}";
            return false;
        }
    }
}
