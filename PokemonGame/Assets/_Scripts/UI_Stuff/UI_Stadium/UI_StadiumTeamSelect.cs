using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public class UI_StadiumTeamSelect : MonoBehaviour
{
    private enum InternalState { Base, ConfirmSelection, Inspect }
    [SerializeField] private UI_StadiumMainMenu _mainMenu;
    [SerializeField] private UI_StadiumMenuTeamSheet _teamDisplay;
    [SerializeField] private StadiumTeamDB _teamDB;
    [SerializeField] private Transform _teamListContainer;
    [SerializeField] private GameObject _teamSelectSlotPrefab;
    [SerializeField] private GameObject _teamConfirmationMenu;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private Button _inspectButton;
    [SerializeField] private Button _backButton;
    private List<StadiumTeamSelectButton> _teamSelections;
    private Button _lastTeamButton;
    private bool _initialized;
    private Button _initialButton;
    private InternalState _state;

    public StadiumTeam ChosenTeam { get; private set; }
    public Action<StadiumTeam> OnTeamSlotHighlighted;
    public Action<StadiumTeam> OnTeamSlotSubmitted;
    public Action OnConfirmTeamSubmitted;
    public Action OnInspectTeamSubmitted;
    public Action OnBackOrCancelSubmitted;
    public Action OnCancelTeamSelection;

    private void OnEnable()
    {
        OnTeamSlotHighlighted += DisplayHighlightedTeamSlot;
        _mainMenu.OnTeamSelectStateEnded += ExitTeamSelect;
        _state = InternalState.Base;

        if( !_initialized )
        {
            _teamSelections = new();

            for( int i = 0; i < _teamDB.StadiumTeams.Count; i++ )
            {
                var team = _teamDB.StadiumTeams[i];
                var obj = Instantiate( _teamSelectSlotPrefab, Vector3.zero, Quaternion.identity, parent: _teamListContainer );
                obj.SetActive( false );

                if( obj.TryGetComponent<StadiumTeamSelectButton>( out var slot ) )
                {
                    slot.Setup( team, this );
                    obj.SetActive( true );
                    _teamSelections.Add( slot );
                }
                else
                    Debug.LogError( $"Instaniated prefab did not contain StadiumTeamSelectslot! Slot not initialized!" );
            }

            _initialized = true;
        }

        _lastTeamButton = _teamSelections[0].ThisButton;
        _initialButton = _lastTeamButton;
        DisplayInitialTeam();
    }

    private void OnDisable()
    {
        OnTeamSlotHighlighted -= DisplayHighlightedTeamSlot;
        _mainMenu.OnTeamSelectStateEnded -= ExitTeamSelect;
        _state = InternalState.Base;
    }

    private async void DisplayInitialTeam()
    {
        await Awaitable.NextFrameAsync();
        _initialButton.Select();
    }

    private async void DisplayHighlightedTeamSlot( StadiumTeam card )
    {
        await _teamDisplay.UpdateDisplayedTeam( card );
    }

    public async void EnterTeamSelect( Action<StadiumTeam> teamSelectCallback )
    {
        bool selectingTeam = true;
        //--This is where the free battle callback needs to get fed to!
        _state = InternalState.Base;
        //--confirm, inspect, back buttons pop up here
        //--initial button should be confirm
        //--we should begin managing a small internal state
        //--buttons need to have their appropriate identity

        StadiumTeam teamInSelection = null;

        void OpenConfirmationMenu( StadiumTeam team )
        {
            teamInSelection = team;
            SetLastTeamButton( team );
            EnterConfirmationMenu();
        }

        void ConfirmTeamSubmitted()
        {
            teamSelectCallback?.Invoke( teamInSelection );
            selectingTeam = false;
            ExitConfirmationMenu();
        }

        void InspectTeam()
        {
            //--begin inspection state
            //--this should allow navigation of team display slots
            //--selecting one should blow it up to center screen
            //--and then from there scrolling up/down should move to the next one left -> right 
            //--going back should return to slot navigation, not team select navigation

            // teamInSelection = team;
            // SetLastTeamButton( team );
        }

        void Back()
        {
            ExitConfirmationMenu();
        }

        void Cancel( InputAction.CallbackContext context )
        {
            ExitConfirmationMenu();
        }

        void CancelTeamSelect()
        {
            teamSelectCallback?.Invoke( null );
            selectingTeam = false;
        }

        OnTeamSlotSubmitted += OpenConfirmationMenu;
        OnConfirmTeamSubmitted += ConfirmTeamSubmitted;
        OnInspectTeamSubmitted += InspectTeam;
        OnBackOrCancelSubmitted += Back;
        GlobalReferences.Instance.PlayerInput.UI.Cancel.performed += Cancel;
        OnCancelTeamSelection += CancelTeamSelect;

        while( selectingTeam )
            await Awaitable.NextFrameAsync();

        OnTeamSlotSubmitted -= OpenConfirmationMenu;
        OnConfirmTeamSubmitted -= ConfirmTeamSubmitted;
        OnInspectTeamSubmitted -= InspectTeam;
        OnBackOrCancelSubmitted -= Back;
        GlobalReferences.Instance.PlayerInput.UI.Cancel.performed -= Cancel;
        OnCancelTeamSelection -= CancelTeamSelect;

        await Awaitable.NextFrameAsync();

        _mainMenu.OnTeamSelectStateEnded?.Invoke();
    }

    private void ExitTeamSelect()
    {
        gameObject.SetActive( false );
    }

    private void SetLastTeamButton( StadiumTeam team )
    {
        for( int i = 0; i < _teamSelections.Count; i++ )
        {
            if( _teamSelections[i].Team == team )
            {
                _lastTeamButton = _teamSelections[i].ThisButton;
                break;
            }
        }
    }

    private void SetTeamSelectionsInteractable( bool value )
    {
        for( int i = 0; i < _teamSelections.Count; i++ )
            _teamSelections[i].ThisButton.interactable = value;
    }

    private async void EnterConfirmationMenu()
    {
        _state = InternalState.ConfirmSelection;
        SetTeamSelectionsInteractable( false );

        _teamConfirmationMenu.SetActive( true );

        await Awaitable.EndOfFrameAsync();

        _confirmButton.Select();
    }

    private async void ExitConfirmationMenu()
    {
        _state = InternalState.Base;
        _teamConfirmationMenu.SetActive( false );

        await Awaitable.EndOfFrameAsync();

        SetTeamSelectionsInteractable( true );

        await Awaitable.EndOfFrameAsync();

        _lastTeamButton.Select();
    }
}
