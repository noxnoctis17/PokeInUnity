using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System;

[Serializable]
public class UI_QuickPokemonSummary
{
    [SerializeField] private UI_PokemonScreen _partyScreen;

    [Header( "Animator" )]
    [SerializeField] private SimpleAnimator _simpleAnimator;

    [Header( "---Pokemon Information---" )]
    [Header( "Basic Info" )]
    [SerializeField] private TextMeshProUGUI _name;
    [SerializeField] private Image _genderIcon;
    [SerializeField] private Image _type1Icon;
    [SerializeField] private Image _type2Icon;
    [SerializeField] private TextMeshProUGUI _type1Text;
    [SerializeField] private TextMeshProUGUI _type2Text;
    [SerializeField] private Image _pokemonSprite;
    [SerializeField] private Image _shinyIcon;
    [SerializeField] private Image _ballIcon;
    [SerializeField] private TextMeshProUGUI _natureText;
    [SerializeField] private TextMeshProUGUI _abilityText;
    [SerializeField] private Image _heldItemIcon;
    [SerializeField] private TextMeshProUGUI _heldItemText;
    [SerializeField] private Image _statusIcon;

    [Header( "Stat Values")]
    [SerializeField] private TextMeshProUGUI _hpText;
    [SerializeField] private TextMeshProUGUI _atkText;
    [SerializeField] private TextMeshProUGUI _defText;
    [SerializeField] private TextMeshProUGUI _spatkText;
    [SerializeField] private TextMeshProUGUI _spdefText;
    [SerializeField] private TextMeshProUGUI _speText;

    [Header( "Stat Effort Points" )]
    [SerializeField] private TextMeshProUGUI _hpEV;
    [SerializeField] private TextMeshProUGUI _atkEV;
    [SerializeField] private TextMeshProUGUI _defEV;
    [SerializeField] private TextMeshProUGUI _spatkEV;
    [SerializeField] private TextMeshProUGUI _spdefEV;
    [SerializeField] private TextMeshProUGUI _speEV;

    [Header( "Exp & Effort Points" )]
    [SerializeField] private TextMeshProUGUI _expText;
    [SerializeField] private TextMeshProUGUI _epText;
    [SerializeField] private Slider _expBar;

    [Header( "Moves")]
    [SerializeField] private List<UI_DetailedMoveDisplay> _moveDispay;

    public void UpdateDisplay( PokemonDetailsSnapshot pokemon )
    {
        _simpleAnimator.SetSpriteSheet( pokemon.PokeSO.IdleDownSprites );

        _name.text = pokemon.Nickname;
        _genderIcon.sprite = CommonIconAtlas.GenderIcons[pokemon.Gender];

        _type1Icon.sprite = CommonIconAtlas.TypeIcons[pokemon.PokeSO.Type1];
        _type1Text.text = $"{pokemon.PokeSO.Type1}";
        _type1Icon.gameObject.SetActive( true );

        if( pokemon.PokeSO.Type2 != PokemonType.None && pokemon.PokeSO.Type2 != pokemon.PokeSO.Type1 )
        {
            _type2Icon.sprite = CommonIconAtlas.TypeIcons[pokemon.PokeSO.Type2];
            _type2Text.text = $"{pokemon.PokeSO.Type2}";
            _type2Icon.gameObject.SetActive( true );
        }
        else
        {
            _type2Icon.gameObject.SetActive( false );
            _type2Icon.sprite = null;
            _type2Text.text = "";
        }

        _ballIcon.sprite = PokeBallIconAtlas.PokeBallIcons[pokemon.Ball];
        _ballIcon.gameObject.SetActive( true );

        UpdateMoves( pokemon.Moves );
        
        _shinyIcon.gameObject.SetActive( pokemon.Shiny );

        _natureText.text = $"{pokemon.Nature}";
        _abilityText.text = AbilityDB.Abilities[pokemon.Ability].Name;

        if( pokemon.Item != null )
        {
            _heldItemIcon.sprite = pokemon.Item.Icon;
            _heldItemText.text = pokemon.Item.Name;
            _heldItemIcon.gameObject.SetActive( true );
        }
        else
        {
            _heldItemIcon.gameObject.SetActive( false );
            _heldItemIcon.sprite = null;
            _heldItemText.text = "";
        }

        if( pokemon.SevereStatus != SevereConditionID.None )
        {
            _statusIcon.sprite = StatusIconAtlas.StatusIcons[pokemon.SevereStatus].Icon;
            _statusIcon.gameObject.SetActive( true );
        }
        else
        {
            _statusIcon.gameObject.SetActive( false );
            _statusIcon.sprite = null;
        }

        _hpText.text = $"{pokemon.HP}";
        _atkText.text = $"{pokemon.Atk}";
        _defText.text = $"{pokemon.Def}";
        _spatkText.text = $"{pokemon.SpAtk}";
        _spdefText.text = $"{pokemon.SpDef}";
        _speText.text = $"{pokemon.Spe}";

        _hpEV.text = $"{pokemon.HPEV}";
        _atkEV.text = $"{pokemon.AtkEV}";
        _defEV.text = $"{pokemon.DefEV}";
        _spatkEV.text = $"{pokemon.SpAtkEV}";
        _spdefEV.text = $"{pokemon.SpDefEV}";
        _speEV.text = $"{pokemon.SpeEV}";

        _expText.text = $"{pokemon.Exp}";
        _epText.text = $"{pokemon.RemainingEffortPoints}";

        _expBar.maxValue = pokemon.PokeSO.GetExpForLevel( pokemon.Level );
        _expBar.value = pokemon.Exp;
    }

