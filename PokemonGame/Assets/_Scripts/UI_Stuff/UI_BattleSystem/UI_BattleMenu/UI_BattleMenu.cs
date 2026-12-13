using UnityEngine;
using UnityEngine.UI;
using NoxNoctisDev.StateMachine;
using System;
using System.Collections.Generic;

[RequireComponent(typeof(BattleUIActions))]
public class UI_BattleMenu : State<MenuManager>
{
    public MenuManager MenuManager { get; private set; }
    [SerializeField] private BattleSystem _battleSystem;
    [SerializeField] private BattleUIActions _battleUIActions;
    [SerializeField] private List<Button_BattleMenu> _buttons;

    [Header( "Internal States" )]
    [SerializeField] private BattleMenu_BaseState _baseState;
    [SerializeField] private BattleMenu_PausedState _pausedState;
    [SerializeField] private BattleMenu_TargetSelectState _targetSelectState;

    [Header( "Sub Menus" )]
    [SerializeField] private UI_FightMenu _fightMenu;
    [SerializeField] private UI_PokemonScreen _pokemonScreen;
    [SerializeField] private UI_BagScreen _bagScreen;
    [SerializeField] private UI_RunMenu _runMenu;
    public Button_BattleMenu LastButton { get; private set; }
    public BattleSystem BattleSystem => _battleSystem;
    public State<UI_BattleMenu> BaseState => _baseState;
    public State<UI_BattleMenu> PausedState => _pausedState;
    public State<UI_BattleMenu> TargetSelectState => _targetSelectState;
    public UI_FightMenu FightMenu => _fightMenu;
    public UI_PokemonScreen PokemonScreen => _pokemonScreen;
    public UI_BagScreen BagScreen => _bagScreen;
    public UI_RunMenu RunMenu => _runMenu;
    public BattleUIActions BUIActions => _battleUIActions;
    public StateStackMachine<UI_BattleMenu> InternalStates { get; private set; }
    public PlayerInput PlayerInput => GlobalReferences.Instance.PlayerInput;
    public Action OnPauseState;
    public Action OnUnpauseState;
    public BattleUnit Attacker { get; private set; }
    public Move ChosenMove { get; private set; }

    public void InitializeSubMenus()
    {
        _pokemonScreen.ConfigureOperatingState( PartyScreenConfiguration.Battle );
        _bagScreen.ConfigureOperatingState( BagScreenConfiguration.Battle );
    }

    public override void EnterState( MenuManager menuManager )
    {
        MenuManager = menuManager;

        InitializeSubMenus();

        //--Events
        BattleSystem.OnBattleEnded += Close;

        OnPauseState    += PauseMenu;
        OnUnpauseState  += UnpauseMenu;
        // GameEvents.OnDialogueStateEntered += PauseMenu;
        // GameEvents.OnDialogueStateExited  += UnpauseMenu;

        //--State Machine
        InternalStates = new StateStackMachine<UI_BattleMenu>( this );

        //--Display Menu
        gameObject.SetActive( true );

        //--Select Initial Button
        SetLastButton( _buttons[0] );
        PushInternalState( _baseState ); //--initial/last button gets selected in here
    }

    public override void ResumeState()
    {
        OnPauseState    += PauseMenu;
        OnUnpauseState  += UnpauseMenu;
        // GameEvents.OnDialogueStateEntered += PauseMenu;
        // GameEvents.OnDialogueStateExited  += UnpauseMenu;

        LastButton.Select();
    }

    public override void PauseState()
    {
        OnPauseState    -= PauseMenu;
        OnUnpauseState  -= UnpauseMenu;
        // GameEvents.OnDialogueStateEntered -= PauseMenu;
        // GameEvents.OnDialogueStateExited  -= UnpauseMenu;
    }

    public override void ExitState()
    {
        //--Events
        BattleSystem.OnBattleEnded -= Close;

        OnPauseState    -= PauseMenu;
        OnUnpauseState  -= UnpauseMenu;
        // GameEvents.OnDialogueStateEntered -= PauseMenu;
        // GameEvents.OnDialogueStateExited  -= UnpauseMenu;

        //--State Machine
        InternalStates.ClearStack();
        InternalStates = null;

        //--Controls
        GlobalReferences.Instance.ControlSchemeManager.DisableBattleControls();
        GlobalReferences.Instance.ControlSchemeManager.EnableCharacterControls();
    }

    public void OpenPartyScreen()
    {
        MenuManager.Push( _pokemonScreen );
    }

    public void PushMenuState( State<MenuManager> state )
    {
        PushInternalState( _pausedState );
        MenuManager.Push( state );
    }

    public void PopMenuState()
    {
        if( MenuManager.CurrentState != this && InternalStates.CurrentState != _baseState )
        {
            PopInternalState();
        }

        MenuManager.Pop();
    }

    private void PushInternalState( State<UI_BattleMenu> state )
    {
        InternalStates.Push( state );
    }

    public void PopInternalState()
    {
        InternalStates.Pop();
    }

    public void SetLastButton( Button_BattleMenu button )
    {
        LastButton = button;
    }

    private void PauseMenu()
    {
        if( InternalStates.CurrentState != _pausedState )
            InternalStates.Push( _pausedState );
    }

    private void UnpauseMenu()
    {
        if( InternalStates.CurrentState == _pausedState )
            InternalStates.Pop();
    }

    private void Close()
    {
        MenuManager.Pop();
    }

    public void EnableMenuButtons()
    {
        for( int i = 0; i < _buttons.Count; i++ )
            _buttons[i].SetInteractable( true );
    }
    
    public void DisableMenuButtons()
    {
        for( int i = 0; i < _buttons.Count; i++ )
            _buttons[i].SetInteractable( false );
    }

    public void HandleMoveTargetSelection( BattleUnit attacker, Move move )
    {
        Attacker = attacker;
        ChosenMove = move;
        PushInternalState( _targetSelectState );
    }

#if UNITY_EDITOR
    private void OnGUI()
    {
        if( !StateMachineDisplays.Show_PlayerBattleMenuStateStack )
            return; 

        var style = new GUIStyle();
        style.font = Resources.Load<Font>( "Fonts/Gotham Bold Outlined" );
        style.fontSize = 30;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;
        style.richText = true;

        GUILayout.BeginArea( new Rect( 250, 0, 600, 500 ) );
        GUILayout.Label( "Menu Manager State Stack", style );

        foreach( var state in InternalStates.StateStack )
        {
            GUILayout.Label( state.GetType().ToString(), style );
        }

        GUILayout.EndArea();
    }
#endif

}
