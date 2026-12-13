using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

public class StadiumBattleManager : MonoBehaviour
{
    [SerializeField] private UI_StadiumMainMenu _mainMenu;
    [SerializeField] private StadiumArenaManager _arenaManager;
    [SerializeField] private Transform _arenaSpawnContainer;    
    [SerializeField] private UI_StadiumTeamVsTeamDisplay _teamVsTeamDisplay;
    [SerializeField] private UI_StadiumTeamOrderSelect _teamOrderSelect;
    private StadiumArena _activeArena;
    private const int SINGLES_LEVEL = 100;
    private const int DOUBLES_LEVEL = 50;

    public async void BeginBattleScenario( StadiumBattleType sbattleType, StadiumParticipants sPlayer1, StadiumParticipants sPlayer2, StadiumTrainerCard sLeftTeam, StadiumTrainerCard sRightTeam, Action<BattleResults> returnResults, StadiumArenaID arenaID = StadiumArenaID.Stadium1FreeBattle_Day )
    {
        await _mainMenu.RequestFadeToBlack();

        StadiumArena arena = _arenaManager.GetArenaPrefabFromID( arenaID );
        StadiumBattlePack battlePack = BuildBattlePack( sbattleType, sPlayer1, sPlayer2, sLeftTeam, sRightTeam, arena );

        var spawnArena = SpawnArena( arena );
        var fadeFromBlack = _mainMenu.RequestFadeFromBlack();

        await DisplayUpcomingBattle( sLeftTeam, sRightTeam );
        await fadeFromBlack;

        await _mainMenu.RequestFadeToBlack();
        await spawnArena;
        await SelectTeamOrder( battlePack.BottomBattleTrainer, battlePack.TopBattleTrainer, battlePack.BattleType );

        //--Set menus inactive to display gameplay/battle
        _mainMenu.gameObject.SetActive( false );

        bool battleComplete = false;
        BattleResults battleResults = default;

        Action<BattleResults> getResults = ( results ) =>
        {
            battleComplete = true;
            battleResults = results;
        };

        StartBattle( battlePack, getResults );

        await ExtensionMethods.WaitUntil( () => battleComplete );
        
        returnResults?.Invoke( battleResults );
    }

    private StadiumBattlePack BuildBattlePack( StadiumBattleType sbattleType, StadiumParticipants sPlayer1, StadiumParticipants sPlayer2, StadiumTrainerCard sTeam1, StadiumTrainerCard sTeam2, StadiumArena arena )
    {
        StadiumBattlePack bp = new();

        BattleType battleType = BattleType.TrainerSingles;

        StadiumTrainer topStadiumTrainer = arena.TopTrainer;
        StadiumTrainer bottomStadiumTrainer = arena.BottomTrainer;

        if( sbattleType == StadiumBattleType.Singles )
        {
            if( sPlayer1 == StadiumParticipants.CPU )
            {
                if( sPlayer2 == StadiumParticipants.CPU )
                    battleType = BattleType.AI_Singles;

                if( sPlayer2 == StadiumParticipants.Player )
                    battleType = BattleType.TrainerSingles;
            }
            else if( sPlayer1 == StadiumParticipants.Player )
            {
                if( sPlayer2 == StadiumParticipants.Player )
                    battleType = BattleType.PvP_Singles;

                if( sPlayer2 == StadiumParticipants.CPU )
                    battleType = BattleType.TrainerSingles;
            }
        }
        else if( sbattleType == StadiumBattleType.Doubles )
        {
            if( sPlayer1 == StadiumParticipants.CPU )
            {
                if( sPlayer2 == StadiumParticipants.CPU )
                    battleType = BattleType.AI_Doubles;

                if( sPlayer2 == StadiumParticipants.Player )
                    battleType = BattleType.TrainerDoubles;
            }
            else if( sPlayer1 == StadiumParticipants.Player )
            {
                if( sPlayer2 == StadiumParticipants.Player )
                    battleType = BattleType.PvP_Doubles;

                if( sPlayer2 == StadiumParticipants.CPU )
                    battleType = BattleType.TrainerDoubles;
            }
        }

        BattleTrainer topBattleTrainer;
        BattleTrainer bottomBattleTrainer;

        if( sPlayer1 == StadiumParticipants.CPU && sPlayer2 == StadiumParticipants.Player )
        {
            arena.BottomTrainer.Setup( sTeam2.TrainerAppearance );
            arena.TopTrainer.Setup( sTeam1.TrainerAppearance );

            bottomBattleTrainer = BattleTrainerFactory.FromStadiumTeam( sTeam2, ControlType.Player, bottomStadiumTrainer );
            topBattleTrainer = BattleTrainerFactory.FromStadiumTeam( sTeam1, ControlType.CPU, topStadiumTrainer );
        }
        else
        {
            ControlType bottomControlType = sPlayer1 == StadiumParticipants.Player ? ControlType.Player : ControlType.CPU;
            ControlType topControlType = sPlayer2 == StadiumParticipants.Player ? ControlType.Player : ControlType.CPU;

            arena.BottomTrainer.Setup( sTeam1.TrainerAppearance );
            arena.TopTrainer.Setup( sTeam2.TrainerAppearance );

            bottomBattleTrainer = BattleTrainerFactory.FromStadiumTeam( sTeam1, bottomControlType, bottomStadiumTrainer );
            topBattleTrainer = BattleTrainerFactory.FromStadiumTeam( sTeam2, topControlType, topStadiumTrainer );
        }

        bp.BattleType = battleType;
        bp.Arena = arena;
        bp.TopBattleTrainer = topBattleTrainer;
        bp.BottomBattleTrainer = bottomBattleTrainer;

        return bp;
    }

