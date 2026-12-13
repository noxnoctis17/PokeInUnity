using UnityEngine;
using System;
using System.Collections.Generic;

public static class GameEvents
{
    public static event Action OnGlobalReferenceServicesRegistered;

    //--Party/Player Events
    public static event Action<List<Pokemon>> OnPartyUpdated;
    public static event Action<Pokemon, Pokemon> OnPokemonSwitched;
    public static event Action<bool> OnCharacterControlsChanged;
    
    //--Free Roam State/Pause State Events
    public static event Action OnGamePaused;
    public static event Action OnGameResumed;
    
    //--Dialogue State Events
    public static event Action OnDialogueStateEntered;
    public static event Action OnDialogueStateExited;

    //--Battle State Events
    public static event Action OnBattleStarted;
    public static event Action OnBattleEnded;

    public static void RaiseGlobalReferenceServicesRegistered()
    {
        OnGlobalReferenceServicesRegistered?.Invoke();
    }

    public static void RaisePartyUpdated( List<Pokemon> party )
    {
        OnPartyUpdated?.Invoke( party );
    }

    public static void RaiseSwitchPokemonPosition( Pokemon a, Pokemon b )
    {
        OnPokemonSwitched?.Invoke( a, b );
    }

    public static void RaiseCharacterControlsChanged( bool allowMovement )
    {
        OnCharacterControlsChanged?.Invoke( allowMovement );
    }

    public static void RaiseGamePaused()
    {
        OnGamePaused?.Invoke();
    }

    public static void RaiseGameResumed()
    {
        OnGameResumed?.Invoke();
    }

    public static void RaiseDialogueStateEntered()
    {
        OnDialogueStateEntered?.Invoke();
    }

    public static void RaiseDialogueStateExited()
    {
        OnDialogueStateExited?.Invoke();
    }

    public static void RaiseBattleStarted()
    {
        OnBattleStarted?.Invoke();
    }

    public static void RaiseBattleEnded()
    {
        OnBattleEnded?.Invoke();
    }
}
