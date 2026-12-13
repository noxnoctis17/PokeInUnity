using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum StadiumTrainingState { None, Name, Nature, Ability, Item, Gender, Shiny, Ball, Level, EffortValues, Moves, ConfirmTraining, ResetTraining }
//--Level, Gender, and Shiny can all be toggles that don't really require dedicated editing states
//--Ability, Item, and Ball can simply be drop down menus just like in free battle for singles/doubles and player/cpu
//--Name opens a window that locks you out of doing anything but typing. Pressing submit will submit the change, cancel will simply leave without applying the change
//--Effort Values get a nice dedicated state that works just like the one in the Party Screen editor
public class UI_StadiumTrainingScreen : MonoBehaviour
{
    private TrainerPokemon _currentPokemon;
    private Selectable _lastButton;
    [Header( "Main Menu" )]
    [SerializeField] private UI_StadiumMainMenu _mainMenu;

    [Header( "Training Pokemon Changes" )]
    [SerializeField] private PokemonTrainingChanges _trainingChanges;

    [Header( "Basic Species Info" )]
    [SerializeField] private SimpleAnimator _spriteAnimator;
    [SerializeField] private TextMeshProUGUI _nickName;
    [SerializeField] private TextMeshProUGUI _abilityName;
    [SerializeField] private TextMeshProUGUI _abilityDescription;
    [SerializeField] private TextMeshProUGUI _natureName;
    [SerializeField] private TextMeshProUGUI _natureDescription;
    [SerializeField] private TextMeshProUGUI _itemName;
    [SerializeField] private TextMeshProUGUI _itemLabelText;
    [SerializeField] private TextMeshProUGUI _itemDescription;
    [SerializeField] private TextMeshProUGUI _speciesText;
    [SerializeField] private Image _itemIcon;
    [SerializeField] private Image _type1Icon;
    [SerializeField] private Image _type2Icon;
    [SerializeField] private TextMeshProUGUI _type1Text;
    [SerializeField] private TextMeshProUGUI _type2Text;
    [SerializeField] private TextMeshProUGUI _levelText;
    [SerializeField] private Image _maleIcon;
    [SerializeField] private Image _femaleIcon;
    [SerializeField] private Image _genderlessIcon;
    [SerializeField] private Image _genderIcon;
    [SerializeField] private Image _ballIcon;

    [Header( "Effort Values" )]
    [SerializeField] private TextMeshProUGUI _hpEVs;
    [SerializeField] private TextMeshProUGUI _atkEVs;
    [SerializeField] private TextMeshProUGUI _defEVs;
    [SerializeField] private TextMeshProUGUI _spatkEVs;
    [SerializeField] private TextMeshProUGUI _spdefEVs;
    [SerializeField] private TextMeshProUGUI _speEVs;
    [SerializeField] private TextMeshProUGUI _remainingEffortPoints;

    [Header( "Calculated Stats" )]
    [SerializeField] private TextMeshProUGUI _hp;
    [SerializeField] private TextMeshProUGUI _atk;
    [SerializeField] private TextMeshProUGUI _def;
    [SerializeField] private TextMeshProUGUI _spatk;
    [SerializeField] private TextMeshProUGUI _spdef;
    [SerializeField] private TextMeshProUGUI _spe;

    [Header( "Move Slots" )]
    [SerializeField] private MoveButton_Summary[] _moveSlots;

    [Header( "Editor Buttons" )]
    [SerializeField] private Button[] _editorButtons;
    [SerializeField] private ButtonStyleSO _defaultButtonColors;

    [Header( "Unique States" )]
    [SerializeField] private UI_StadiumTraining_NameState _nameState;
    [SerializeField] private UI_StadiumTraining_NatureState _natureState;
    [SerializeField] private UI_StadiumTraining_AbilityState _abilityState;
    [SerializeField] private UI_StadiumTraining_ItemState _itemState;
    [SerializeField] private UI_StadiumTraining_BallState _ballState;
    [SerializeField] private UI_StadiumTraining_MoveState _moveState;
    [SerializeField] private UI_StadiumTraining_EffortState _effortState;
    [SerializeField] private UI_StadiumTraining_ConfirmState _confirmState;

