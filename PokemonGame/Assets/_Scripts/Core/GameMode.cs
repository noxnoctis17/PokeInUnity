using UnityEngine;

public enum CurrentGameMode { Campaign, Stadium }
public static class GameMode
{
    public static CurrentGameMode CurrentGameMode { get; private set; }

    public static void SetGameMode( CurrentGameMode mode )
    {
        CurrentGameMode = mode;
    }
}
