using System;
using System.Collections.Generic;
using NoxNoctisDev.StateMachine;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum StorageMenuState { Base, Move, SelectionBox, GroupMove, Edit, Summary, SelectForTeam, SwapForTeam, Release }
public class UI_StadiumStorage : State<UI_StadiumMainMenu>
{
    public UI_StadiumMainMenu MainMenu { get; private set; }
    public StorageMenuState MenuState { get; private set; }

    [Header( "Storage Visuals" )]
    [SerializeField] private UI_StadiumStorage_ContextMenu _contextMenu;
    [SerializeField] private List<Button_StadiumStorageSlot> _slotButtons;
    [SerializeField] private List<Button_Basic> _menuButtons;
    [SerializeField] private TextMeshProUGUI _currentBoxNumberText;
    [SerializeField] private Image _currentPokemonSprite;
    [SerializeField] private TextMeshProUGUI _currentPokemonName;
    [SerializeField] private TextMeshProUGUI _currentPokemonLevel;
    [SerializeField] private Image _currentPokemonType1;
    [SerializeField] private Image _currentPokemonType2;
    [SerializeField] private Image _currentPokemonGender;
    [SerializeField] private Image _currentPokemonBall;
    [SerializeField] private UI_SimpleMoveDisplay[] _currentMoves;

    [Header( "Storage States" )]
    [SerializeField] private UI_StadiumStorage_MoveState _moveState;
    [SerializeField] private UI_StadiumStorage_ReleaseState _releaseState;
    [SerializeField] private UI_StadiumStorage_SelectForTeamState _selectForTeamState;

    [Header( "Back Button" )]
    [SerializeField] private Button_Basic _backButton;

    private Color _transparent = new( 1f, 1f, 1f, 0f );
    private Color _opaque = new( 1f, 1f, 1f, 1f );
    private StorageBox _currentBox;
    public StadiumStorage Storage { get; private set; }
    public UI_StadiumStorage_ContextMenu ContextMenu => _contextMenu;
    public List<Button_StadiumStorageSlot> SlotButtons => _slotButtons;
    public UI_StadiumStorage_MoveState MoveState => _moveState;
    public UI_StadiumStorage_SelectForTeamState SelectForTeamState => _selectForTeamState;
    public Selectable LastButton { get; private set; }
    public event Action OnStorageExited;
    public event Action OnSelectForTeamStateEntered;
    public event Action OnSelectForTeamStateExited;
    
    public override async void EnterState( UI_StadiumMainMenu mainMenu )
    {
        gameObject.SetActive( false );
        MainMenu = mainMenu;
        Storage = MainMenu.PokemonStorage;

        MenuState = StorageMenuState.Base;

        Initialize();
        UpdateBoxDisplay();

        await MainMenu.RequestFadeToBlack();

        gameObject.SetActive( true );

        LastButton = _slotButtons[0].ThisButton;
        LastButton.Select();

        await MainMenu.RequestFadeFromBlack();
    }

    public override void PauseState()
    {
        TempLeaveStorageMenu();
    }

    public override void ResumeState()
    {
        ReturnToStorageMenu();
    }

    public override void ExitState()
    {
        for( int b = 0; b < Storage.Boxes.Count; b++ )
        {
            var box = Storage.Boxes[b];
            for( int s = 0; s < box.Slots.Length; s++ )
            {
                box.Slots[s].OnSlotUpdated -= UpdateSlot;
            }
        }

        for( int i = 0; i < _slotButtons.Count; i++ )
            _slotButtons[i].OnSlotSelected -= UpdateCurrentPokemonDisplay;

        // Storage.RequestUnloadStorage();

        OnStorageExited?.Invoke();
        gameObject.SetActive( false );
    }

    private void Initialize()
    {
        Storage.RequestLoadStorage();
        Storage.InitializeBoxes();

        for( int b = 0; b < Storage.Boxes.Count; b++ )
        {
            var box = Storage.Boxes[b];
            for( int s = 0; s < box.Slots.Length; s++ )
            {
                box.Slots[s].OnSlotUpdated += UpdateSlot;
            }
        }

        for( int i = 0; i < _slotButtons.Count; i++ )
        {
            _slotButtons[i].Setup( this );
            _slotButtons[i].OnSlotSelected += UpdateCurrentPokemonDisplay;
        }

        _currentBox = Storage.Boxes[0];
    }