    //--Transparent/Opaque "Constants"
    private Color _transparent = new( 1f, 1f, 1f, 0f );
    private Color _opaque = new( 1f, 1f, 1f, 1f );
    private ColorBlock _positiveStat;
    private ColorBlock _negativeStat;
    private ColorBlock _baseButtonColors;
    private const int LEVEL_SINGLES = 100;
    private const int LEVEL_DOUBLES = 50;
    private int _currentLevelToggle;
    private bool _isNewPokemon;

    public MoveButton_Summary[] MoveSlots => _moveSlots;
    public TrainerPokemon CurrentPokemon => _currentPokemon;
    public StadiumTrainingState State { get; private set; }
    public Action<Selectable> OnEditorButtonPressed;
    public event Action OnTrainingScreenExited;

    public async void Enter( TrainerPokemon pokemon, bool isNewPokemon )
    {
        gameObject.SetActive( false );
        _currentPokemon = pokemon;
        _currentLevelToggle = LEVEL_SINGLES;
        _isNewPokemon = isNewPokemon;

        _trainingChanges = new()
        {
            PokeSO = _currentPokemon.PokeSO,
            Name = _currentPokemon.NickName,
            Level = _currentPokemon.Level,
            Nature = _currentPokemon.Nature,
            Ability = _currentPokemon.Ability,
            Item = _currentPokemon.Item,
            Gender = _currentPokemon.Gender,
            Shiny = _currentPokemon.Shiny,
            Ball = _currentPokemon.Ball,

            EffortValues = new()
            {
                { Stat.HP, _currentPokemon.HP_EVs },
                { Stat.Attack, _currentPokemon.Atk_EVs },
                { Stat.Defense, _currentPokemon.Def_EVs },
                { Stat.SpAttack, _currentPokemon.SpAtk_EVs },
                { Stat.SpDefense, _currentPokemon.SpDef_EVs },
                { Stat.Speed, _currentPokemon.Spe_EVs },
            },

            RemainingEffortPoints = _currentPokemon.RemainingEffortPoints,

            Moves = new(),
        };

        _positiveStat = new()
        {
            normalColor = Color.red,
            highlightedColor = _defaultButtonColors.Colors.highlightedColor,
            pressedColor = _defaultButtonColors.Colors.pressedColor,
            selectedColor = _defaultButtonColors.Colors.selectedColor,
            disabledColor = _defaultButtonColors.Colors.disabledColor,
            colorMultiplier = 1f,
            fadeDuration = 0.1f,
        };

        _negativeStat = new()
        {
            normalColor = Color.blue,
            highlightedColor = _defaultButtonColors.Colors.highlightedColor,
            pressedColor = _defaultButtonColors.Colors.pressedColor,
            selectedColor = _defaultButtonColors.Colors.selectedColor,
            disabledColor = _defaultButtonColors.Colors.disabledColor,
            colorMultiplier = 1f,
            fadeDuration = 0.1f,
        };

        _baseButtonColors = _defaultButtonColors.Colors;

        OnEditorButtonPressed += SetLastButton;

        for( int i = 0; i < _editorButtons.Length; i++ )
            _editorButtons[i].GetComponent<Button_StadiumTraining>().Setup( this );

        UpdateAll();

        await Awaitable.NextFrameAsync();

        gameObject.SetActive( true );

        //--Select Initial Button
        _lastButton = _editorButtons[0];

        //--We skip entering base state because using the main method blocks reentering the current state
        State = StadiumTrainingState.None;
        EnterBaseState();
    }

    public void Exit()
    {
        OnEditorButtonPressed -= SetLastButton;

        gameObject.SetActive( false );

        //--Clear Moves
        for( int i = 0; i < _moveSlots.Length; i++ )
            _moveSlots[i].ClearSlot();

        OnTrainingScreenExited?.Invoke();
    }

    private void SetLastButton( Selectable button )
    {
        _lastButton = button;
    }

    private void UpdateAll()
    {
        UpdateSpecies();
        UpdateSprite();
        UpdateTypes();
        UpdateName();
        UpdateNature();
        UpdateAbility();
        UpdateItem();
        UpdateGender();
        UpdateShiny();
        UpdateBall();
        UpdateLevel();
        UpdateStats();
        UpdateMoves();
    }

    private void UpdateSpecies()
    {
        _speciesText.text = _currentPokemon.PokeSO.Species;
    }

