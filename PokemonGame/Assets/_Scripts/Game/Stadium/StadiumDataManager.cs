using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using System.IO;
using Newtonsoft.Json;

public class StadiumDataManager : MonoBehaviour
{
    private const string STADIUM_STORAGE = "STADIUM_STORAGE"; //--when we call SaveSystem.Instance.Save (which will not be using directly) it takes in the save file name. this will be our const save file
    private const string STADIUM_TRAINER_CARDS = "STADIUM_TRAINER_CARDS";
    private const string STADIUM_DATA_MANAGER = "STADIUM_DATA_MANAGER";
    [SerializeField] private StadiumStorage _pokemonStorage;
    [SerializeField] private StadiumTrainerCardDB _trainerCardDB;
    private bool _dataManagerSaveDataLoaded;
    private int _nextTrainerCardID;
    public bool DefaultTrainerCardsLoaded { get; private set; } //--this is save data that needs to be saved!

    //======================================================================================================================================
    //==[DATA MANAGER]======================================================================================================================
    //======================================================================================================================================

    public void Initialize()
    {
        //--we will use this to load the data manager save data, which will be used to keep track of things like
        //--pokemon and trainer card ID generation, as well as whether default trainer cards have been loaded
        PokemonIDHandler.OnNextIDRequested += SaveStadiumDataManager;

        if( !_dataManagerSaveDataLoaded )
            LoadDataManagerSaveData();

        _pokemonStorage.gameObject.SetActive( true );
        _trainerCardDB.gameObject.SetActive( true );
    }

    private void OnDisable()
    {
        PokemonIDHandler.OnNextIDRequested -= SaveStadiumDataManager;
        SaveStadiumDataManager();
    }

    private string GetPath( string saveFile )
    {
        return Path.Combine( Application.persistentDataPath, saveFile );
    }

    private void LoadDataManagerSaveData()
    {
        StadiumDataManagerSaveData saveData = LoadDataManagerFile( STADIUM_DATA_MANAGER );
        saveData ??= CaptureStadiumDataManagerState();

        PokemonIDHandler.SyncSaveData( saveData );
        _nextTrainerCardID = saveData.NextTrainerCardID;
        DefaultTrainerCardsLoaded = saveData.DefaultTrainerCardsLoaded;

        _dataManagerSaveDataLoaded = true;
    }

    private void SaveStadiumDataManager()
    {
        var state = CaptureStadiumDataManagerState();
        SaveStadiumDataManagerFile( STADIUM_DATA_MANAGER, state );
    }

    private StadiumDataManagerSaveData CaptureStadiumDataManagerState()
    {
        StadiumDataManagerSaveData saveData = new()
        {
            NextPokemonID = PokemonIDHandler.NextPokemonID,
            NextTrainerCardID = _nextTrainerCardID,
            DefaultTrainerCardsLoaded = DefaultTrainerCardsLoaded,
        };

        return saveData;
    }

    private void SaveStadiumDataManagerFile( string saveFile, StadiumDataManagerSaveData saveData )
    {
        string path = GetPath( saveFile );
        string json = JsonConvert.SerializeObject( saveData, SavingSystem.JsonSettings );

        File.WriteAllText( path, json );
    }

    private StadiumDataManagerSaveData LoadDataManagerFile( string saveFile )
    {
        string path = GetPath( saveFile );

        if( !File.Exists( path ) )
            return null;

        string json = File.ReadAllText( path );
        return JsonConvert.DeserializeObject<StadiumDataManagerSaveData>( json, SavingSystem.JsonSettings );
    }

    //======================================================================================================================================
    //==[POKEMON STORAGE]===================================================================================================================
    //======================================================================================================================================
    
    //------------------------
    //--Public Data Requests--
    //------------------------
    public StadiumStorageSaveData RequestPokemonStorage()
    {
        var saveData = LoadStorageFile( STADIUM_STORAGE );
        return saveData;
    }

    public void SavePokemonStorage( StadiumStorage storage )
    {
        var state = CaptureStorageState( storage );
        SaveStorageFile( STADIUM_STORAGE, state );
    }

    //----------------------------
    //--Internal Save Management--
    //----------------------------
    private StadiumStorageSaveData CaptureStorageState( StadiumStorage storage )
    {
        StadiumStorageSaveData saveData = new()
        {
            PokemonList = new(),
            Boxes = new(),
        };

        for( int i = 0; i < storage.PokemonList.Count; i++ )
        {
            var pokemon = storage.PokemonList[i];
            saveData.PokemonList.Add( pokemon.CreateSaveData() );
        }

        foreach( var box in storage.Boxes )
        {
            StorageBoxSaveData boxData = new()
            {
                BoxNumber = box.BoxNumber,
                Slots = new(),
            };

            foreach( var slot in box.Slots )
            {
                StorageSlotSaveData slotData = new()
                {
                    SlotIndex = slot.SlotNumber,
                    CurrentPokemonID = slot.CurrentPokemonID,
                };

                boxData.Slots.Add( slotData );
            }

            saveData.Boxes.Add( boxData );
        }

        return saveData;
    }

