using System;
using UnityEngine;

public class PokemonIDHandler : MonoBehaviour
{
    private bool _initialized;
    public static int NextPokemonID { get; private set; }
    public static event Action OnNextIDRequested;

    //--Replace with initialization process on game mode load
    //--Campaign mode and stadium mode should both have their own "single entry point"
    //--initializations. So the bootstrap has its own global "single entry" initializationp
    //--and then each game mode can handle initializing its own nonsense from a single location to
    //--ensure everything works and there are no major dependencies and awkward timings on things like the player object
    private void OnEnable()
    {
        if( _initialized )
            return;

        NextPokemonID = 0;
        _initialized = true;
    }

    public static int RequestNextID()
    {
        NextPokemonID++;
        OnNextIDRequested?.Invoke();
        return NextPokemonID;
    }

    public static void SyncSaveData( StadiumDataManagerSaveData saveData )
    {
        NextPokemonID = saveData.NextPokemonID;
    }
}

public readonly struct PokemonID
{
    public readonly int Value;

    public PokemonID( int value )
    {
        Value = value;
    }
}
