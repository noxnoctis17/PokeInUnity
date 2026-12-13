using UnityEngine;
using System;
using System.Collections.Generic;

[Serializable]
public class StorageSlot
{
    public const int NO_POKEMON = -1;
    public readonly StorageGameMode GameMode;
    [SerializeField] private int _currentPokemonID;
    public StorageBox ParentBox { get; private set; }
    public int SlotNumber { get; private set; }
    public int CurrentPokemonID => _currentPokemonID;
    public event Action<StorageSlot> OnSlotUpdated;

    public StorageSlot( StorageGameMode mode, StorageBox box, int slot )
    {
        GameMode = mode;
        ParentBox = box;
        SlotNumber = slot;
        _currentPokemonID = NO_POKEMON;

        LoadSlot();
    }

    public void UpdateSlot( int id )
    {
        _currentPokemonID = id;
        OnSlotUpdated?.Invoke( this );
    }

    public void ClearSlot()
    {
        _currentPokemonID = NO_POKEMON;
        OnSlotUpdated?.Invoke( this );
    }

    public void SaveSlot()
    {
        switch( GameMode )
        {
            case StorageGameMode.Campaign:
            break;

            case StorageGameMode.Stadium:
            break;
        }
    }

    public void LoadSlot()
    {
        switch( GameMode )
        {
            case StorageGameMode.Campaign:
                // UpdateSlot( loaded pokemon );
            break;

            case StorageGameMode.Stadium:
                // UpdateSlot( loaded pokemon );
            break;
        }
    }
}

[Serializable]
public class StorageSlotSaveData
{
    public int SlotIndex;
    public int CurrentPokemonID = StorageSlot.NO_POKEMON;
}