    private void UpdateSlot( StorageSlot slot )
    {
        //--update slot reference? or remove slot reference entirely from button, that may be better
        //--then have button simply find its associated slot by slot number!
        if( slot.ParentBox.BoxNumber != _currentBox.BoxNumber )
            return;

        //--update slot visuals
        int i = slot.SlotNumber;
        _slotButtons[i].UpdateButton( slot );
    }

    private void UpdateBoxDisplay()
    {
        _currentBoxNumberText.text = $"Box {_currentBox.BoxNumber + 1}";

        for( int s = 0; s < _currentBox.Slots.Length; s++ )
        {
            var slot = _currentBox.Slots[s];
            _slotButtons[s].UpdateButton( slot );
        }

        UpdateCurrentPokemonDisplay( GetFirstOccupiedSlotInBox( _currentBox ) );
    }

    private void UpdateCurrentPokemonDisplay( Button_StadiumStorageSlot slotButton )
    {
        var id = slotButton.AssignedSlot.CurrentPokemonID;

        if( id != StorageSlot.NO_POKEMON )
        {
            TrainerPokemon pokemon = Storage.GetPokemonByID( id );
            _currentPokemonSprite.sprite = pokemon.PokeSO.IdleDownSprites[0];
            _currentPokemonSprite.color = _opaque;

            _currentPokemonName.text = pokemon.NickName;
            _currentPokemonLevel.text = $"{pokemon.Level}";

            _currentPokemonType1.sprite = CommonIconAtlas.TypeIcons[pokemon.PokeSO.Type1];
            _currentPokemonType1.color = _opaque;

            if( pokemon.PokeSO.Type2 != PokemonType.None && pokemon.PokeSO.Type2 != pokemon.PokeSO.Type1 )
            {
                _currentPokemonType2.sprite = CommonIconAtlas.TypeIcons[pokemon.PokeSO.Type2];
                _currentPokemonType2.color = _opaque;
            }
            else
            {
                _currentPokemonType2.color = _transparent;
                _currentPokemonType2.sprite = null;
            }

            _currentPokemonGender.sprite = CommonIconAtlas.GenderIcons[pokemon.Gender];
            _currentPokemonGender.color = _opaque;

            _currentPokemonBall.sprite = PokeBallIconAtlas.PokeBallIcons[pokemon.Ball];
            _currentPokemonBall.color = _opaque;

            //--Moves
            for( int i = 0; i < _currentMoves.Length; i++ )
            {
                if( i < pokemon.Moves.Count )
                    _currentMoves[i].UpdateDisplay( pokemon.Moves[i] );
                else
                    _currentMoves[i].UpdateDisplay( null );
            }
        }
        else
        {
            _currentPokemonSprite.color = _transparent;
            _currentPokemonSprite.sprite = null;

            _currentPokemonName.text = "-";
            _currentPokemonLevel.text = $"-";

            _currentPokemonType1.color = _transparent;
            _currentPokemonType1.sprite = null;

            _currentPokemonType2.color = _transparent;
            _currentPokemonType2.sprite = null;

            _currentPokemonGender.color = _transparent;
            _currentPokemonGender.sprite = null;

            _currentPokemonBall.color = _transparent;
            _currentPokemonBall.sprite = null;

            for( int i = 0; i < _currentMoves.Length; i++ )
                _currentMoves[i].UpdateDisplay( null );
        }
    }

