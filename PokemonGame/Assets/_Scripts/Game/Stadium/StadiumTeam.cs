using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class StadiumTeam
{
    private TrainerSpritesSO _trainerSprites;
    private List<TrainerPokemon> _team;
    private string _trainerName;
    private TrainerClasses _trainerClass;
    private DialogueColorSO _dialogueColors;
    private MusicTheme _battleTheme;

    public TrainerSpritesSO TrainerSprites => _trainerSprites;
    public List<TrainerPokemon> Team => _team;
    public string TrainerName => _trainerName;
    public TrainerClasses TrainerClass => _trainerClass;
    public DialogueColorSO DialogueColors => _dialogueColors;
    public MusicTheme BattleTheme => _battleTheme;

    public StadiumTeam()
    {
        _team = new();
        _battleTheme = MusicTheme.BattleThemeDefault;
    }

    public StadiumTeam( StadiumDefaultTeams defaultTeam, TrainerSpritesSO defaultTrainerSprites )
    {
        _team = new();

        for( int p = 0; p < defaultTeam.Team.RentalTeam.Count; p++ )
        {
            var pokemon = defaultTeam.Team.RentalTeam[p];
            AddPokemon( pokemon );
        }

        if( defaultTeam.TrainerSprites == null )
            SetTrainerSprites( defaultTeam.TrainerSprites );
        else
            SetTrainerSprites( defaultTrainerSprites );

        SetTrainerName( defaultTeam.TrainerName );
        SetTrainerClass( defaultTeam.TrainerClass );
        SetDialogueColors( defaultTeam.DialogueColors );
        SetBattleTheme( defaultTeam.BattleTheme );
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

    public void SetTrainerSprites( TrainerSpritesSO trainerSprites )
    {
        _trainerSprites = trainerSprites;
    }

    public void SetTrainerName( string name )
    {
        _trainerName = name;
    }

    public void SetTrainerClass( TrainerClasses trainerClass )
    {
        _trainerClass = trainerClass;
    }

    public void SetDialogueColors( DialogueColorSO colors )
    {
        _dialogueColors = colors;
    }

    public void SetBattleTheme( MusicTheme battleTheme )
    {
        _battleTheme = battleTheme;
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