    private void UpdateSprite()
    {
        var sheet = _currentPokemon.PokeSO.IdleDownSprites.ToList();
        _spriteAnimator.SetSpriteSheet( sheet );
    }

    private void UpdateTypes()
    {
        _type1Icon.sprite = CommonIconAtlas.TypeIcons[_currentPokemon.PokeSO.Type1];
        _type1Text.text = $"{_currentPokemon.PokeSO.Type1}";

        if( _currentPokemon.PokeSO.Type2 != PokemonType.None && _currentPokemon.PokeSO.Type2 != _currentPokemon.PokeSO.Type1 )
        {
            _type2Text.text = $"{_currentPokemon.PokeSO.Type2}";
            _type2Icon.sprite = CommonIconAtlas.TypeIcons[_currentPokemon.PokeSO.Type2];
            _type2Icon.color = _opaque;
        }
        else
        {
            _type2Text.text = "-";
            _type2Icon.sprite = null;
            _type2Icon.color = _transparent;
        }
    }

    private void UpdateName()
    {
        _nickName.text = _trainingChanges.Name;
    }

    private void UpdateNature()
    {
        _natureName.text = ExtensionMethods.Nicify( _trainingChanges.Nature.ToString() );
        _natureDescription.text = NatureDB.Natures[_trainingChanges.Nature].Description;
        UpdateStats();
    }

    private void UpdateAbility()
    {
        if( AbilityDB.Abilities.TryGetValue( _trainingChanges.Ability, out var currentAbility ) )
        {
            _abilityName.text = currentAbility.Name;
            _abilityDescription.text = currentAbility.Description;
        }
        else
            Debug.LogError( $"Ability ID {_trainingChanges.Ability} not found in dictionary! Add it, dumbass!" );
    }

    private void UpdateItem()
    {
        if( _trainingChanges.Item != null )
        {
            _itemName.text = _trainingChanges.Item.Name;
            _itemDescription.text = _trainingChanges.Item.Description;
            _itemIcon.sprite = _trainingChanges.Item.Icon;
            _itemIcon.color = _opaque;
            _itemLabelText.gameObject.SetActive( false );
        }
        else
        {
            _itemName.text = "-";
            _itemDescription.text = "";
            _itemIcon.sprite = null;
            _itemIcon.color = _transparent;
            _itemLabelText.gameObject.SetActive( true );
        }
    }

    private void UpdateGender()
    {
        _maleIcon.gameObject.SetActive( false );
        _femaleIcon.gameObject.SetActive( false );
        _genderlessIcon.gameObject.SetActive( false );

        switch( _trainingChanges.Gender )
        {
            case Gender.Male: _maleIcon.gameObject.SetActive( true ); break;
            case Gender.Female: _femaleIcon.gameObject.SetActive( true ); break;
            case Gender.None: _genderlessIcon.gameObject.SetActive( true ); break;
        }
    }

    private void UpdateShiny()
    {
        
    }

    private void UpdateBall()
    {
        _ballIcon.sprite = PokeBallIconAtlas.PokeBallIcons[_trainingChanges.Ball];
    }

    private void UpdateLevel()
    {
        _levelText.text = $"{_trainingChanges.Level}";
    }

