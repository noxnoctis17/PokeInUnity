using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class StadiumStorage : MonoBehaviour
{
    private const int BOX_COUNT = 5;
    private const StorageGameMode STADIUM_MODE = StorageGameMode.Stadium;
    [SerializeField] private StadiumDataManager _dataManager;
    [SerializeField] private List<StorageBox> _boxes;
    public List<StorageBox> Boxes => _boxes;
    public List<TrainerPokemon> PokemonList { get; private set; }
    public bool PokemonLoaded { get; private set; }
    public bool BoxesInitialized { get; private set; }

    public TrainerPokemon GetPokemonByID( int id )
    {
        return PokemonList.First( p => p.StadiumID == id );
    }

    public List<TrainerPokemon> GetStorageInSlotOrder()
    {
        List<TrainerPokemon> slotOrder = new();

        for( int b = 0; b < _boxes.Count; b++ )
        {
            for( int s = 0; s < _boxes[b].Slots.Length; s++ )
            {
                var slot = _boxes[b].Slots[s];

                if( slot.CurrentPokemonID != StorageSlot.NO_POKEMON )
                    slotOrder.Add( GetPokemonByID( slot.CurrentPokemonID ) );
                else
                    continue;
            }
        }

        return slotOrder;
    }

    public void RequestLoadStorage()
    {
        if( PokemonLoaded )
            return;

        PokemonList = new();
        var saveData = _dataManager.RequestPokemonStorage();

        if( saveData != null )
        {
            PopulatePokemonList( saveData.PokemonList );
            RestoreBoxAndSlotData( saveData.Boxes );
        }

        PokemonLoaded = true;
    }

    public void RequestSaveStorage()
    {
        _dataManager.SavePokemonStorage( this );
    }

    private void PopulatePokemonList( List<TrainerPokemonSaveData> saveData )
    {
        PokemonList ??= new();

        for( int i = 0; i < saveData.Count; i++ )
        {
            TrainerPokemon pokemon = new( saveData[i] );
            PokemonList.Add( pokemon );
        }
    }

    private void RestoreBoxAndSlotData( List<StorageBoxSaveData> boxData )
    {
        InitializeBoxes();

        for( int i = 0; i < _boxes.Count; i++ )
        {
            var box = _boxes[i];
            var data = boxData[i];

            for( int s = 0; s < box.Slots.Length; s++ )
            {
                var slot = box.Slots[s];
                slot.UpdateSlot( data.Slots[s].CurrentPokemonID );
            }
        }
    }

    public void RequestUnloadStorage()
    {
        if( !PokemonLoaded )
            return;

        _dataManager.SavePokemonStorage( this );
        PokemonList.Clear();
        PokemonLoaded = false;
    }

    public void InitializeBoxes()
    {
        if( !BoxesInitialized )
        {
            for( int i = 0; i < BOX_COUNT; i++ )
            {
                int boxNumber = i;
                StorageBox box = new( STADIUM_MODE, boxNumber );
                _boxes.Add( box );
            }

            BoxesInitialized = true;
        }

        HandleUnassignedPokemon();
    }
    
    public void AddPokemon( TrainerPokemon pokemon )
    {
        int id = PokemonIDHandler.RequestNextID();
        pokemon.SetStadiumID( id );

        PokemonList.Add( pokemon );
        AddToFirstAvailableSlot( pokemon );

        _dataManager.SavePokemonStorage( this );
    }

    public void UpdatePokemon( TrainerPokemon pokemon )
    {
        int id = pokemon.StadiumID;
        int indexToUpdate = 0;
        
        for( int i = 0; i < PokemonList.Count; i++ )
        {
            if( PokemonList[i].StadiumID == id )
            {
                indexToUpdate = i;
                break;
            }
        }

        if( indexToUpdate > 0 )
            PokemonList[indexToUpdate] = pokemon;

        _dataManager.SavePokemonStorage( this );
    }

    public void RemovePokemon( TrainerPokemon pokemon )
    {
        PokemonList.Remove( pokemon );

        for( int b = 0; b < _boxes.Count; b++ )
        {
            var box = _boxes[b];
            bool removed = false;

            for( int s = 0; s < box.Slots.Length; s++ )
            {
                var slot = box.Slots[s];

                if( slot.CurrentPokemonID == pokemon.StadiumID )
                {
                    slot.ClearSlot();
                    removed = true;
                    break;
                }
            }

            if( removed )
                break;
        }

        _dataManager.SavePokemonStorage( this );
    }

    private void AddToFirstAvailableSlot( TrainerPokemon pokemon )
    {
        for( int b = 0; b < _boxes.Count; b++ )
        {
            var box = _boxes[b];
            bool added = false;
            
            for( int s = 0; s < box.Slots.Length; s++ )
            {
                var slot = box.Slots[s];

                if( slot.CurrentPokemonID == StorageSlot.NO_POKEMON )
                {
                    slot.UpdateSlot( pokemon.StadiumID );
                    added = true;
                    break;
                }
                else
                    continue;
            }

            if( added )
                break;
        }
    }

    private void HandleUnassignedPokemon()
    {
        HashSet<int> assignedIDs = new();

        for( int b = 0; b < _boxes.Count; b++ )
        {
            var box = _boxes[b];

            for( int s = 0; s < box.Slots.Length; s ++ )
            {
                assignedIDs.Add( box.Slots[s].CurrentPokemonID );
            }
        }

        for( int i = 0; i < PokemonList.Count; i++ )
        {
            var pokemon = PokemonList[i];

            if( assignedIDs.Contains( pokemon.StadiumID ) )
                continue;
            else
                AddToFirstAvailableSlot( pokemon );
        }
    }
}

[Serializable]
public class StadiumStorageSaveData
{
    public List<TrainerPokemonSaveData> PokemonList;
    public List<StorageBoxSaveData> Boxes;
}
