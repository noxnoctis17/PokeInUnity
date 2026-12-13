using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using NoxNoctisDev.StateMachine;

public class UI_StadiumTeamBuilderMain : State<UI_StadiumMainMenu>
{
    public UI_StadiumMainMenu MainMenu { get; private set; }
    private StadiumStorage _pokemonStorage;
    private StadiumTrainerCardDB _trainerCardDB;

    [Header("Sub Menus" )]
    [SerializeField] private UI_StadiumTrainAPokemon _trainAPokemon;
    [SerializeField] private UI_StadiumTrainerCardEditor _trainerCardEditor;

    [Header( "Buttons" )]
    [SerializeField] private Button_TeamBuilder _trainAPokemonButton;
    [SerializeField] private Button_TeamBuilder _createATeamButton;
    [SerializeField] private Button_TeamBuilder _editATeamButton;
    [SerializeField] private Button_TeamBuilder _backButton;
    private Button_TeamBuilder[] _mainButtons;
    private Selectable _initialButton;
    private Selectable _lastbutton;
    public StadiumStorage Storage => _pokemonStorage;

    public override async void EnterState( UI_StadiumMainMenu mainMenu )
    {
        MainMenu = mainMenu;
        _pokemonStorage = MainMenu.PokemonStorage;
        _trainerCardDB = MainMenu.TrainerCardDatabase;

        _trainerCardDB.RequestLoadTrainerCardDB();

        _mainButtons = new Button_TeamBuilder[]{ _trainAPokemonButton, _createATeamButton, _editATeamButton, _backButton };

        for( int i = 0; i < _mainButtons.Length; i++ )
            _mainButtons[i].Setup( this );

        _trainAPokemon.gameObject.SetActive( false );

        _initialButton = _trainAPokemonButton.ThisButton;
        _lastbutton = _initialButton;

        SetButtonsInteractable( true );

        await MainMenu.RequestFadeToBlack();

        gameObject.SetActive( true );
        _initialButton.Select();

        await MainMenu.RequestFadeFromBlack();
    }

    private void Pause()
    {
        SetButtonsInteractable( false );
    }

    public void Resume()
    {
        SetButtonsInteractable( true );
        _lastbutton.Select();
    }

    public override void ExitState()
    {
        gameObject.SetActive( false );
    }

    public void OnBack()
    {
        MainMenu.PopState();
    }

    public void TrainAPokemonButton()
    {
        _lastbutton = _trainAPokemonButton.ThisButton;
        Pause();

        _trainAPokemon.Enter( MainMenu, Resume );
    }

    public void CreateATeamButton()
    {
        _lastbutton = _createATeamButton.ThisButton;
        Pause();

        StadiumTrainerCard newCard = new();
        _trainerCardEditor.Enter( MainMenu, newCard, Resume, true );
    }

    public async void EditATeamButton()
    {
        _lastbutton = _editATeamButton.ThisButton;
        Pause();

        bool selectionComplete = false;
        StadiumTrainerCard selectedCard = null;

        void Completed( StadiumTrainerCard card )
        {
            selectedCard = card;
            selectionComplete = true;
        }

        MainMenu.BeginTeamSelectState( Completed );

        await ExtensionMethods.WaitUntil( () => selectionComplete );

        if( selectedCard != null )
            _trainerCardEditor.Enter( MainMenu, selectedCard, Resume, false );
        else
            Resume();
    }

    private void SetButtonsInteractable( bool value )
    {
        for( int i = 0; i < _mainButtons.Length; i++ )
            _mainButtons[i].SetInteractable( value );
    }
}
