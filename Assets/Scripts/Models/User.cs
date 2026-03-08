using SQLite4Unity3d;
using System;

[Table("Users")]
public class User
{
    [PrimaryKey, AutoIncrement]
    [Column("UserID")]
    public int UserId { get; set; }

    [Unique, NotNull]
    [MaxLength(50)]
    public string Username { get; set; }

    [NotNull]
    public string Password { get; set; }

    [Column("CreatedAt")]
    public DateTime CreatedAt { get; set; }

    // Constructor vacío requerido por ORM
    public User()
    {
        CreatedAt = DateTime.Now;
    }

    // Constructor con parámetros para facilitar creación
    public User(string username, string password)
    {
        Username = username;
        Password = password;
        CreatedAt = DateTime.Now;
    }

    public override string ToString()
    {
        return $"User(ID={UserId}, Username={Username}, Created={CreatedAt:yyyy-MM-dd HH:mm})";
    }
}
