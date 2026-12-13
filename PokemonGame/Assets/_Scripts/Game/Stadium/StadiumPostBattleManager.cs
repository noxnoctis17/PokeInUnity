using NoxNoctisDev.StateMachine;
using UnityEngine;

public class StadiumPostBattleManager : MonoBehaviour
{
    private UI_StadiumMainMenu _mainMenu;
    private BattleResults _results;
    [SerializeField] private UI_StadiumTeamVsTeamDisplay _teamVsTeamResults;
    [SerializeField] private UI_StadiumPostFreeBattle _postFreeBattle;

    public async void DisplayBattleResults( UI_StadiumMainMenu mainMenu, BattleResults results, StadiumBattleCallers battleCaller )
    {
        _results = results;
        _mainMenu = mainMenu;

        await _mainMenu.RequestFadeToBlack();
        await _teamVsTeamResults.DisplayBattleResults( _results, _mainMenu );

        switch( battleCaller )
        {
            case StadiumBattleCallers.FreeBattle:       await HandlePost_FreeBattle( results );         break;
            case StadiumBattleCallers.WorldTournament:  await HandlePost_WorldTournament( results );    break;
            case StadiumBattleCallers.GymLeaderCastle:  await HandlePost_GymLeaderCastle( results );    break;
        }

        _teamVsTeamResults.gameObject.SetActive( false );
    }

    private async Awaitable HandlePost_FreeBattle( BattleResults results )
    {
        //--Update Free Battle W/L data
        if( results.TopTrainerVictory )
        {
            _mainMenu.FreeBattle.RightTeam.UpdateFreeBattleWins();
            _mainMenu.FreeBattle.LeftTeam.UpdateFreeBattleLoses();
            _mainMenu.TrainerCardDatabase.UpdateTrainerCardDatabase();
        }

        if( results.BottomTrainerVictory )
        {
            _mainMenu.FreeBattle.LeftTeam.UpdateFreeBattleWins();
            _mainMenu.FreeBattle.RightTeam.UpdateFreeBattleLoses();
            _mainMenu.TrainerCardDatabase.UpdateTrainerCardDatabase();
        }

        await _postFreeBattle.BeginPostBattle( _mainMenu );
    }

    private async Awaitable HandlePost_WorldTournament( BattleResults results )
    {
        //--Update Tournament Wins if won entire event

        await Awaitable.NextFrameAsync();
    }

    private async Awaitable HandlePost_GymLeaderCastle( BattleResults results )
    {
        //--Update Gym Leader Castle Progress if progress was made/battle was won

        await Awaitable.NextFrameAsync();
    }
}