    private void UpdateStats()
    {
        //--Effort Values
        _hpEVs.text = _trainingChanges.EffortValues[Stat.HP].ToString();
        _atkEVs.text = _trainingChanges.EffortValues[Stat.Attack].ToString();
        _defEVs.text = _trainingChanges.EffortValues[Stat.Defense].ToString();
        _spatkEVs.text = _trainingChanges.EffortValues[Stat.SpAttack].ToString();
        _spdefEVs.text = _trainingChanges.EffortValues[Stat.SpDefense].ToString();
        _speEVs.text = _trainingChanges.EffortValues[Stat.Speed].ToString();
        _remainingEffortPoints.text = $"{_trainingChanges.RemainingEffortPoints}/<size=65%>508</size>";

        //--Calculated Stat at Level
        _hp.text = _trainingChanges.GetCalculatedStat( Stat.HP, _currentPokemon.PokeSO, _trainingChanges.Nature ).ToString();
        _atk.text = _trainingChanges.GetCalculatedStat( Stat.Attack, _currentPokemon.PokeSO, _trainingChanges.Nature ).ToString();
        _def.text = _trainingChanges.GetCalculatedStat( Stat.Defense, _currentPokemon.PokeSO, _trainingChanges.Nature ).ToString();
        _spatk.text = _trainingChanges.GetCalculatedStat( Stat.SpAttack, _currentPokemon.PokeSO, _trainingChanges.Nature ).ToString();
        _spdef.text = _trainingChanges.GetCalculatedStat( Stat.SpDefense, _currentPokemon.PokeSO, _trainingChanges.Nature ).ToString();
        _spe.text = _trainingChanges.GetCalculatedStat( Stat.Speed, _currentPokemon.PokeSO, _trainingChanges.Nature ).ToString();

        for( int i = 0; i < _editorButtons.Length; i++ )
        {
            if( _editorButtons[i].TryGetComponent<Button_StadiumTraining>( out var trainingButton ) )
            {
                if( trainingButton.ButtonFunction != StadiumTrainingState.EffortValues )
                    continue;

                if( NatureDB.Natures.TryGetValue( _trainingChanges.Nature, out var nature ) )
                {
                    if( trainingButton.Stat == nature.PositiveStat && trainingButton.Stat != Stat.None )
                        trainingButton.SetColorBlock( _positiveStat );
                    else if( trainingButton.Stat == nature.NegativeStat && trainingButton.Stat != Stat.None )
                        trainingButton.SetColorBlock( _negativeStat );
                    else
                        trainingButton.SetColorBlock( _baseButtonColors, true );
                }
                else
                    continue;
            }
        }
    }

    private void UpdateMoves()
    {
        for( int i = 0; i < _moveSlots.Length; i++ )
        {
            _moveSlots[i].UpdateDisplay();
        }

        HandleMoveSlotInteractables();
    }

    public void EnterTrainingState( StadiumTrainingState state, Stat stat = Stat.Accuracy, int moveSlotIndex = -1 )
    {
        if( State == state )
            return;

        State = state;

        switch( State )
        {
            case StadiumTrainingState.None:             EnterBaseState();                       break;
            case StadiumTrainingState.Name:             EnterNameState();                       break;
            case StadiumTrainingState.Nature:           EnterNatureState();                     break;
            case StadiumTrainingState.Ability:          EnterAbilityState();                    break;
            case StadiumTrainingState.Item:             EnterItemState();                       break;
            case StadiumTrainingState.Level:            EnterLevelState();                      break;
            case StadiumTrainingState.Ball:             EnterBallState();                       break;
            case StadiumTrainingState.Gender:           EnterGenderState();                     break;
            case StadiumTrainingState.Shiny:            EnterShinyState();                      break;
            case StadiumTrainingState.EffortValues:     EnterEVState( stat );                   break;
            case StadiumTrainingState.Moves:            EnterMoveState( moveSlotIndex );        break;
            case StadiumTrainingState.ConfirmTraining:  EnterConfirmTrainingState();            break;
        }
    }

    public void ExitCurrentState()
    {
        EnterTrainingState( StadiumTrainingState.None );
    }

    private void EnterBaseState()
    {
        SetAllButtonsInteractable( true );

        if( _lastButton == null )
            _lastButton = _editorButtons[0];

        _lastButton.Select();
    }

    private async void EnterNameState()
    {
        bool editingComplete = false;

        void namingCompleted( bool confirmed, string name )
        {
            if( confirmed && !string.IsNullOrEmpty( name ) )
            {
                _trainingChanges.Name = name;
                UpdateName();
            }

            editingComplete = true;
        }

        SetAllButtonsInteractable( false, true );
        _nameState.Enter( this, namingCompleted );

        await ExtensionMethods.WaitUntil( () => editingComplete );
        await Awaitable.NextFrameAsync();
    }

    private async void EnterNatureState()
    {
        bool editingComplete = false;

        void natureCompleted( bool confirmed, NatureID nature )
        {
            if( confirmed && nature != NatureID.None )
            {
                _trainingChanges.Nature = nature;
                UpdateNature();
            }

            editingComplete = true;
        }

        SetAllButtonsInteractable( false, true );
        _natureState.Enter( this, _trainingChanges, natureCompleted );

        await ExtensionMethods.WaitUntil( () => editingComplete );
        await Awaitable.NextFrameAsync();
    }

