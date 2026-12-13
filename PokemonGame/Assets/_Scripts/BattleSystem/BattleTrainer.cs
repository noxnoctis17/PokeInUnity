using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum ControlType { Player, CPU, }
public class BattleTrainer
{
    public ControlType ControlType { get; private set; }
    public string TrainerName { get; private set; }
    public string TrainerClass { get; private set; }
    public int TrainerSkillLevel { get; private set; }
    public GameObject TrainerCenter { get; private set; }
    public MusicTheme BattleTheme { get; private set; }
    public List<Pokemon> Party { get; private set; }
    public Sprite Portrait { get; private set; }
    public DialogueColorSO DialogueColor { get; private set; }
    public Dictionary<TrainerClasses, string> TrainerClassDB { get; private set; }

    public BattleTrainer //--Just easier to read the constructor overloads like this lol
        (
            ControlType controller,
            string name,
            TrainerClasses trainerClass,
            GameObject trainerCenter,
            Sprite portrait,
            DialogueColorSO dialogueColor,
            List<Pokemon> party,
            int skillLevel = 0,
            MusicTheme battleTheme = default
        )
    {
        SetClassDB();
        ControlType = controller;
        TrainerName = name;
        TrainerClass = TrainerClassDB[trainerClass];
        TrainerCenter = trainerCenter;
        TrainerSkillLevel = skillLevel;
        Portrait = portrait;
        DialogueColor = dialogueColor;
        BattleTheme = battleTheme;
        Party = CloneParty( party );            
    }

    private void SetClassDB()
    {
        TrainerClassDB = new()
        {
            { TrainerClasses.None,          "" },
            { TrainerClasses.AceTrainer,    "Ace Trainer" },
            { TrainerClasses.Hiker,         "Hiker" },
            { TrainerClasses.Lass,          "Lass" },
            { TrainerClasses.Youngster,     "Youngster" },
            { TrainerClasses.Swimmer,       "Swimmer" },
            { TrainerClasses.BugCatcher,    "Bug Catcher" },
            { TrainerClasses.GymLeader,     "Gym Leader" },
            { TrainerClasses.EliteFour,     "Elite Four" },
            { TrainerClasses.Champion,      "Champion" },
            { TrainerClasses.Trainer,       "Trainer" },
        };
    }

    public void InitializePartyScreen()
    {
        GameEvents.RaisePartyUpdated( Party ); //--any weird party display stuff is because of this! this is currently assuming only one party screen needs to be active!
    }

    private List<Pokemon> CloneParty( List<Pokemon> party )
    {
        List<Pokemon> clonedParty = new();

        for( int p = 0; p < party.Count; p++ )
        {
            var pokemon = party[p];
            List<MoveSO> moves = new();

            //--Recreate Movelist
            for( int m = 0; m < pokemon.ActiveMoves.Count; m++ )
            {
                moves.Add( pokemon.ActiveMoves[m].MoveSO );
            }

            //--Create Objects
            TrainerPokemon template = new(
                pokemon.PokeSO,
                pokemon.NickName,
                pokemon.Level,
                pokemon.CurrentNature,
                pokemon.AbilityID,
                pokemon.HeldItem,
                pokemon.HP_EVs,
                pokemon.ATK_EVs,
                pokemon.DEF_EVs,
                pokemon.SPATK_EVs,
                pokemon.SPDEF_EVs,
                pokemon.SPE_EVs,
                pokemon.CurrentBall,
                pokemon.Gender,
                moves
                );
                
            Pokemon clone = new( template );

            //--Sync
            clone.CurrentHP = pokemon.CurrentHP;
            if( pokemon.SevereStatus != null )
                clone.SyncSevereStatus( pokemon.SevereStatus.ID );

            for( int m = 0; m < clone.ActiveMoves.Count; m++ )
            {
                clone.ActiveMoves[m].PP = pokemon.ActiveMoves[m].PP;
            }

            clone.CloneOverridePID( pokemon.PID );

            clonedParty.Add( clone );
        }

        return clonedParty;
    }

    public void ReplaceParty( List<Pokemon> newParty )
    {
        Party.Clear();
        Party = CloneParty( newParty );
    }

    public void InitializePartyAtLevelCap( int level )
    {
        for( int i = 0; i < Party.Count; i++ )
            Party[i].SetBattleLevelCap( level ); //--this full heals for now
    }

    public Pokemon GetHealthyPokemon( List<Pokemon> dontInclude = null )
    {
        var healthyPokemon = Party.Where( x => x.CurrentHP > 0 ).ToList();
        
        if( dontInclude != null )
            healthyPokemon = healthyPokemon.Where( p => !dontInclude.Contains( p ) ).ToList();

        return healthyPokemon.FirstOrDefault();
    }

    public List<Pokemon> GetHealthyPokemon( int unitCount )
    {
        return Party.Where( x => x.CurrentHP > 0 ).Take( unitCount ).ToList();
    }

    public void SwitchPokemonPosition( Pokemon a, Pokemon b )
    {
        int indexA = Party.IndexOf( a );
        int indexB = Party.IndexOf( b );

        if( indexA < 0 || indexB < 0 )
            return;
        
        ( Party[indexA], Party[indexB] ) = ( Party[indexB], Party[indexA] );
        GameEvents.RaisePartyUpdated( Party );
    }

    public void UpdateCenterPosition( Vector3 pos )
    {
        TrainerCenter.transform.position = pos;
    }
}

public static class BattleTrainerFactory
{
    public static BattleTrainer FromWild( List<Pokemon> party )
    {
        return new BattleTrainer
        (
            controller: ControlType.CPU,
            name: "Wild",
            trainerClass: TrainerClasses.None,
            trainerCenter: null,
            portrait: null,
            dialogueColor: null,
            party: party,
            skillLevel: 0,
            battleTheme: default
        );
    }

    public static BattleTrainer FromNPC( Trainer npc )
    {
        return new BattleTrainer
        (
            controller: ControlType.CPU,
            name: npc.TrainerName,
            trainerClass: npc.TrainerClass,
            trainerCenter: npc.TrainerCenter,
            portrait: npc.TrainerSO.Portrait,
            dialogueColor: npc.DialogueColor,
            party: npc.BuildTrainerParty(),
            skillLevel: npc.TrainerSkillLevel,
            battleTheme: npc.TrainerSO.BattleTheme
        );
    }
    
    public static BattleTrainer FromPlayer( PlayerTrainer player )
    {
        return new BattleTrainer
        (
            controller: ControlType.Player,
            name: player.TrainerName,
            trainerClass: player.TrainerClass,
            trainerCenter: player.TrainerCenter,
            portrait: player.Portrait,
            dialogueColor: player.DialogueColor,
            party: player.ActiveParty,
            skillLevel: 100
        );
    }

    public static BattleTrainer FromStadiumTeam( StadiumTrainerCard team, ControlType controlType, StadiumTrainer trainer )
    {
        return new BattleTrainer
        (
            controller:     controlType,
            name:           team.TrainerName,
            trainerClass:   team.TrainerClass,
            trainerCenter:  trainer.TrainerCenter,
            portrait:       team.TrainerAppearance.Portrait.Idle[0],
            dialogueColor:  team.DialogueColors,
            party:          team.BuildParty(),
            skillLevel:     100,
            battleTheme:    team.BattleTheme
        );
    }
}
