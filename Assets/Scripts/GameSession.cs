// Escolhas feitas no menu inicial que precisam sobreviver à troca de cena.
public static class GameSession
{
    public const int MaxPlayers = 2;
    static int playerCount = 1;
    // 1 = jogo solo (WASD e setas no mesmo carro). 2 = tela dividida no mesmo PC.
    public static int PlayerCount
    {
        get => playerCount;
        set => playerCount = value < 1 ? 1 : value > MaxPlayers ? MaxPlayers : value;
    }
    // Falso quando a pista é aberta direto no editor, sem passar pelo menu inicial.
    public static bool ChosenInMenu { get; private set; }
    public static bool IsMultiplayer => playerCount > 1;
    public static void Choose(int players) { PlayerCount = players; ChosenInMenu = true; }
}
