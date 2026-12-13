using UnityEngine;
using System;
using System.Collections.Generic;
using NoxNoctisDev.StateMachine;

public enum GameStateType { FreeRoam, Dialogue, Battle, PauseScreen, TitleScreen, StadiumMode, EvolutionState }

public class GameStateController : MonoBehaviour
{
//=========================[INSTANCE & STATE MACHINE]====================================
    public static GameStateController Instance { get; private set; }
    public StateStackMachine<GameStateController> GameStateMachine { get; private set; }
    public GameStateType CurrentStateEnum { get; private set; }

    [Header( "Game States" )]
    [SerializeField] private GameState_TitleScreen _titleScreenState;
    [SerializeField] private GameState_Battle _battleState;
    [SerializeField] private GameState_FreeRoam _freeRoamState;
    [SerializeField] private GameState_Dialogue _dialogueState;
    [SerializeField] private GameState_PauseScreen _pauseScreenState;
    [SerializeField] private GameState_StadiumMode _stadiumMode;
    private Dictionary<GameStateType, State<GameStateController>> _gameStates;

    public GameState_TitleScreen TitleScreenState => _titleScreenState;
    public GameState_Battle BattleState => _battleState;
    public GameState_FreeRoam FreeRoamState => _freeRoamState;
    public GameState_Dialogue DialogueState => _dialogueState;
    public GameState_PauseScreen PauseScreenState => _pauseScreenState;
    public Stack<StateMachine<WildPokemon>> WildmonStateDisplayTest { get; set; } //--EVENTUALLY REMOVE REMOVE REMOVE!!

    private void OnEnable()
    {
        Instance = this;
        WildmonStateDisplayTest = new();
        GameStateMachine = new StateStackMachine<GameStateController>( this );
        InitializeGameStateDictionary();

        GameEvents.OnGlobalReferenceServicesRegistered += _pauseScreenState.RegisterMenuManager;
    }

    public void StartTitleScreen()
    {
        GameStateMachine.Push( GameState_TitleScreen.Instance );
    }

    public void StartCampaign()
    {
        GameMode.SetGameMode( CurrentGameMode.Campaign );
        GameStateMachine.Push( GameState_FreeRoam.Instance );
    }

    public void StartStadium()
    {
        GameMode.SetGameMode( CurrentGameMode.Stadium );
        PushGameState( GameStateType.StadiumMode );
    }

    public void PushGameState( State<GameStateController> newState )
    {
        GameStateMachine.Push( newState );
    }

    public void PushGameState( GameStateType state )
    {
        PushGameState( _gameStates[state] );
    }

    public void ChangeGameStateEnum( GameStateType stateEnum )
    {
        CurrentStateEnum = stateEnum;
    }

    private void InitializeGameStateDictionary()
    {
        _gameStates = new()
        {
            { GameStateType.TitleScreen, _titleScreenState },
            { GameStateType.Battle, _battleState },
            { GameStateType.FreeRoam, _freeRoamState },
            { GameStateType.Dialogue, _dialogueState },
            { GameStateType.PauseScreen, _pauseScreenState },
            { GameStateType.StadiumMode, _stadiumMode },
            // { GameStateType.EvolutionState, _evolutionState }, //--eventually get this here! --12/03/26
        };
    }

#if UNITY_EDITOR
    private void OnGUI()
    {
        if( !StateMachineDisplays.Show_GameStateStateStack )
            return;

        var style = new GUIStyle();
        style.fontSize = 30;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;

        GUILayout.BeginArea( new Rect( 710, 0, 600, 500 ) );
        GUILayout.Label( "STATE STACK", style );

        foreach( var state in GameStateMachine.StateStack )
        {
            GUILayout.Label( state.GetType().ToString(), style );
        }

        GUILayout.EndArea();
    }
#endif
}