    private async void EnterAbilityState()
    {
        bool editingComplete = false;

        void abilityCompleted( bool confirmed, AbilityID ability )
        {
            if( confirmed && ability != AbilityID.None )
            {
                _trainingChanges.Ability = ability;
                UpdateAbility();
            }

            editingComplete = true;
        }

        SetAllButtonsInteractable( false, true );
        _abilityState.Enter( this, _currentPokemon, abilityCompleted );

        await ExtensionMethods.WaitUntil( () => editingComplete );
        await Awaitable.NextFrameAsync();
    }

    private async void EnterItemState()
    {
        bool editingComplete = false;

        void itemCompleted( bool confirmed, ItemSO item )
        {
            if( confirmed && item != null )
            {
                _trainingChanges.Item = item;
                UpdateItem();
            }

            editingComplete = true;
        }

        SetAllButtonsInteractable( false, true );
        _itemState.Enter( this, _trainingChanges, itemCompleted );

        await ExtensionMethods.WaitUntil( () => editingComplete );
        await Awaitable.NextFrameAsync();
    }

    private void EnterLevelState()
    {
        //--toggle level 50/100. No formal state required
    }

    private async void EnterBallState()
    {
        bool editingComplete = false;

        void ballCompleted( bool confirmed, PokeBallType ball )
        {
            if( confirmed && ball != PokeBallType.None )
            {
                _trainingChanges.Ball = ball;
                UpdateBall();
            }

            editingComplete = true;
        }

        SetAllButtonsInteractable( false, true );
        _ballState.Enter( this, _trainingChanges, ballCompleted );

        await ExtensionMethods.WaitUntil( () => editingComplete );
        await Awaitable.NextFrameAsync();
    }

    private void EnterGenderState()
    {
        //--toggle through genders available
        //--if male or female have > 0% gender ratio
        //--then None is unavailable
        //--if only one gender is above 0%
        //--then only that gender is available
        //--if neither gender is above 0%
        //--then only None is available
    }

    private void EnterShinyState()
    {
        //--simple toggle true/false
        //--doesn't require a formal state
    }

    private async void EnterEVState( Stat stat )
    {
        bool editingComplete = false;

        void effortCompleted( bool confirmed, Dictionary<Stat, int> newValues, int newRemainingPoints )
        {
            if( confirmed && newValues != null )
            {
                _trainingChanges.EffortValues.Clear();
                _trainingChanges.EffortValues = newValues.ToDictionary( kvp => kvp.Key, kvp => kvp.Value );
                _trainingChanges.RemainingEffortPoints = newRemainingPoints;
                UpdateStats();
            }

            editingComplete = true;
        }

        SetAllButtonsInteractable( false, true );
        _effortState.Enter( this, _trainingChanges, stat, effortCompleted );

        await ExtensionMethods.WaitUntil( () => editingComplete );
        await Awaitable.NextFrameAsync();
    }

    private async void EnterMoveState( int moveSlotIndex )
    {
        if( moveSlotIndex < 0 )
            return;

        bool editingComplete = false;
        
        void moveCompleted( bool confirmed, int index, MoveSO move )
        {
            if( confirmed && move != null )
            {
                _trainingChanges.AddMove( move, index );
                _moveSlots[index].AssignMoveSO( move );
                UpdateMoves();
            }

            editingComplete = true;
        }

        SetAllButtonsInteractable( false, true );
        _moveState.Enter( this, _currentPokemon, moveSlotIndex, moveCompleted );

        await ExtensionMethods.WaitUntil( () => editingComplete );
        await Awaitable.NextFrameAsync();
    }

    private async void EnterConfirmTrainingState()
    {
        bool complete = false;

        void ConfirmCompleted( bool confirmed )
        {
            if( confirmed )
            {
                _currentPokemon.ApplyTrainingChanges( _trainingChanges );

                if( _isNewPokemon )
                {
                    _mainMenu.PokemonStorage.AddPokemon( _currentPokemon );
                    DialogueManager.Instance.PlaySystemMessage( $"{_currentPokemon.NickName} was created! It was added to the first available slot in storage." );
                }
                else
                {
                    DialogueManager.Instance.PlaySystemMessage( $"Training changes applied!", true );
                    _mainMenu.PokemonStorage.UpdatePokemon( _currentPokemon );
                }
            }

            complete = true;
        }

        SetAllButtonsInteractable( false, true );
        _confirmState.Enter( this, ConfirmCompleted );

        await ExtensionMethods.WaitUntil( () => complete );
        await Awaitable.NextFrameAsync();
    }

