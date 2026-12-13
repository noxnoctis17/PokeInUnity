using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using TMPro;

public class UI_StadiumSummaryScreen : MonoBehaviour
{
    private TrainerPokemon _currentPokemon;
    private Selectable _lastButton;

    [Header( "Main Menu" )]
    [SerializeField] private UI_StadiumMainMenu _mainMenu;

    //--Team Tracking
    private List<TrainerPokemon> _currentTeam;
    private int _currentIndex;

    [Header( "Basic Species Info" )]
    [SerializeField] private SimpleAnimator _spriteAnimator;
    [SerializeField] private TextMeshProUGUI _species;
    [SerializeField] private TextMeshProUGUI _nickName;
    [SerializeField] private TextMeshProUGUI _natureName;
    [SerializeField] private TextMeshProUGUI _abilityName;
    [SerializeField] private TextMeshProUGUI _itemName;
    [SerializeField] private TextMeshProUGUI _itemLabelText;
    [SerializeField] private Image _itemIcon;
    [SerializeField] private Image _type1Icon;
    [SerializeField] private Image _type2Icon;
    [SerializeField] private TextMeshProUGUI _type1Text;
    [SerializeField] private TextMeshProUGUI _type2Text;
    [SerializeField] private TextMeshProUGUI _levelText;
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

    [Header( "Stat Backgrounds" )]
    [SerializeField] private Image _atkBG;
    [SerializeField] private Image _defBG;
    [SerializeField] private Image _spatkBG;
    [SerializeField] private Image _spdefBG;
    [SerializeField] private Image _speBG;

    [Header( "Move Slots" )]
    [SerializeField] private UI_DetailedMoveDisplay[] _moveSlots;

    [Header( "Buttons" )]
    [SerializeField] private Button_Basic _scrollUpButton;
    [SerializeField] private Button_Basic _scrollDownButton;

    [Header( "Summary Background" )]
    [SerializeField] private Image _bgTrim;
    [SerializeField] private Image _bgBase;

    //--Transparent/Opaque "Constants"
    private Color _transparent = new( 1f, 1f, 1f, 0f );
    private Color _opaque = new( 1f, 1f, 1f, 1f );

    private Action OnSummaryExited;

    public void Enter( TrainerPokemon currentPokemon, List<TrainerPokemon> currentTeam, Action summaryExited )
    {
        gameObject.SetActive( false );

        OnSummaryExited = summaryExited;

        _currentPokemon = currentPokemon;
        _currentTeam = currentTeam;
        _currentIndex = _currentTeam.IndexOf( _currentPokemon );
        
        UpdateAll();

        gameObject.SetActive( true );
    }

    public void Exit()
    {
        OnSummaryExited?.Invoke();
        gameObject.SetActive( false );
        _currentPokemon = null;
        _currentTeam = null;
        _currentIndex = -1;
    }

    public void ScrollUpTeam()
    {
        if( _currentIndex == 0 )
            _currentIndex = _currentTeam.Count - 1;
        else
            _currentIndex--;

        _currentPokemon = _currentTeam[_currentIndex];
        UpdateAll();
    }

    public void ScrollDownTeam()
    {
        if( _currentIndex == _currentTeam.Count - 1 )
            _currentIndex = 0;
        else
            _currentIndex++;

        _currentPokemon = _currentTeam[_currentIndex];
        UpdateAll();
    }