    public void UpdateCurrentPokemonDisplay( Button_StadiumStorage_TeamSelectSlot teamSlot )
    {
        var pokemon = teamSlot.PokemonInSlot;

        if( pokemon != null )
        {
            _currentPokemonSprite.sprite = pokemon.PokeSO.IdleDownSprites[0];
            _currentPokemonSprite.color = _opaque;

            _currentPokemonName.text = pokemon.NickName;
            _currentPokemonLevel.text = $"{pokemon.Level}";

            _currentPokemonType1.sprite = CommonIconAtlas.TypeIcons[pokemon.PokeSO.Type1];
            _currentPokemonType1.color = _opaque;

            if( pokemon.PokeSO.Type2 != PokemonType.None && pokemon.PokeSO.Type2 != pokemon.PokeSO.Type1 )
            {
                _currentPokemonType2.sprite = CommonIconAtlas.TypeIcons[pokemon.PokeSO.Type2];
                _currentPokemonType2.color = _opaque;
            }
            else
            {
                _currentPokemonType2.color = _transparent;
                _currentPokemonType2.sprite = null;
            }

            _currentPokemonGender.sprite = CommonIconAtlas.GenderIcons[pokemon.Gender];
            _currentPokemonGender.color = _opaque;

            _currentPokemonBall.sprite = PokeBallIconAtlas.PokeBallIcons[pokemon.Ball];
            _currentPokemonBall.color = _opaque;

            //--Moves
            for( int i = 0; i < _currentMoves.Length; i++ )
            {
                if( i < pokemon.Moves.Count )
                    _currentMoves[i].UpdateDisplay( pokemon.Moves[i] );
                else
                    _currentMoves[i].UpdateDisplay( null );
            }
        }
        else
        {
            _currentPokemonSprite.color = _transparent;
            _currentPokemonSprite.sprite = null;

            _currentPokemonName.text = "-";
            _currentPokemonLevel.text = $"-";

            _currentPokemonType1.color = _transparent;
            _currentPokemonType1.sprite = null;

            _currentPokemonType2.color = _transparent;
            _currentPokemonType2.sprite = null;

            _currentPokemonGender.color = _transparent;
            _currentPokemonGender.sprite = null;

            _currentPokemonBall.color = _transparent;
            _currentPokemonBall.sprite = null;

            for( int i = 0; i < _currentMoves.Length; i++ )
                _currentMoves[i].UpdateDisplay( null );
        }
    }

    private Button_StadiumStorageSlot GetFirstOccupiedSlotInBox( StorageBox box )
    {
        for( int i = 0; i < box.Slots.Length; i++ )
        {
            if( box.Slots[i].CurrentPokemonID != StorageSlot.NO_POKEMON )
                return _slotButtons[i];
            else
                continue;
        }

        return _slotButtons[0];
    }

    public void NavigateBoxesUp()
    {
        int boxNumber = _currentBox.BoxNumber;
        
        if( boxNumber < Storage.Boxes.Count - 1 )
            _currentBox = Storage.Boxes[boxNumber + 1];
        else
            _currentBox = Storage.Boxes[0];

        UpdateBoxDisplay();
    }

    public void NavigateBoxesDown()
    {
        int boxNumber = _currentBox.BoxNumber;
        
        if( boxNumber == 0 )
            _currentBox = Storage.Boxes[^1];
        else
            _currentBox = Storage.Boxes[boxNumber - 1];

        UpdateBoxDisplay();
    }

    public void OnBack()
    {
        MainMenu.PopState();
    }

    private void SetMenuButtonsInteractable( bool value )
    {
        for( int i = 0; i < _slotButtons.Count; i++ )
            _slotButtons[i].SetInteractable( value );
        
        for( int i = 0; i < _menuButtons.Count; i++ )
            _menuButtons[i].SetInteractable( value );
    }

    public void OpenContextMenu( Button_StadiumStorageSlot slotButton )
    {
        SetMenuButtonsInteractable( false );
        _contextMenu.Open( slotButton );
    }

    public void CloseContextMenu()
    {
        _contextMenu.Close();
        SetMenuButtonsInteractable( true );
        LastButton.Select();
    }

    private void TempLeaveStorageMenu()
    {
        _contextMenu.Close();
        SetMenuButtonsInteractable( false );
    }

    private void ReturnToStorageMenu()
    {
        SetMenuButtonsInteractable( true );
        LastButton.Select();
    }

    private void SetBackButtonInteractable( bool value )
    {
        _backButton.SetInteractable( value );
    }