    public void ToggleGender()
    {
        var pokeSO = _currentPokemon.PokeSO;
        Gender currentGender = _trainingChanges.Gender;
        Gender newGender;

        if( currentGender == Gender.Male && pokeSO.FemaleRatio > 0 )
            newGender = Gender.Female;
        else if( currentGender == Gender.Female && pokeSO.MaleRatio > 0 )
            newGender = Gender.Male;
        else
            newGender = currentGender;

        _trainingChanges.Gender = newGender;
        UpdateGender();
    }

    public void ToggleShiny()
    {
        
    }

    public void ToggleLevel()
    {
        if( _currentLevelToggle == LEVEL_SINGLES )
            _currentLevelToggle = LEVEL_DOUBLES;
        else
            _currentLevelToggle = LEVEL_SINGLES;

        _trainingChanges.Level = _currentLevelToggle;

        UpdateLevel();
        UpdateStats();
    }

    private void SetAllButtonsInteractable( bool value, bool overrideMoveSlots = false )
    {
        for( int i = 0; i < _editorButtons.Length; i++ )
        {
            _editorButtons[i].interactable = value;
        }

        if( !overrideMoveSlots )
            HandleMoveSlotInteractables();
    }

    private void HandleMoveSlotInteractables()
    {
        for( int i = 0; i < _moveSlots.Length; i++ )
        {
            //--We always leave the first move slot available!
            if( i == 0 )
                continue;
            else
            {
                bool interactable = _moveSlots[i - 1].AssignedMoveSO != null;
                _moveSlots[i].SetMoveSlotActive( interactable );
            }
        }
    }

    private void LockAllButtonsExcept( Button button )
    {
        for( int i = 0; i< _editorButtons.Length; i++ )
        {
            if( _editorButtons[i] == button )
                continue;
            else
                _editorButtons[i].interactable = false;
        }
    }

    public void OnConfirmTraining()
    {
        
    }

    public void OnResetTraining()
    {
        
    }

    public void OnBack()
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );

        //--State Dependent. Training Screen should be brought back to base state.
        //--If it's already in base state, it should ask to save, and proceed with closing the pokemon and returning to storage from there.
        if( State != StadiumTrainingState.None )
            ExitCurrentState();
        else
            Exit();
    }
}

[Serializable]
public struct PokemonTrainingChanges
{
    public PokemonSO PokeSO;
    public string Name;
    public int Level;
    public NatureID Nature;
    public AbilityID Ability;
    public ItemSO Item;
    public Gender Gender;
    public bool Shiny;
    public PokeBallType Ball;

    //--Effort Values
    public Dictionary<Stat, int> EffortValues;
    public int RemainingEffortPoints;
    public List<MoveSO> Moves;

    public readonly int GetCalculatedStat( Stat stat, PokemonSO pokeSO, NatureID nature )
    {
        int iv = 31;

        return stat switch
        {
            Stat.HP => Mathf.FloorToInt( ( ( 2 * pokeSO.MaxHP + iv + GetStatEVS( stat ) ) * Level / 100f + Level ) + 10 ),
            Stat.Attack => Mathf.FloorToInt( ( ( ( 2 * pokeSO.Attack + iv + GetStatEVS( stat ) ) * Level / 100f ) + 5 ) * NatureDB.GetNatureModifier( stat, nature ) ),
            Stat.Defense => Mathf.FloorToInt( ( ( ( 2 * pokeSO.Defense + iv + GetStatEVS( stat ) ) * Level / 100f ) + 5 ) * NatureDB.GetNatureModifier( stat, nature ) ),
            Stat.SpAttack => Mathf.FloorToInt( ( ( ( 2 * pokeSO.SpAttack + iv + GetStatEVS( stat ) ) * Level / 100f ) + 5 ) * NatureDB.GetNatureModifier( stat, nature ) ),
            Stat.SpDefense => Mathf.FloorToInt( ( ( ( 2 * pokeSO.SpDefense + iv + GetStatEVS( stat ) ) * Level / 100f ) + 5 ) * NatureDB.GetNatureModifier( stat, nature ) ),
            Stat.Speed => Mathf.FloorToInt( ( ( ( 2 * pokeSO.Speed + iv + GetStatEVS( stat ) ) * Level / 100f ) + 5 ) * NatureDB.GetNatureModifier( stat, nature ) ),
            _ => 0,
        };
    }