    private async Awaitable SpawnArena( StadiumArena arena )
    {
        if( _activeArena == null )
        {
            _activeArena = Instantiate( arena, Vector3.zero, Quaternion.identity, parent: _arenaSpawnContainer );
            _activeArena.SetTrainerContainerActive( true );
        }

        await Awaitable.NextFrameAsync();
    }

    public void DestroyArena()
    {
        Destroy( _activeArena );
    }

    private async Awaitable DisplayUpcomingBattle( StadiumTrainerCard bottomTeam, StadiumTrainerCard topTeam )
    {
        await _teamVsTeamDisplay.DisplayBattleDetails( bottomTeam, topTeam );
    }

    private async Awaitable SelectTeamOrder( BattleTrainer bottomTrainer, BattleTrainer topTrainer, BattleType battleType )
    {
        Action<List<Pokemon>, List<Pokemon>> teamOrderAssignments = ( bottomTeam, topTeam ) =>
        {
            //--Bottom Trainer
            bottomTrainer.ReplaceParty( bottomTeam.ToList() );

            if( battleType == BattleType.TrainerSingles || battleType == BattleType.AI_Singles || battleType == BattleType.PvP_Singles )
                bottomTrainer.InitializePartyAtLevelCap( SINGLES_LEVEL );
            else if( battleType == BattleType.TrainerDoubles || battleType == BattleType.AI_Doubles || battleType == BattleType.PvP_Doubles )
                bottomTrainer.InitializePartyAtLevelCap( DOUBLES_LEVEL );
            else
                Debug.LogError( $"No valid battleType set! Not setting default levels.... This is an error!" );

            //--TopTrainer
            topTrainer.ReplaceParty( topTeam.ToList() );

            if( battleType == BattleType.TrainerSingles || battleType == BattleType.AI_Singles || battleType == BattleType.PvP_Singles )
                topTrainer.InitializePartyAtLevelCap( SINGLES_LEVEL );
            else if( battleType == BattleType.TrainerDoubles || battleType == BattleType.AI_Doubles || battleType == BattleType.PvP_Doubles )
                topTrainer.InitializePartyAtLevelCap( DOUBLES_LEVEL );
            else
                Debug.LogError( $"No valid battleType set! Not setting default levels.... This is an error!" );
        };

        await _teamOrderSelect.Setup( bottomTrainer.Party, topTrainer.Party, bottomTrainer.ControlType, topTrainer.ControlType, battleType, _mainMenu, teamOrderAssignments );
    }

    private void StartBattle( StadiumBattlePack bp, Action<BattleResults> returnResults )
    {
        if( bp.BattleType == BattleType.TrainerSingles || bp.BattleType == BattleType.TrainerDoubles )
            BattleController.Instance.InitTrainerBattle( bp.BottomBattleTrainer, bp.TopBattleTrainer, bp.BattleType, returnResults, false, bp.Arena );

        else if( bp.BattleType == BattleType.AI_Singles || bp.BattleType == BattleType.AI_Doubles )
            BattleController.Instance.InitAITrainerBattle( bp.BottomBattleTrainer, bp.TopBattleTrainer, bp.BattleType, returnResults, bp.Arena );
    }
}

public struct StadiumBattlePack
{
    public BattleType BattleType;
    public StadiumArena Arena;

    public BattleTrainer TopBattleTrainer;
    public BattleTrainer BottomBattleTrainer;
}
