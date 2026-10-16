using UnityEngine;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;

public class StadiumBattleManager : MonoBehaviour
{
    [SerializeField] private UI_StadiumMainMenu _mainMenu;
    [SerializeField] private StadiumArenaManager _arenaManager;
    [SerializeField] private Transform _arenaSpawnContainer;    
    [SerializeField] private UI_StadiumTeamVsTeamDisplay _teamVsTeamDisplay;
    [SerializeField] private UI_StadiumTeamOrderSelect _teamOrderSelect;
    private const int SINGLES_LEVEL = 100;
    private const int DOUBLES_LEVEL = 50;

    private async Awaitable DisplayUpcomingBattle( StadiumTeam bottomTeam, StadiumTeam topTeam )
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

    private async Awaitable SpawnArena( StadiumArena arena )
    {
        StadiumArena stadiumArena = Instantiate( arena, Vector3.zero, Quaternion.identity, parent: _arenaSpawnContainer );
        stadiumArena.SetTrainerContainerActive( true );

        await Awaitable.NextFrameAsync();
    }

    public async void BeginBattleScenario( StadiumBattleType sbattleType, StadiumParticipants sPlayer1, StadiumParticipants sPlayer2, StadiumTeam sLeftTeam, StadiumTeam sRightTeam, StadiumArenaID arenaID = StadiumArenaID.Stadium1FreeBattle_Day )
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

        _mainMenu.gameObject.SetActive( false );

        StartBattle( battlePack );
    }

    private async void StartBattle( StadiumBattlePack bp )
    {
        if( bp.BattleType == BattleType.TrainerSingles || bp.BattleType == BattleType.TrainerDoubles )
            BattleController.Instance.InitTrainerBattle( bp.BottomBattleTrainer, bp.TopBattleTrainer, bp.BattleType, bp.Arena );

        else if( bp.BattleType == BattleType.AI_Singles || bp.BattleType == BattleType.AI_Doubles )
            BattleController.Instance.InitAITrainerBattle( bp.BottomBattleTrainer, bp.TopBattleTrainer, bp.BattleType, bp.Arena );
    }

    private StadiumBattlePack BuildBattlePack( StadiumBattleType sbattleType, StadiumParticipants sPlayer1, StadiumParticipants sPlayer2, StadiumTeam sTeam1, StadiumTeam sTeam2, StadiumArena arena )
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
            arena.BottomTrainer.Setup( sTeam2.TrainerSprites );
            arena.TopTrainer.Setup( sTeam1.TrainerSprites );

            bottomBattleTrainer = BattleTrainerFactory.FromStadiumTeam( sTeam2, ControlType.Player, bottomStadiumTrainer );
            topBattleTrainer = BattleTrainerFactory.FromStadiumTeam( sTeam1, ControlType.CPU, topStadiumTrainer );
        }
        else
        {
            ControlType bottomControlType = sPlayer1 == StadiumParticipants.Player ? ControlType.Player : ControlType.CPU;
            ControlType topControlType = sPlayer2 == StadiumParticipants.Player ? ControlType.Player : ControlType.CPU;

            arena.BottomTrainer.Setup( sTeam1.TrainerSprites );
            arena.TopTrainer.Setup( sTeam2.TrainerSprites );

            bottomBattleTrainer = BattleTrainerFactory.FromStadiumTeam( sTeam1, bottomControlType, bottomStadiumTrainer );
            topBattleTrainer = BattleTrainerFactory.FromStadiumTeam( sTeam2, topControlType, topStadiumTrainer );
        }

        bp.BattleType = battleType;
        bp.Arena = arena;
        bp.TopBattleTrainer = topBattleTrainer;
        bp.BottomBattleTrainer = bottomBattleTrainer;

        return bp;
    }
}

public struct StadiumBattlePack
{
    public BattleType BattleType;
    public StadiumArena Arena;

    public BattleTrainer TopBattleTrainer;
    public BattleTrainer BottomBattleTrainer;
}