    public readonly int GetCalculatedStat( Stat stat, PokemonSO pokeSO, NatureID nature, int effortPoints )
    {
        int iv = 31;

        return stat switch
        {
            Stat.HP => Mathf.FloorToInt( ( ( 2 * pokeSO.MaxHP + iv + CalcEVs( effortPoints ) ) * Level / 100f + Level ) + 10 ),
            Stat.Attack => Mathf.FloorToInt( ( ( ( 2 * pokeSO.Attack + iv + CalcEVs( effortPoints ) ) * Level / 100f ) + 5 ) * NatureDB.GetNatureModifier( stat, nature ) ),
            Stat.Defense => Mathf.FloorToInt( ( ( ( 2 * pokeSO.Defense + iv + CalcEVs( effortPoints ) ) * Level / 100f ) + 5 ) * NatureDB.GetNatureModifier( stat, nature ) ),
            Stat.SpAttack => Mathf.FloorToInt( ( ( ( 2 * pokeSO.SpAttack + iv + CalcEVs( effortPoints ) ) * Level / 100f ) + 5 ) * NatureDB.GetNatureModifier( stat, nature ) ),
            Stat.SpDefense => Mathf.FloorToInt( ( ( ( 2 * pokeSO.SpDefense + iv + CalcEVs( effortPoints ) ) * Level / 100f ) + 5 ) * NatureDB.GetNatureModifier( stat, nature ) ),
            Stat.Speed => Mathf.FloorToInt( ( ( ( 2 * pokeSO.Speed + iv + CalcEVs( effortPoints ) ) * Level / 100f ) + 5 ) * NatureDB.GetNatureModifier( stat, nature ) ),
            _ => 0,
        };
    }

    private readonly int GetStatEVS( Stat stat )
    {
        return stat switch
        {
            Stat.HP => CalcEVs( EffortValues[Stat.HP] ),
            Stat.Attack => CalcEVs( EffortValues[Stat.Attack] ),
            Stat.Defense => CalcEVs( EffortValues[Stat.Defense] ),
            Stat.SpAttack => CalcEVs( EffortValues[Stat.SpAttack] ),
            Stat.SpDefense => CalcEVs( EffortValues[Stat.SpDefense] ),
            Stat.Speed => CalcEVs( EffortValues[Stat.Speed] ),
            _ => 0,
        };
    }

    private readonly int CalcEVs( int evs )
    {
        float ev = evs;
        float value = ev / 4;
        int floor = Mathf.FloorToInt( value );

        return Mathf.Max( 0, floor );
    }

    public readonly void AddMove( MoveSO move, int index )
    {
        if( index < 0 || index > Moves.Count )
            return;

        if( index == Moves.Count )
            Moves.Add( move );
        else
            Moves[index] = move;
    }

    public void AssignEVs( Stat stat, int amount )
    {
        const int MAX_TOTAL_EVs = 508;
        const int MAX_STAT_EVs = 252;

        if( amount > 0 && EffortValues[stat] >= MAX_STAT_EVs )
        {
            DialogueManager.Instance.PlaySystemMessage( $"{Name}'s {stat} is maxed out!" );
            return;
        }

        int currentEVs = EffortValues[stat];
        
        if( amount > 0 )
        {
            //--Remove from pool, add to Stat
            int maxAdd = MAX_STAT_EVs - currentEVs;
            int add = Mathf.Min( amount, maxAdd, RemainingEffortPoints );

            EffortValues[stat] += add;
            RemainingEffortPoints -= add;
        }
        else if( amount < 0 )
        {
            //--Remove from stat, add to pool
            int maxReturn = Mathf.Min( Mathf.Abs( amount ), currentEVs );
            int remove = -maxReturn;
            
            EffortValues[stat] += remove;
            RemainingEffortPoints += maxReturn;
        }

        RemainingEffortPoints = Mathf.Clamp( RemainingEffortPoints, 0, MAX_TOTAL_EVs );
    }
}
