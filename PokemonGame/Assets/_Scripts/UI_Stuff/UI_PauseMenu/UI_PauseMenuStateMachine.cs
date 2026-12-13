using System;
using NoxNoctisDev.StateMachine;
using UnityEngine;

public class UI_PauseMenuStateMachine : State<MenuManager>
{
    [SerializeField] private State<MenuManager> _pauseMenu;
    public MenuManager MenuManager { get; private set; }
    public State<MenuManager> CurrentState => MenuManager.CurrentState;

    public override void EnterState( MenuManager owner )
    {
        MenuManager = owner;
        // PlayerController.OnPause += HandlePauseMenu;
    }

    public override void ResumeState()
    {
        // PlayerController.OnPause += HandlePauseMenu;
    }

    public override void PauseState()
    {
        // PlayerController.OnPause -= HandlePauseMenu;
    }

    public override void ExitState()
    {
        // PlayerController.OnPause -= HandlePauseMenu;
    }

    private void OnGUI()
    {
        if( !StateMachineDisplays.Show_PauseScreenStateStack )
            return; 

        var style = new GUIStyle();
        style.fontSize = 30;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;

        GUILayout.BeginArea( new Rect( 1400, 0, 600, 500 ) );
        GUILayout.Label( "STATE STACK", style );
        
        foreach( var state in MenuManager.StateMachine.StateStack )
        {
            GUILayout.Label( state.GetType().ToString(), style );
        }

        GUILayout.EndArea();
    }
}
