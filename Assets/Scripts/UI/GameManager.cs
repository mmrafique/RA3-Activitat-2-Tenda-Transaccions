/// <summary>
/// Gestor global del juego - almacena estado del jugador actual
/// </summary>
public class GameManager
{
    private static GameManager instance;

    public static int CurrentUserID { get; set; } = -1;
    public static string CurrentUsername { get; set; } = "";

    private static GameManager Instance
    {
        get
        {
            if (instance == null)
                instance = new GameManager();
            return instance;
        }
    }

    public static void SetCurrentUser(int userId, string username)
    {
        CurrentUserID = userId;
        CurrentUsername = username;
    }

    public static void ClearCurrentUser()
    {
        CurrentUserID = -1;
        CurrentUsername = "";
    }

    public static bool IsUserLoggedIn()
    {
        return CurrentUserID > 0 && !string.IsNullOrEmpty(CurrentUsername);
    }
}
