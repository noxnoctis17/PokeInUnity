using NoxNoctisDev.StateMachine;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
using System.Collections.Generic;

public class UI_GymLeaderCastle_Main : State<UI_StadiumMainMenu>
{
    private enum InternalState { None, BattleStyleSelect, RegionSelect, TeamSelect }
    public UI_StadiumMainMenu MainMenu { get; private set; }
    private InternalState _currentState;
    private Stack<InternalState> _internalStack;
    private StadiumBattleType _battleType;
    private GymLeaderCastleRegions _region;
    private Vector2 PANEL_OFF = new( -300f, 0f );
    private Vector2 PANEL_ON = new( 25f, 0f );
    [SerializeField] private MenuPanelAnimator _battleStyleAnimator;
    [SerializeField] private MenuPanelAnimator _regionAnimator;
    [SerializeField] private List<Button_Basic> _battleStyleButtons;
    [SerializeField] private List<Button_Basic> _regionButtons;
    public Button_Basic LastButton { get; private set; }

    public override async void EnterState( UI_StadiumMainMenu mainMenu )
    {
        gameObject.SetActive( false );
        MainMenu = mainMenu;
        await MainMenu.RequestFadeToBlack();
        MainMenu.TrainerCardDatabase.RequestLoadTrainerCardDB();

        _internalStack = new();
        PushInternalState( InternalState.None );
        PushInternalState( InternalState.BattleStyleSelect );

        gameObject.SetActive( true );

        await MainMenu.RequestFadeFromBlack();
    }

    public override void PauseState()
    {
        
    }

    public override void ResumeState()
    {
        
    }

    public override void ExitState()
    {
        
    }

    public void OnBack()
    {
        MainMenu.PopState();
    }

    private async void ResetPanels()
    {
        await _battleStyleAnimator.MoveAndFadePanel( 0f, PANEL_OFF, 0f, 0f, false );
        await _regionAnimator.MoveAndFadePanel( 0f, PANEL_OFF, 0f, 0f, false );
    }

    //--We're going to use Champions' style of fading and sliding the next menu set with a minor state tracker
    //--rule set state? display only singles and doubles buttons. those buttons also push the next internal state
    //--which will be region select. then we'll pop open team select as the final state, and display it.

    //--Buttons
    public void SetBattleType( StadiumBattleType type )
    {
        _battleType = type;
    }

    public void SetRegion( GymLeaderCastleRegions region )
    {
        _region = region;
    }

    //--Internal State Management
    private void PushInternalState( InternalState state )
    {
        if( _currentState != InternalState.None )
            EndCurrentState();

        _internalStack.Push( state );
        _currentState = state;

        BeginState( _currentState );
    }

    private void PopInternalState()
    {
        if( _internalStack?.Count <= 0 )
        {
            Debug.LogError( $"Tried popping from an empty internal stack!" );
            _currentState = InternalState.None;
            return;
        }

        _internalStack.Pop();
        EndCurrentState();

        if( _internalStack?.Count > 0 )
        {
            _currentState = _internalStack.Peek();
            BeginState( _currentState );
        }
    }

    private void ClearStack()
    {
        _internalStack.Clear();
        _currentState = InternalState.None;
    }

    private void BeginState( InternalState state )
    {
        switch( state )
        {
            case InternalState.None:

                ResetPanels();

            break;

            case InternalState.BattleStyleSelect:

                EnterBattleStyleSelectState();

            break;

            case InternalState.RegionSelect:

                EnterRegionSelectState();

            break;

            case InternalState.TeamSelect:

                EnterTeamSelectState();

            break;
        }
    }

    private void EndCurrentState()
    {
        switch( _currentState )
        {
            case InternalState.BattleStyleSelect:

                // ExitBattleStyleSelectState();

            break;

            case InternalState.RegionSelect:

                // ExitRegionSelectState();

            break;

            case InternalState.TeamSelect:

                // ExitTeamSelectState();

            break;
        }
    }

    private async void EnterBattleStyleSelectState()
    {
        await _battleStyleAnimator.MoveAndFadePanel( 1f, PANEL_ON, 0.25f, 0.25f, true );
        LastButton = _battleStyleButtons[0];
    }

    private async void EnterRegionSelectState()
    {
        await _regionAnimator.MoveAndFadePanel( 1f, PANEL_ON, 0.25f, 0.25f, true );
        LastButton = _regionButtons[0];
    }

    private void EnterTeamSelectState()
    {
        
    }

    private async void RequestTeamSelect()
    {
        
    }

    private async void ExitBattleStyleSelectState()
    {
        await _battleStyleAnimator.MoveAndFadePanel( 0f, PANEL_OFF, 0f, 0f, false );
    }

    private async void ExitRegionSelectState()
    {
        await _regionAnimator.MoveAndFadePanel( 0f, PANEL_OFF, 0f, 0f, false );
    }

    private void ExitTeamSelectState()
    {

    }
}
