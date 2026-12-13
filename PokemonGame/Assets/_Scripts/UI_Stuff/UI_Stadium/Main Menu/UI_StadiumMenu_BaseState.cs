using NoxNoctisDev.StateMachine;
using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections;

public class UI_StadiumMenu_BaseState : State<UI_StadiumMainMenu>
{
    private UI_StadiumMainMenu _mainMenu;

    [SerializeField] private Button _gymLeaderCastleButton, _worldTournamentButton, _storageButton, _teamBuilderButton, _freeBattleButton, _titleScreenButton;
    private Button _initialButton;
    private Button _lastButton;
    public Button[] Buttons { get; private set; }

    public override void EnterState( UI_StadiumMainMenu owner )
    {
        _mainMenu = owner;
        _mainMenu.OnMainMenuButtonPressed += SetMemoryButton;

        Buttons = new Button[]{ _gymLeaderCastleButton, _worldTournamentButton, _storageButton, _teamBuilderButton, _freeBattleButton, _titleScreenButton };

        for( int i = 0; i < Buttons.Length; i++ )
        {
            if( Buttons[i].TryGetComponent<StadiumMainMenuButton>( out var b ) )
                b.Setup( _mainMenu );
            else
                Debug.LogError( $"Button missing Stadium Main Menu Class!" );
        }

        _initialButton = _worldTournamentButton;
        SetInitialButton();
    }

    public override void PauseState()
    {
        _mainMenu.OnMainMenuButtonPressed -= SetMemoryButton;

        for( int i = 0; i < Buttons.Length; i++ )
            Buttons[i].interactable = false;
    }

    public override void ResumeState()
    {
        _mainMenu.PokemonStorage.RequestUnloadStorage();
        _mainMenu.TrainerCardDatabase.RequestUnloadTrainerCardDB();
        
        _mainMenu.OnMainMenuButtonPressed += SetMemoryButton;

        for( int i = 0; i < Buttons.Length; i++ )
            Buttons[i].interactable = true;

        SelectMemoryButton();
    }

    public override void ExitState()
    {
        _mainMenu.OnMainMenuButtonPressed -= SetMemoryButton;
        _mainMenu.Clear();
    }

    private void SetInitialButton()
    {
        if( _lastButton != null )
            SelectMemoryButton();
        else
        {
            SetMemoryButton( _initialButton );
            SelectMemoryButton();
        }
    }

    public void SetMemoryButton( Button button )
    {
        _lastButton = button;
    }

    private void SelectMemoryButton()
    {
        _lastButton.Select();
    }

    public void ClearMemoryButton()
    {
        _lastButton = null;
        _initialButton.Select();
    }
}
