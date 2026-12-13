using System.Collections.Generic;
using NoxNoctisDev.StateMachine;
using UnityEngine;
using UnityEngine.UI;
using System;
using DG.Tweening;

public enum StadiumBattleCallers { FreeBattle, WorldTournament, GymLeaderCastle }
public enum StadiumMenuStates { Base, GymLeaderCastle, WorldTournament, Storage, TeamBuilder, FreeBattle }
public enum StadiumBattleType { None, Singles, Doubles }
public enum StadiumParticipants { None, Player, CPU }
public class UI_StadiumMainMenu : MonoBehaviour
{
    //--State Machine--
    public StateStackMachine<UI_StadiumMainMenu> StateMachine { get; private set; }
    public Dictionary<StadiumMenuStates, State<UI_StadiumMainMenu>> MenuStates { get; private set; }

    //--States--
    [SerializeField] private Image _fadeToBlack;
    [SerializeField] private UI_StadiumTeamSelect _teamDisplay;
    [SerializeField] private UI_StadiumMenu_BaseState _baseState;
    [SerializeField] private StadiumPostBattleManager _postBattle;
    [SerializeField] private UI_StadiumMenu_FreeBattleState _freeBattleState;
    [SerializeField] private UI_GymLeaderCastle_Main _gymLeaderCastleState;
    [SerializeField] private UI_StadiumTeamBuilderMain _teamBuilderState;
    [SerializeField] private UI_StadiumStorage _storageState;
    [SerializeField] private UI_StadiumTrainingScreen _trainingScreen;
    [SerializeField] private UI_StadiumSummaryScreen _summaryScreen;

    //--Managers
    [SerializeField] private StadiumDataManager _dataManager;
    [SerializeField] private StadiumStorage _pokemonStorage;
    [SerializeField] private StadiumTrainerCardDB _teamDatabase;
    [SerializeField] private StadiumBattleManager _battleManager;
    [SerializeField] private StadiumArenaManager _arenaManager;
    
    //--Public--
    public PlayerInput PlayerInput { get; private set; }
    public Action<Button> OnMainMenuButtonPressed;
    public Action OnTeamSelectStateEnded;
    public StadiumStorage PokemonStorage => _pokemonStorage;
    public StadiumTrainerCardDB TrainerCardDatabase => _teamDatabase;
    public StadiumBattleManager BattleManager => _battleManager;
    public StadiumArenaManager ArenaManager => _arenaManager;
    public UI_StadiumMenu_FreeBattleState FreeBattle => _freeBattleState;
    public UI_StadiumTrainingScreen TrainingScreen => _trainingScreen;

    private void Start()
    {
        //--State Machine
        StateMachine = new( this );

        MenuStates = new()
        {
            { StadiumMenuStates.Base, _baseState },
            { StadiumMenuStates.GymLeaderCastle, _gymLeaderCastleState },
            // { StadiumMenuStates.WorldTournament, new() },
            { StadiumMenuStates.Storage, _storageState },
            { StadiumMenuStates.TeamBuilder, _teamBuilderState },
            { StadiumMenuStates.FreeBattle, _freeBattleState },
        };

        //--Reference Gathering
        PlayerInput = GlobalReferences.Instance.PlayerInput;

        //--Make sure all menus are closed
        _teamBuilderState.gameObject.SetActive( false );
        _freeBattleState.gameObject.SetActive( false );
        
        PushState( StadiumMenuStates.Base );
    }

    public void Clear()
    {
        StateMachine = null;
        MenuStates.Clear();
    }

    public void PushState( StadiumMenuStates state )
    {
        StateMachine.Push( MenuStates[state] );
    }

    public void PopState()
    {
        if( StateMachine.CurrentState == _baseState )
            return;
            
        StateMachine.Pop();
    }

    public State<UI_StadiumMainMenu> GetStateClass( StadiumMenuStates state )
    {
        return MenuStates[state];
    }

    public async Awaitable RequestFadeToBlack( float duration = 0.25f )
    {
        _fadeToBlack.gameObject.SetActive( false );
        Color blackHidden = new( 0f, 0f, 0f, 0f );
        _fadeToBlack.color = blackHidden;
        _fadeToBlack.gameObject.SetActive( true );

        await _fadeToBlack.DOFade( 1f, duration ).AsyncWaitForCompletion();
        await Awaitable.EndOfFrameAsync();
    }

    public async Awaitable RequestFadeFromBlack( float duration = 0.25f )
    {
        await _fadeToBlack.DOFade( 0, duration ).AsyncWaitForCompletion();
        await Awaitable.EndOfFrameAsync();
        _fadeToBlack.gameObject.SetActive( false );
    }

    public void BeginTeamSelectState( Action<StadiumTrainerCard> teamSelectCallback )
    {
        //--Stadium Main Menu has a function of the same name that gets called by its sub menu/sub mode's main menues.
        //--Team Selection is a shared menu, so it is handled by the Stadium Mode's main menu, which all sub menus are states of.
        //--So any sub mode that requires team selection "requests" the team select state from the main menu, which then executes
        //--this function, passing along that particular game mode's teamSelectCallback
        _teamDisplay.EnterTeamSelect( teamSelectCallback );
    }

    public void RequestPostBattleState( StadiumBattleCallers battleCaller, BattleResults results )
    {
        _postBattle.DisplayBattleResults( this, results, battleCaller );
    }

    public void RequestArenaDestroyed()
    {
        _battleManager.DestroyArena();
    }

    public void RequestSummaryScreen( TrainerPokemon currentPokemon, List<TrainerPokemon> currentTeam, Action summaryExited )
    {
        _summaryScreen.Enter( currentPokemon, currentTeam, summaryExited );
    }
}
