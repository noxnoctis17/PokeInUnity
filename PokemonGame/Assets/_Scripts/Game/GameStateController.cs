using UnityEngine;
using UnityEngine.EventSystems;
using System;
using System.Collections.Generic;
using NoxNoctisDev.StateMachine;

public enum GameStateType { FreeRoamState, DialogueState, BattleState, PauseScreenState, TitleScreenState }

public class GameStateController : MonoBehaviour
{
//=========================[INSTANCE & STATE MACHINE]====================================
    public static GameStateController Instance { get; private set; }
    public StateStackMachine<GameStateController> GameStateMachine { get; private set; }
    public GameStateType CurrentStateEnum { get; private set; }

    [SerializeField] private TitleScreenState _titleScreenState;
    [SerializeField] private BattleState _battleState;
    [SerializeField] private FreeRoamState _freeRoamState;
    [SerializeField] private DialogueState _dialogueState;
    [SerializeField] private PauseScreenState _pauseScreenState;

    public TitleScreenState TitleScreenState => _titleScreenState;
    public BattleState BattleState => _battleState;
    public FreeRoamState FreeRoamState => _freeRoamState;
    public DialogueState DialogueState => _dialogueState;
    public PauseScreenState PauseScreenState => _pauseScreenState;

//=============================[PRIVATE VARIABLES]=======================================
    // [SerializeField] private BattleSystem _battleSystem;
    // [SerializeField] private GameObject _battleSystemContainer;
    // [SerializeField] private EventSystem _eventSystem;

//=============================[PROPERTIES & PUBLIC GETTERS]=============================
    // public BattleSystem BattleSystem => _battleSystem;
    // public GameObject BattleSystemContainer => _battleSystemContainer;
    // public EventSystem EventSystem => _eventSystem;
    public Stack<StateMachine<WildPokemon>> WildmonStateDisplayTest { get; set; } //--EVENTUALLY REMOVE REMOVE REMOVE!!

//======================================[ACTIONS]========================================
    public Action OnGameStateChanged;
    public Action OnDialogueStateEntered;
    public Action OnDialogueStateExited;
    public static Action OnGamePaused;
    public static Action OnGameUNPaused;

//=======================================================================================

    private void OnEnable()
    {
        Instance = this;
        WildmonStateDisplayTest = new();
        GameStateMachine = new StateStackMachine<GameStateController>( this );
    }

    public void StartTitleScreen()
    {
        GameStateMachine.Push( TitleScreenState.Instance );
    }

    public void StartFreeRoam()
    {
        GameStateMachine.Push( FreeRoamState.Instance );
    }

    public void StartPokemonStadium()
    {
        // GameStateMachine.Push( StadiumState.Instance );
    }

    public void PushGameState( State<GameStateController> newState )
    {
        GameStateMachine.Push( newState );
    }

    public void ChangeGameStateEnum( GameStateType stateEnum )
    {
        CurrentStateEnum = stateEnum;
    }

    public static bool EnableStateStack;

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
        foreach( var state in GameStateMachine.StateStack ){
            GUILayout.Label( state.GetType().ToString(), style );
        }
        GUILayout.EndArea();
    }

}