    private void UpdateMoves( List<Move> moves )
    {
        for( int i = 0; i < _moveDispay.Count; i++ )
        {
            if( i < moves.Count )
                _moveDispay[i].UpdateDisplay( moves[i].MoveSO, moves[i].PP );
            else
                _moveDispay[i].ClearSlot();
        }
    }

    public void SetExp( Pokemon pokemon )
    {
        if( _expBar == null )
            return;

        float normalizedExp = GetNormalizedExp( pokemon );
        _expBar.maxValue = pokemon.PokeSO.GetExpForLevel( pokemon.Level );
        _expBar.value = normalizedExp;
    }

    private float GetNormalizedExp( Pokemon pokemon )
    {
        int currentLevelExp = pokemon.PokeSO.GetExpForLevel( pokemon.Level );
        int nextLevelExp = pokemon.PokeSO.GetExpForLevel( pokemon.Level + 1 );

        float normalizedExp = (float)( pokemon.Exp - currentLevelExp ) / ( nextLevelExp - currentLevelExp );

        return Mathf.Clamp01( normalizedExp );
    }

    public void UpdateStats( Pokemon pokemon )
    {
        _hpText.text        = $"{pokemon.Stats[Stat.HP]}";
        _atkText.text       = $"{pokemon.Stats[Stat.Attack]}";
        _defText.text       = $"{pokemon.Stats[Stat.Defense]}";
        _spatkText.text     = $"{pokemon.Stats[Stat.SpAttack]}";
        _spdefText.text     = $"{pokemon.Stats[Stat.SpDefense]}";
        _speText.text       = $"{pokemon.Stats[Stat.Speed]}";
    }

    public void UpdateEVs( Pokemon pokemon )
    {
        _hpEV.text        = $"{pokemon.HP_EVs}";
        _atkEV.text       = $"{pokemon.ATK_EVs}";
        _defEV.text       = $"{pokemon.DEF_EVs}";
        _spatkEV.text     = $"{pokemon.SPATK_EVs}";
        _spdefEV.text     = $"{pokemon.SPDEF_EVs}";
        _speEV.text       = $"{pokemon.SPE_EVs}";

        _epText.text = $"{pokemon.RemainingEffortPoints}/{pokemon.GainedEffortPoints}";
    }

    public void Clear()
    {
        _shinyIcon.gameObject.SetActive( false );

        _natureText.text = $"";
        _abilityText.text = "";

        _heldItemIcon.gameObject.SetActive( false );
        _heldItemIcon.sprite = null;
        _heldItemText.text = "";

        _statusIcon.gameObject.SetActive( false );
        _statusIcon.sprite = null;

        _hpText.text = $"";
        _atkText.text = $"";
        _defText.text = $"";
        _spatkText.text = $"";
        _spdefText.text = $"";
        _speText.text = $"";

        _hpEV.text = $"";
        _atkEV.text = $"";
        _defEV.text = $"";
        _spatkEV.text = $"";
        _spdefEV.text = $"";
        _speEV.text = $"";

        _expText.text = $"";
        _epText.text = $"";

        _expBar.maxValue = 0;
        _expBar.value = 0;

        for( int i = 0; i < _moveDispay.Count; i++ )
            _moveDispay[i].ClearSlot();
    }
}

public struct PokemonDetailsSnapshot
{
    //--Basic Details
    public PokemonSO PokeSO;
    public string Species;
    public string Nickname;
    public int DexNo;
    public int Level;
    public Gender Gender;
    public PokeBallType Ball;
    public bool Shiny;

    public NatureID Nature;
    public AbilityID Ability;
    public ItemSO Item;

    //--Status Condition
    public SevereConditionID SevereStatus;

    //--Moves
    public List<Move> Moves;
    public List<MoveSO> MoveSOs;

    //--Stats
    public int HP;
    public int Atk;
    public int Def;
    public int SpAtk;
    public int SpDef;
    public int Spe;

    public int HPEV;
    public int AtkEV;
    public int DefEV;
    public int SpAtkEV;
    public int SpDefEV;
    public int SpeEV;

    public int Exp;
    public int RemainingEffortPoints;
}