    private void UpdateAll()
    {
        UpdateBG();
        UpdateSprite();
        UpdateTypes();
        UpdateSpecies();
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

    private void UpdateBG()
    {
        var colors = TypeColorsDB.GetTypeColors( _currentPokemon.PokeSO.Type1, _currentPokemon.PokeSO.Type2 );

        _bgBase.color = colors.Primary;
        _bgTrim.color = colors.Secondary;
    }

    private void UpdateSprite()
    {
        var sheet = _currentPokemon.PokeSO.IdleDownSprites;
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

    private void UpdateSpecies()
    {
        _species.text = _currentPokemon.PokeSO.Species;
    }

    private void UpdateName()
    {
        if( string.IsNullOrEmpty( _currentPokemon.NickName ) )
            _nickName.text = _currentPokemon.PokeSO.Species;
        else
            _nickName.text = _currentPokemon.NickName;
    }

    private void UpdateNature()
    {
        _natureName.text = ExtensionMethods.Nicify( _currentPokemon.Nature.ToString() );
        // _natureDescription.text = NatureDB.Natures[_currentPokemon.Nature].Description;
        UpdateStats();
    }

    private void UpdateAbility()
    {
        if( AbilityDB.Abilities.TryGetValue( _currentPokemon.Ability, out var currentAbility ) )
        {
            _abilityName.text = currentAbility.Name;
            // _abilityDescription.text = currentAbility.Description;
        }
        else
            Debug.LogError( $"Ability ID {_currentPokemon.Ability} not found in dictionary! Add it, dumbass!" );
    }

    private void UpdateItem()
    {
        if( _currentPokemon.Item != null )
        {
            _itemName.text = _currentPokemon.Item.Name;
            // _itemDescription.text = _currentPokemon.Item.Description;
            _itemIcon.sprite = _currentPokemon.Item.Icon;
            _itemIcon.color = _opaque;
            _itemLabelText.gameObject.SetActive( false );
        }
        else
        {
            _itemName.text = "-";
            // _itemDescription.text = "";
            _itemIcon.sprite = null;
            _itemIcon.color = _transparent;
            _itemLabelText.gameObject.SetActive( true );
        }
    }

    private void UpdateGender()
    {
        _genderIcon.sprite = CommonIconAtlas.GenderIcons[_currentPokemon.Gender];
    }

    private void UpdateShiny()
    {
        
    }

    private void UpdateBall()
    {
        _ballIcon.sprite = PokeBallIconAtlas.PokeBallIcons[_currentPokemon.Ball];
    }

    private void UpdateLevel()
    {
        _levelText.text = $"{_currentPokemon.Level}";
    }

    private void UpdateStats()
    {
        //--Effort Values
        _hpEVs.text = _currentPokemon.HP_EVs.ToString();
        _atkEVs.text = _currentPokemon.Atk_EVs.ToString();
        _defEVs.text = _currentPokemon.Def_EVs.ToString();
        _spatkEVs.text = _currentPokemon.SpAtk_EVs.ToString();
        _spdefEVs.text = _currentPokemon.SpDef_EVs.ToString();
        _speEVs.text = _currentPokemon.Spe_EVs.ToString();
        _remainingEffortPoints.text = $"{_currentPokemon.RemainingEffortPoints}/<size=65%>508</size>";

        //--Calculated Stat at Level
        _hp.text = _currentPokemon.GetCalculatedStat( Stat.HP ).ToString();
        _atk.text = _currentPokemon.GetCalculatedStat( Stat.Attack ).ToString();
        _def.text = _currentPokemon.GetCalculatedStat( Stat.Defense ).ToString();
        _spatk.text = _currentPokemon.GetCalculatedStat( Stat.SpAttack ).ToString();
        _spdef.text = _currentPokemon.GetCalculatedStat( Stat.SpDefense ).ToString();
        _spe.text = _currentPokemon.GetCalculatedStat( Stat.Speed ).ToString();

        //--this needs to be a nature color setter
        var nature = NatureDB.Natures[_currentPokemon.Nature];
        List<Stat> stats = new(){ Stat.Attack, Stat.Defense, Stat.SpAttack, Stat.SpDefense, Stat.Speed };

        for( int i = 0; i < stats.Count; i++ )
        {
            var stat = stats[i];

            if( stat == nature.PositiveStat )
            {
                switch( stat )
                {
                    case Stat.Attack:
                        _atkBG.color = Color.red;
                    break;

                    case Stat.Defense:
                        _defBG.color = Color.red;
                    break;

                    case Stat.SpAttack:
                        _spatkBG.color = Color.red;
                    break;

                    case Stat.SpDefense:
                        _spdefBG.color = Color.red;
                    break;

                    case Stat.Speed:
                        _speBG.color = Color.red;
                    break;
                }
            }
            else if( stat == nature.NegativeStat )
            {
                switch( stat )
                {
                    case Stat.Attack:
                        _atkBG.color = Color.blue;
                    break;

                    case Stat.Defense:
                        _defBG.color = Color.blue;
                    break;

                    case Stat.SpAttack:
                        _spatkBG.color = Color.blue;
                    break;

                    case Stat.SpDefense:
                        _spdefBG.color = Color.blue;
                    break;

                    case Stat.Speed:
                        _speBG.color = Color.blue;
                    break;
                }
            }
            else
            {
                switch( stat )
                {
                    case Stat.Attack:
                        _atkBG.color = Color.white;
                    break;

                    case Stat.Defense:
                        _defBG.color = Color.white;
                    break;

                    case Stat.SpAttack:
                        _spatkBG.color = Color.white;
                    break;

                    case Stat.SpDefense:
                        _spdefBG.color = Color.white;
                    break;

                    case Stat.Speed:
                        _speBG.color = Color.white;
                    break;
                }
            }
        }
    }

    private void UpdateMoves()
    {
        for( int i = 0; i < _moveSlots.Length; i++ )
        {
            if( i < _currentPokemon.Moves.Count )
                _moveSlots[i].UpdateDisplay( _currentPokemon.Moves[i] );
            else
                _moveSlots[i].UpdateDisplay( null );
        }
    }
}
