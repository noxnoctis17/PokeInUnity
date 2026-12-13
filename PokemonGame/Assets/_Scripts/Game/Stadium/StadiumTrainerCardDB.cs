using UnityEngine;
using System.Collections.Generic;
using System;

public class StadiumTrainerCardDB : MonoBehaviour
{
    [SerializeField] private StadiumDataManager _dataManager;
    [SerializeField] private StadiumPremadeTeamsSO _defaultTrainerCards;
    [SerializeField] private StadiumPremadeTeamsSO _unlockableTrainerCards;
    [SerializeField] private TrainerSpritesSO _defaultTrainerAppearance;
    private List<StadiumTrainerCard> _currentlyLoadedTrainerCards;
    public Dictionary<int, StadiumTrainerCard> TrainerCards { get; private set; }
    public StadiumPremadeTeamsSO UnlockableTrainerCards => _unlockableTrainerCards;
    public bool TrainerCardsLoaded { get; private set; }

    private void Start()
    {
        InitialLoad();
    }

    public void InitialLoad()
    {
        TrainerCards ??= new();
        
        if( !_dataManager.DefaultTrainerCardsLoaded )
            LoadDefaultsToStadium();
    }

    private void LoadDefaultsToStadium()
    {
        Debug.LogError( $"Adding Default Trainer Cards to Database" );
        RequestLoadTrainerCardDB();

        for( int i = 0; i < _defaultTrainerCards.List.Count; i++ )
        {
            var defaultTeam = _defaultTrainerCards.List[i];
            StadiumTrainerCard stadiumTeam = new( defaultTeam, _defaultTrainerAppearance );

            AddCardToDatabase( stadiumTeam );
        }

        _dataManager.SetDefaultTrainerCardsLoaded( true );
        _dataManager.SaveTrainerCardDB( this );
        RequestUnloadTrainerCardDB();
    }

    public void RequestLoadTrainerCardDB()
    {
        if( TrainerCardsLoaded )
            return;

        TrainerCards = new();
        
        var saveData = _dataManager.RequestTrainerCardDB();

        if( saveData != null )
        {
            TrainerSpritesDB.Init();

            for( int i = 0; i < saveData.TrainerCards.Count; i++ )
            {
                StadiumTrainerCard card = new( saveData.TrainerCards[i] );
                TrainerCards.Add( card.StadiumID, card );
            }

            TrainerSpritesDB.Clear();
        }

        TrainerCardsLoaded = true;
    }

    public void RequestUnloadTrainerCardDB()
    {
        if( !TrainerCardsLoaded )
            return;

        TrainerCards.Clear();
        TrainerCards = null;
        TrainerCardsLoaded = false;
    }

    public void RequestSaveDatabase()
    {
        _dataManager.SaveTrainerCardDB( this );
    }

    public void AddCardToDatabase( StadiumTrainerCard team )
    {
        int id = _dataManager.RequestNextTrainerCardID();
        team.SetStadiumID( id );

        TrainerCards.Add( team.StadiumID, team );
        RequestSaveDatabase();
    }

    public void AddCurrentLoadedTrainerCard( StadiumTrainerCard team )
    {
        _currentlyLoadedTrainerCards ??= new();
        _currentlyLoadedTrainerCards.Add( team );
    }

    public void UpdateTrainerCardDatabase()
    {
        RequestLoadTrainerCardDB();

        for( int i = 0; i < _currentlyLoadedTrainerCards.Count; i++ )
        {
            var id = _currentlyLoadedTrainerCards[i].StadiumID;
            if( TrainerCards.ContainsKey( id ) )
                TrainerCards[id] = _currentlyLoadedTrainerCards[i];
            else
                Debug.LogError( $"Currently loaded team does not exist in save data!" );
        }

        RequestSaveDatabase();
    }

    public void UpdateTrainerCardInDatabase( StadiumTrainerCard card )
    {
        RequestLoadTrainerCardDB();

        if( TrainerCards.ContainsKey( card.StadiumID ) )
            TrainerCards[card.StadiumID] = card;

        RequestSaveDatabase();
    }

    public void UnlockTrainerCard( StadiumDefaultTrainerCards card )
    {
        card.UnlockTeam();
        //--Convert to StadiumTeam
        //--AddTeam
        //--Add trainer sprites to available trainer sprites db if they're not unlocked already
    }

    public void RemoveTrainerCard( StadiumTrainerCard card )
    {
        if( TrainerCards.ContainsKey( card.StadiumID ) )
            TrainerCards.Remove( card.StadiumID );
        else
            Debug.LogError( $"Trainer Card not found! Not removing anything..." );
    }
}

public class StadiumTrainerCardDBSaveData
{
    public List<StadiumTrainerCardSaveData> TrainerCards;
    public List<int> UnlockedCardIndices;
}