    public void EnterMoveState( Button_StadiumStorageSlot slotButton )
    {
        MenuState = StorageMenuState.Move;
        CloseContextMenu();
        _moveState.Enter( this, slotButton );
    }

    public void ExitMoveState()
    {
        MenuState = StorageMenuState.Base;
        _moveState.Exit();
    }

    public void EnterEditState( Button_StadiumStorageSlot slotButton )
    {
        MenuState = StorageMenuState.Edit;

        TempLeaveStorageMenu();

        MainMenu.TrainingScreen.OnTrainingScreenExited += ExitEditState;

        var mon = Storage.GetPokemonByID( slotButton.AssignedSlot.CurrentPokemonID );
        MainMenu.TrainingScreen.Enter( mon, false );
    }

    private void ExitEditState()
    {
        MainMenu.TrainingScreen.OnTrainingScreenExited -= ExitEditState;
        MenuState = StorageMenuState.Base;
        ReturnToStorageMenu();
    }

    public void EnterSummaryState( Button_StadiumStorageSlot slotButton )
    {
        MenuState = StorageMenuState.Summary;

        TempLeaveStorageMenu();

        var currentMon = Storage.GetPokemonByID( slotButton.AssignedSlot.CurrentPokemonID );
        var currentTeam = Storage.GetStorageInSlotOrder();
        
        MainMenu.RequestSummaryScreen( currentMon, currentTeam, ExitSummaryState );
    }

    private void ExitSummaryState()
    {
        MenuState = StorageMenuState.Base;
        ReturnToStorageMenu();
    }

    public void EnterSummaryStateFromTeamSelect( Button_StadiumStorage_TeamSelectSlot teamSelectSlot )
    {
        if( teamSelectSlot.PokemonInSlot == null )
            return;

        MenuState = StorageMenuState.Summary;
        TempLeaveStorageMenu();

        var currentMon = teamSelectSlot.PokemonInSlot;
        var currentTeam = _selectForTeamState.CurrentTeam;

        MainMenu.RequestSummaryScreen( currentMon, currentTeam, ReturnToSelectForTeamFromSummary );
    }

    private void ReturnToSelectForTeamFromSummary()
    {
        MenuState = StorageMenuState.SelectForTeam;
        ReturnToStorageMenu();
    }

    public void HandleRelease( Button_StadiumStorageSlot slotButton )
    {
        MenuState = StorageMenuState.Release;
        
        int id = slotButton.AssignedSlot.CurrentPokemonID;

        if( id <= 0 )
        {
            CloseContextMenu();
            return;
        }

        TempLeaveStorageMenu();
        _releaseState.Enter( slotButton, ExitReleaseState );
    }

    private void ExitReleaseState()
    {
        MenuState = StorageMenuState.Base;
        ReturnToStorageMenu();
    }

    public void EnterSelectForTeamState( List<TrainerPokemon> currentTeam, Action<List<TrainerPokemon>> onReturnSelected )
    {
        MenuState = StorageMenuState.SelectForTeam;
        OnSelectForTeamStateEntered?.Invoke();
        SetBackButtonInteractable( false );

        void OnExited( List<TrainerPokemon> notNeeded )
        {
            SetBackButtonInteractable( true );
            ExitSelectForTeamState();
            onReturnSelected -= OnExited;
        }

        onReturnSelected += OnExited;
        _selectForTeamState.Enter( this, currentTeam, onReturnSelected );
    }

    private void ExitSelectForTeamState()
    {
        OnSelectForTeamStateExited?.Invoke();
        MenuState = StorageMenuState.Base;
        MainMenu.PopState();
    }

    public void EnterSwapForTeamState( Button_StadiumStorage_TeamSelectSlot teamSelectSlot )
    {
        MenuState = StorageMenuState.SwapForTeam;
        _selectForTeamState.HandleSwapping( teamSelectSlot );
    }

    public void ReturnToSelectForTeamState()
    {
        MenuState = StorageMenuState.SelectForTeam;
        _selectForTeamState.FinishSwapping();
    }
}
