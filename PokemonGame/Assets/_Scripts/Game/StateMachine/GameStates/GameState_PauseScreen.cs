using System.Collections;
using System.Collections.Generic;
using NoxNoctisDev.StateMachine;
using UnityEngine;

public class GameState_PauseScreen : State<GameStateController>
{
    public static GameState_PauseScreen Instance;
    private GameStateController _gameStateController;
    private MenuManager _menuManager;

    private void Awake()
    {
        Instance = this;
    }

    public void RegisterMenuManager()
    {
        _menuManager = GlobalReferences.Instance.MenuManager;
    }

    //--This state is currently a buffer between freeroam and the pause menu entering a dialogue state, designed to help manage player's controls correctly
    //--between states by not causing the dialogue state to pop and return to the freeroam state while the player is inside of the pause screen
    public override void EnterState( GameStateController owner )
    {
        Debug.Log( $"Entered State: {this}" );
        
        _gameStateController = owner;
        _gameStateController.ChangeGameStateEnum( GameStateType.PauseScreen );
        GameEvents.RaiseGamePaused(); //--This event handles control scheme instead
        _menuManager.EnterPauseMenuTree();

        //--We should also properly handle whatever needs to happen when the game
        //--actually pauses, like spawners stopping, timescale 0, etc.
    }

    public override void ResumeState()
    {
        Debug.Log( $"Return to State: {this}" );
        
        _gameStateController.ChangeGameStateEnum( GameStateType.PauseScreen );
        GameEvents.RaiseGamePaused(); //--This event handles control scheme instead
    }

    public override void ExitState()
    {
        Debug.Log( $"Exited State: {this}" );
        _menuManager.Pop();
    }
}
