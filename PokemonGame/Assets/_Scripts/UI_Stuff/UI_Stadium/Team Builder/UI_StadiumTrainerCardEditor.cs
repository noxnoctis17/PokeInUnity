using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using TMPro;
using System.Linq;

public enum TrainerCardEditorState { Base, SpriteState, TrainerNameState, TrainerClassState, TrainerSpritesState, TeamNameState, BattleThemeState, EditTeamState, Paused }
public class UI_StadiumTrainerCardEditor : MonoBehaviour
{
    public UI_StadiumMainMenu MainMenu { get; private set; }
    private TrainerCardChanges _trainerCardChanges;
    private StadiumTrainerCard _currentCardInEditor;
    // private TrainerCardEditorState _state;

    [Header( "UI Elements" )]
    [SerializeField] private TrainerSpritesSO _defaultTrainerAppearance;
    [SerializeField] private TextMeshProUGUI _trainerName;
    [SerializeField] private TextMeshProUGUI _trainerClass;
    [SerializeField] private TextMeshProUGUI _trainerCharacter;
    [SerializeField] private TextMeshProUGUI _teamName;
    [SerializeField] private TextMeshProUGUI _battleTheme;
    [SerializeField] private Color _dialogueBaseColor;
    [SerializeField] private Color _dialogueTrimColor;
    [SerializeField] private List<Image> _teamPortraits;

    [Header( "Buttons" )]
    [SerializeField] private List<Button_Basic> _buttons;

    [Header( "States" )]
    [SerializeField] private UI_StadiumTrainerCard_TrainerNameState _trainerNameState;
    [SerializeField] private UI_StadiumTrainerCard_TrainerClassState _trainerClassState;
    [SerializeField] private UI_StadiumTrainerCard_TrainerSpritesState _trainerSpritesState;
    [SerializeField] private UI_StadiumTrainerCard_TeamNameState _teamNameState;
    [SerializeField] private UI_StadiumTrainerCard_BattleThemeState _battleThemeState;
    [SerializeField] private UI_StadiumTrainerCard_EditTeamState _editTeamState;

    private Selectable _lastButton;
    private Action OnExit;
    private bool _isNewCard;

    public void Enter( UI_StadiumMainMenu mainMenu, StadiumTrainerCard currentCard, Action onExit, bool isNewCard )
    {
        OnExit = onExit;
        MainMenu = mainMenu;
        _isNewCard = isNewCard;

        gameObject.SetActive( false );

        _trainerCardChanges = new();

        if( !_isNewCard )
        {
            _currentCardInEditor = currentCard;
            _trainerCardChanges.PopulateFromExistingCard( _currentCardInEditor );
        }
        else
        {
            _currentCardInEditor = new();
            _trainerCardChanges.MakeFreshCard( _defaultTrainerAppearance );
        }

        UpdateAll();

        EnterBaseState();

        gameObject.SetActive( true );
        _lastButton = _buttons[0].ThisButton;
        _lastButton.Select();
    }

    public void Exit()
    {
        _trainerCardChanges = default;
        OnExit?.Invoke();
        gameObject.SetActive( false );
    }

    public void ConfirmTeamChanges()
    {
        if( _trainerCardChanges.Team.Count < 4 )
        {
            DialogueManager.Instance.PlaySystemMessage( $"All teams must consist of at least 4 Pokemon! Please add {4 - _trainerCardChanges.Team.Count} more!" );
            return;
        }

        _currentCardInEditor.ApplyTrainerCardChanges( _trainerCardChanges );

        if( _isNewCard )
        {
            DialogueManager.Instance.PlaySystemMessage( $"Adding new Trainer Card!", true );
            MainMenu.TrainerCardDatabase.AddCardToDatabase( _currentCardInEditor );
        }
        else
        {
            DialogueManager.Instance.PlaySystemMessage( $"Trainer Card updated!", true );
            MainMenu.TrainerCardDatabase.UpdateTrainerCardInDatabase( _currentCardInEditor );
        }
    }

    public void OnBack()
    {
        EnterBaseState();
        Exit();
    }

    private void UpdateAll()
    {
        UpdateTrainerName();
        UpdateTrainerClass();
        UpdateTrainerCharacter();
        UpdateTeamName();
        UpdateBattleTheme();
        UpdateTeam();
    }

    private void UpdateTrainerName()
    {
        _trainerName.text = _trainerCardChanges.TrainerName;
    }

    private void UpdateTrainerClass()
    {
        _trainerClass.text = ExtensionMethods.Nicify( _trainerCardChanges.TrainerClass.ToString() );
    }

    private void UpdateTrainerCharacter()
    {
        _trainerCharacter.text = _trainerCardChanges.TrainerAppearance.CharacterName;
    }

    private void UpdateTeamName()
    {
        _teamName.text = _trainerCardChanges.TeamName;
    }

    private void UpdateBattleTheme()
    {
        _battleTheme.text = ExtensionMethods.Nicify( _trainerCardChanges.BattleTheme.ToString() );
    }

    private void UpdateTeam()
    {
        for( int i = 0; i < _teamPortraits.Count; i++ )
        {
            if( i < _trainerCardChanges.Team.Count )
            {
                _teamPortraits[i].sprite = _trainerCardChanges.Team[i].PokeSO.Portrait_Normal;
                _teamPortraits[i].gameObject.SetActive( true );
            }
            else
            {
                _teamPortraits[i].gameObject.SetActive( false );
                _teamPortraits[i].sprite = null;
            }
        }
    }

    public void ExitCurrentState()
    {
        EnterBaseState();
    }

