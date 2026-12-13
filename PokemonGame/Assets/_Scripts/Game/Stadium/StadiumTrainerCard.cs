using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class StadiumTrainerCard
{
    private TrainerSpritesSO _trainerAppearance;
    private List<TrainerPokemon> _team;
    private string _trainerName;
    private string _teamName;
    private TrainerClasses _trainerClass;
    private DialogueColorSO _dialogueColors;
    private MusicTheme _battleTheme;

    public TrainerSpritesSO TrainerAppearance => _trainerAppearance;
    public List<TrainerPokemon> Team => _team;
    public string TrainerName => _trainerName;
    public string TeamName => _teamName;
    public TrainerClasses TrainerClass => _trainerClass;
    public DialogueColorSO DialogueColors => _dialogueColors;
    public MusicTheme BattleTheme => _battleTheme;
    public int StadiumID { get; private set; }
    
    //--Stadium Record
    public int CastleFloor { get; private set; }
    public int TournamentWins { get; private set; }
    public int FreeBattleWins { get; private set; }
    public int FreeBattleLoses { get; private set; }

    public StadiumTrainerCard()
    {
        CastleFloor = 0;
        TournamentWins = 0;
        FreeBattleWins = 0;
        FreeBattleLoses = 0;

        _team = new();
        _battleTheme = MusicTheme.BattleThemeDefault;
    }

    public StadiumTrainerCard( StadiumDefaultTrainerCards defaultTeam, TrainerSpritesSO defaultTrainerSprites )
    {
        CastleFloor = 0;
        TournamentWins = 0;
        FreeBattleWins = 0;
        FreeBattleLoses = 0;

        _team = new();

        for( int p = 0; p < defaultTeam.Team.RentalTeam.Count; p++ )
        {
            var pokemon = defaultTeam.Team.RentalTeam[p];
            AddPokemon( pokemon );
        }

        if( defaultTeam.TrainerSprites == null )
            SetTrainerAppearance( defaultTeam.TrainerSprites );
        else
            SetTrainerAppearance( defaultTrainerSprites );

        SetTrainerName( defaultTeam.TrainerName );
        SetTrainerClass( defaultTeam.TrainerClass );
        SetTeamName( defaultTeam.TeamName );
        SetDialogueColors( defaultTeam.DialogueColors );
        SetBattleTheme( defaultTeam.BattleTheme );
    }

    public StadiumTrainerCard( StadiumTrainerCardSaveData saveData )
    {
        _trainerName = saveData.TrainerName;
        _trainerClass = (TrainerClasses)saveData.TrainerClass;
        _trainerAppearance = TrainerSpritesDB.GetTrainerSpritesByName( saveData.TrainerAppearance );
        
        _team = new();
        _teamName = saveData.TeamName;
        
        // DialogueColors = saveData.DialogueColors;
        _battleTheme = (MusicTheme)saveData.BattleTheme;

        StadiumID = saveData.StadiumID;

        //--Record/Progress
        CastleFloor = saveData.CastleFloor;
        TournamentWins = saveData.TournamentWins;
        FreeBattleWins = saveData.FreeBattleWins;
        FreeBattleLoses = saveData.FreeBattleLoses;

        for( int i = 0; i < saveData.Team.Count; i++ )
        {
            TrainerPokemon pokemon = new( saveData.Team[i] );
            _team.Add( pokemon );
        }
    }

    public void ApplyTrainerCardChanges( TrainerCardChanges changes )
    {
        _team = new();
        for( int i = 0; i < changes.Team.Count; i++ )
            _team.Add( changes.Team[i] );

        SetTrainerAppearance( changes.TrainerAppearance );
        SetTrainerName( changes.TrainerName );
        SetTrainerClass( changes.TrainerClass );
        SetTeamName( changes.TeamName );
        SetDialogueColors( changes.DialogueColors );
        SetBattleTheme( changes.BattleTheme );
    }

    public void AddPokemon( TrainerPokemon pokemon )
    {
        if( _team?.Count >= 6 )
        {
            Debug.LogError( $"Cannot add more than 6 Pokemon to a Stadium Team!" );
            return;
        }

        _team.Add( pokemon );
    }

    public void RemovePokemon( TrainerPokemon pokemon )
    {
        if( _team?.Count > 0 )
        {
            if( _team.Contains( pokemon ) )
                _team.Remove( pokemon );
        }
        else
        {
            Debug.LogError( $"No Pokemon on team to remove!" );
            return;
        }
    }

    public void SetTrainerAppearance( TrainerSpritesSO trainerSprites )
    {
        _trainerAppearance = trainerSprites;
    }

    public void SetTrainerName( string name )
    {
        _trainerName = name;
    }

    public void SetTrainerClass( TrainerClasses trainerClass )
    {
        _trainerClass = trainerClass;
    }

    public void SetTeamName( string teamName )
    {
        _teamName = teamName;
    }

    public void SetDialogueColors( DialogueColorSO colors )
    {
        _dialogueColors = colors;
    }

    public void SetBattleTheme( MusicTheme battleTheme )
    {
        _battleTheme = battleTheme;
    }

    public void SetStadiumID( int id )
    {
        StadiumID = id;
    }

    public void UpdateCastleProgress()
    {
        //--This will be its own thing, probably a class
    }

    public void UpdateTournamentWins()
    {
        TournamentWins++;
    }

    public void UpdateFreeBattleWins()
    {
        FreeBattleWins++;
    }

    public void UpdateFreeBattleLoses()
    {
        FreeBattleLoses++;
    }

    public List<Pokemon> BuildParty()
    {
        List<Pokemon> party = new();

        for( int i = 0; i < _team.Count; i++ )
        {
            Pokemon pokemon = new( _team[i] );
            party.Add( pokemon );
        }

        return party;
    }
}

[Serializable]
public class StadiumTrainerCardSaveData
{
    public string TrainerAppearance;
    public List<TrainerPokemonSaveData> Team;
    public string TrainerName;
    public string TeamName;
    public int TrainerClass;
    // public DialogueColorSO DialogueColors; //--we need to do something else for this
    public int BattleTheme;
    public int StadiumID;

    //--Stadium Record
    public int CastleFloor;
    public int TournamentWins;
    public int FreeBattleWins;
    public int FreeBattleLoses;
}