    private void SaveStorageFile( string saveFile, StadiumStorageSaveData saveData )
    {
        string path = GetPath( saveFile );
        string json = JsonConvert.SerializeObject( saveData, SavingSystem.JsonSettings );

        File.WriteAllText( path, json );
    }

    private StadiumStorageSaveData LoadStorageFile( string saveFile )
    {
        string path = GetPath( saveFile );

        if( !File.Exists( path ) )
            return null;

        string json = File.ReadAllText( path );
        return JsonConvert.DeserializeObject<StadiumStorageSaveData>( json, SavingSystem.JsonSettings );
    }

    //======================================================================================================================================
    //==[TRAINER CARD DB]===================================================================================================================
    //======================================================================================================================================

    //------------------------
    //--Public Data Requests--
    //------------------------
    public StadiumTrainerCardDBSaveData RequestTrainerCardDB()
    {
        return LoadTrainerCardDBFile( STADIUM_TRAINER_CARDS );
    }

    public void SaveTrainerCardDB( StadiumTrainerCardDB trainerCardDB )
    {
        var state = CaptureTrainerCardDBState( trainerCardDB );
        SaveTrainerCardDBFile( STADIUM_TRAINER_CARDS, state );
    }

    public int RequestNextTrainerCardID()
    {
        _nextTrainerCardID++;
        SaveStadiumDataManager();
        return _nextTrainerCardID;
    }

    //----------------------------
    //--Internal Save Management--
    //----------------------------
    private StadiumTrainerCardDBSaveData CaptureTrainerCardDBState( StadiumTrainerCardDB trainerCardDB )
    {
        StadiumTrainerCardDBSaveData saveData = new()
        {
            TrainerCards = new(),
            UnlockedCardIndices = new(),
        };

        foreach( var kvp in trainerCardDB.TrainerCards )
        {
            var trainerCard = kvp.Value;

            StadiumTrainerCardSaveData trainerCardSaveData = new()
            {
                TrainerName = trainerCard.TrainerName,
                TrainerClass = (int)trainerCard.TrainerClass,
                TrainerAppearance = trainerCard.TrainerAppearance.CharacterName,
                
                Team = new(),
                TeamName = trainerCard.TeamName,
                
                // DialogueColors = trainerCard.DialogueColors, //--TODO
                BattleTheme = (int)trainerCard.BattleTheme,

                StadiumID = trainerCard.StadiumID,

                CastleFloor = trainerCard.CastleFloor,
                TournamentWins = trainerCard.TournamentWins,
                FreeBattleWins = trainerCard.FreeBattleWins,
                FreeBattleLoses = trainerCard.FreeBattleLoses,
            };

            for( int m = 0; m < trainerCard.Team.Count; m++ )
            {
                var pokemon = trainerCard.Team[m];
                trainerCardSaveData.Team.Add( pokemon.CreateSaveData() );
            }

            saveData.TrainerCards.Add( trainerCardSaveData );
        }

        for( int i = 0; i < trainerCardDB.UnlockableTrainerCards.List.Count; i++ )
        {
            var unlockableCard = trainerCardDB.UnlockableTrainerCards.List[i];
            if( unlockableCard.Unlocked )
                saveData.UnlockedCardIndices.Add( i );
        }

        return saveData;
    }

    private void SaveTrainerCardDBFile( string saveFile, StadiumTrainerCardDBSaveData saveData )
    {
        string path = GetPath( saveFile );
        string json = JsonConvert.SerializeObject( saveData, SavingSystem.JsonSettings );

        File.WriteAllText( path, json );
    }

    private StadiumTrainerCardDBSaveData LoadTrainerCardDBFile( string saveFile )
    {
        string path = GetPath( saveFile );

        if( !File.Exists( path ) )
            return null;

        string json = File.ReadAllText( path );
        return JsonConvert.DeserializeObject<StadiumTrainerCardDBSaveData>( json, SavingSystem.JsonSettings );
    }

    public void SetDefaultTrainerCardsLoaded( bool value )
    {
        DefaultTrainerCardsLoaded = value;
        SaveStadiumDataManager();
    }
}

[Serializable]
public class StadiumDataManagerSaveData
{
    public int NextPokemonID;
    public int NextTrainerCardID;
    public bool DefaultTrainerCardsLoaded;
}