    public void EnterBaseState()
    {
        // _state = TrainerCardEditorState.Base;
        SetAllButtonsInteractable( true );

        if( _lastButton == null )
            _lastButton = _buttons[0].ThisButton;

        _lastButton.Select();
    }

    public void EnterPausedState()
    {
        // _state = TrainerCardEditorState.Paused;
        SetAllButtonsInteractable( false );
    }

    public async void EnterTrainerNameState()
    {
        // _state = TrainerCardEditorState.TrainerNameState;
        bool editingComplete = false;

        void Completed( bool confirmed, string name )
        {
            if( confirmed && !string.IsNullOrEmpty( name ) )
            {
                _trainerCardChanges.TrainerName = name;
                UpdateTrainerName();
            }

            editingComplete = true;
        }

        SetAllButtonsInteractable( false );
        _trainerNameState.Enter( this, _trainerCardChanges, Completed );

        await ExtensionMethods.WaitUntil( () => editingComplete );
        await Awaitable.NextFrameAsync();
    }

    public async void EnterTrainerClassState()
    {
        // _state = TrainerCardEditorState.TrainerClassState;
        bool editingComplete = false;

        void Completed( bool confirmed, TrainerClasses trainerClass )
        {
            if( confirmed && trainerClass != TrainerClasses.None )
            {
                _trainerCardChanges.TrainerClass = trainerClass;
                UpdateTrainerClass();
            }

            editingComplete = true;
        }

        SetAllButtonsInteractable( false );
        _trainerClassState.Enter( this, _trainerCardChanges, Completed );

        await ExtensionMethods.WaitUntil( () => editingComplete );
        await Awaitable.NextFrameAsync();
    }

    public async void EnterTrainerSpritesState()
    {
        // _state = TrainerCardEditorState.TrainerSpritesState;
        bool editingComplete = false;

        void Completed( bool confirmed, TrainerSpritesSO trainerSprites )
        {
            if( confirmed && trainerSprites != null )
            {
                _trainerCardChanges.TrainerAppearance = trainerSprites;
                UpdateTrainerCharacter();
            }

            editingComplete = true;
        }

        SetAllButtonsInteractable( false );
        _trainerSpritesState.Enter( this, _trainerCardChanges, Completed );

        await ExtensionMethods.WaitUntil( () => editingComplete );
        await Awaitable.NextFrameAsync();
    }

    public async void EnterTeamNameState()
    {
        // _state = TrainerCardEditorState.TeamNameState;
        bool editingComplete = false;

        void Completed( bool confirmed, string teamName )
        {
            if( confirmed && !string.IsNullOrEmpty( teamName ) )
            {
                _trainerCardChanges.TeamName = teamName;
                UpdateTeamName();
            }

            editingComplete = true;
        }

        SetAllButtonsInteractable( false );
        _teamNameState.Enter( this, _trainerCardChanges, Completed );

        await ExtensionMethods.WaitUntil( () => editingComplete );
        await Awaitable.NextFrameAsync();
    }

    public async void EnterBattleThemeState()
    {
        // _state = TrainerCardEditorState.BattleThemeState;
        bool editingComplete = false;

        void Completed( bool confirmed, MusicTheme battleTheme )
        {
            if( confirmed && battleTheme != MusicTheme.None )
            {
                _trainerCardChanges.BattleTheme = battleTheme;
                UpdateBattleTheme();
            }

            editingComplete = true;
        }

        SetAllButtonsInteractable( false );
        _battleThemeState.Enter( this, _trainerCardChanges, Completed );

        await ExtensionMethods.WaitUntil( () => editingComplete );
        await Awaitable.NextFrameAsync();
    }

    public async void EnterEditTeamState()
    {
        // _state = TrainerCardEditorState.EditTeamState;
        bool editingComplete = false;

        void Completed( bool confirmed, List<TrainerPokemon> newTeam )
        {
            if( confirmed && newTeam?.Count > 0 )
            {
                _trainerCardChanges.Team.Clear();

                for( int i = 0; i < newTeam.Count; i++ )
                {
                    TrainerPokemon copyMon = new( newTeam[i] );
                    _trainerCardChanges.Team.Add( copyMon ); 
                }

                UpdateTeam();
            }

            editingComplete = true;
        }

        SetAllButtonsInteractable( false );
        _editTeamState.Enter( this, _trainerCardChanges, Completed );

        await ExtensionMethods.WaitUntil( () => editingComplete );
        await Awaitable.NextFrameAsync();
    }

    private void SetAllButtonsInteractable( bool value )
    {
        for( int i = 0; i < _buttons.Count; i++ )
            _buttons[i].SetInteractable( value );
    }
}

public struct TrainerCardChanges
{
    public TrainerSpritesSO TrainerAppearance;
    public List<TrainerPokemon> Team;
    public string TrainerName;
    public string TeamName;
    public TrainerClasses TrainerClass;
    public DialogueColorSO DialogueColors;
    public MusicTheme BattleTheme;

    public void MakeFreshCard( TrainerSpritesSO defaultSprites )
    {
        TrainerAppearance = defaultSprites;
        Team = new();
        TrainerName = "Catch";
        TeamName = "New Team";
        TrainerClass = TrainerClasses.Trainer;
        BattleTheme = MusicTheme.Gen3_TrainerTheme;
    }

    public void PopulateFromExistingCard( StadiumTrainerCard card )
    {
        TrainerAppearance = card.TrainerAppearance;
        Team = card.Team.ToList();
        TrainerName = card.TrainerName;
        TeamName = card.TeamName;
        TrainerClass = card.TrainerClass;
        DialogueColors = card.DialogueColors;
        BattleTheme = card.BattleTheme;
    }
}
