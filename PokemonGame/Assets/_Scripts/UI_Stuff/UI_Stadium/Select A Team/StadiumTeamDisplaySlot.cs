using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
using System.Collections.Generic;
using TMPro;
using DG.Tweening;

public class StadiumTeamDisplaySlot : MonoBehaviour
{

    [Header( "Slot Colors" )]
    [SerializeField] private Image _bg;
    [SerializeField] private Image _trim;

    [Header( "Text Fields" )]
    [SerializeField] private TextMeshProUGUI _pokemonName;
    [SerializeField] private TextMeshProUGUI _abilityName;
    [SerializeField] private TextMeshProUGUI _natureName;
    [SerializeField] private TextMeshProUGUI _itemName;
    [SerializeField] private TextMeshProUGUI _moveName_1;
    [SerializeField] private TextMeshProUGUI _moveName_2;
    [SerializeField] private TextMeshProUGUI _moveName_3;
    [SerializeField] private TextMeshProUGUI _moveName_4;
    
    [Header( "Image/Icon Fields" )]
    [SerializeField] private Image _type1Icon;
    [SerializeField] private Image _type2Icon;
    [SerializeField] private Image _itemIcon;
    [SerializeField] private Image _speciesPortrait;
    [SerializeField] private Image _ballIcon;
    [SerializeField] private Image _moveIcon_1;
    [SerializeField] private Image _moveIcon_2;
    [SerializeField] private Image _moveIcon_3;
    [SerializeField] private Image _moveIcon_4;

    [Header( "Stats" )]
    [Header( "HP" )]
    [SerializeField] private TextMeshProUGUI _hpEV;
    [SerializeField] private TextMeshProUGUI _hpIV;
    [SerializeField] private TextMeshProUGUI _hpValue;

    [Header( "Attack" )]
    [SerializeField] private TextMeshProUGUI _atkEV;
    [SerializeField] private TextMeshProUGUI _atkIV;
    [SerializeField] private TextMeshProUGUI _atkValue;

    [Header( "Defense" )]
    [SerializeField] private TextMeshProUGUI _defEV;
    [SerializeField] private TextMeshProUGUI _defIV;
    [SerializeField] private TextMeshProUGUI _defValue;

    [Header( "Special Attack" )]
    [SerializeField] private TextMeshProUGUI _spatkEV;
    [SerializeField] private TextMeshProUGUI _spatkIV;
    [SerializeField] private TextMeshProUGUI _spatkValue;

    [Header( "Special Defense" )]
    [SerializeField] private TextMeshProUGUI _spdefEV;
    [SerializeField] private TextMeshProUGUI _spdefIV;
    [SerializeField] private TextMeshProUGUI _spdefValue;

    [Header( "Speed" )]
    [SerializeField] private TextMeshProUGUI _speEV;
    [SerializeField] private TextMeshProUGUI _speIV;
    [SerializeField] private TextMeshProUGUI _speValue;

    public async Awaitable FadeCardTo( float endValue, float duration )
    {
        var sequence = DOTween.Sequence();

        sequence.Join( _pokemonName.DOFade( endValue, duration ) );
        sequence.Join( _abilityName.DOFade( endValue, duration ) );
        sequence.Join( _itemName.DOFade( endValue, duration ) );
        sequence.Join( _moveName_1.DOFade( endValue, duration ) );
        sequence.Join( _moveName_2.DOFade( endValue, duration ) );
        sequence.Join( _moveName_3.DOFade( endValue, duration ) );
        sequence.Join( _moveName_4.DOFade( endValue, duration ) );
        sequence.Join( _type1Icon.DOFade( endValue, duration ) );
        sequence.Join( _type2Icon.DOFade( endValue, duration ) );
        sequence.Join( _itemIcon.DOFade( endValue, duration ) );
        sequence.Join( _speciesPortrait.DOFade( endValue, duration ) );
        sequence.Join( _ballIcon.DOFade( endValue, duration ) );
        sequence.Join( _moveIcon_1.DOFade( endValue, duration ) );
        sequence.Join( _moveIcon_2.DOFade( endValue, duration ) );
        sequence.Join( _moveIcon_3.DOFade( endValue, duration ) );
        sequence.Join( _moveIcon_4.DOFade( endValue, duration ) );

        sequence.Join( _hpEV.DOFade( endValue, duration ) );
        sequence.Join( _hpIV.DOFade( endValue, duration ) );
        sequence.Join( _hpValue.DOFade( endValue, duration ) );
        sequence.Join( _atkEV.DOFade( endValue, duration ) );
        sequence.Join( _atkIV.DOFade( endValue, duration ) );
        sequence.Join( _atkValue.DOFade( endValue, duration ) );
        sequence.Join( _defEV.DOFade( endValue, duration ) );
        sequence.Join( _defIV.DOFade( endValue, duration ) );
        sequence.Join( _defValue.DOFade( endValue, duration ) );
        sequence.Join( _spatkEV.DOFade( endValue, duration ) );
        sequence.Join( _spatkIV.DOFade( endValue, duration ) );
        sequence.Join( _spatkValue.DOFade( endValue, duration ) );
        sequence.Join( _spdefEV.DOFade( endValue, duration ) );
        sequence.Join( _spdefIV.DOFade( endValue, duration ) );
        sequence.Join( _spdefValue.DOFade( endValue, duration ) );
        sequence.Join( _speEV.DOFade( endValue, duration ) );
        sequence.Join( _speIV.DOFade( endValue, duration ) );
        sequence.Join( _speValue.DOFade( endValue, duration ) );

        await sequence.AsyncWaitForCompletion();
    }

    public void UpdateCard( TrainerPokemon pokemon )
    {
        _bg.color = TypeColorsDB.GetTypeColors( pokemon.PokeSO.Type1, pokemon.PokeSO.Type2 ).Primary;
        _trim.color = TypeColorsDB.GetTypeColors( pokemon.PokeSO.Type1, pokemon.PokeSO.Type2 ).Secondary;

        //--Basic Species Info
        _pokemonName.text = string.IsNullOrEmpty( pokemon.NickName ) ? pokemon.PokeSO.Species : pokemon.NickName;
        _abilityName.text = $"{pokemon.Ability}";
        _natureName.text = $"{pokemon.Nature}";
        _type1Icon.sprite = CommonIconAtlas.TypeIcons[pokemon.PokeSO.Type1];
        _type2Icon.sprite = pokemon.PokeSO.Type2 != pokemon.PokeSO.Type1 ? CommonIconAtlas.TypeIcons[pokemon.PokeSO.Type2] : null;
        _ballIcon.sprite = PokeBallIconAtlas.PokeBallIcons[pokemon.Ball];
        _speciesPortrait.sprite = pokemon.PokeSO.IdleDownSprites[0];

        //--Item
        _itemName.text = $"{pokemon.Item?.Name}";
        _itemIcon.sprite = pokemon.Item?.Icon;

        //--Moves
        _moveName_1.text = pokemon.Moves[0]?.Name;
        _moveName_2.text = pokemon.Moves[1]?.Name;
        _moveName_3.text = pokemon.Moves[2]?.Name;
        _moveName_4.text = pokemon.Moves[3]?.Name;

        _moveIcon_1.sprite = pokemon.Moves[0] != null ? CommonIconAtlas.TypeIcons[pokemon.Moves[0].Type] : null;
        _moveIcon_2.sprite = pokemon.Moves[1] != null ? CommonIconAtlas.TypeIcons[pokemon.Moves[1].Type] : null;
        _moveIcon_3.sprite = pokemon.Moves[2] != null ? CommonIconAtlas.TypeIcons[pokemon.Moves[2].Type] : null;
        _moveIcon_4.sprite = pokemon.Moves[3] != null ? CommonIconAtlas.TypeIcons[pokemon.Moves[3].Type] : null;

        _hpEV.text = $"{pokemon.HP_EVs}";
        _hpIV.text = "31";
        _hpValue.text = $"{pokemon.GetCalculatedStat( Stat.HP )}";

        _atkEV.text = $"{pokemon.Atk_EVs}";
        _atkIV.text = "31";
        _atkValue.text = $"{pokemon.GetCalculatedStat( Stat.Attack )}";

        _defEV.text = $"{pokemon.Def_EVs}";
        _defIV.text = "31";
        _defValue.text = $"{pokemon.GetCalculatedStat( Stat.Defense )}";

        _spatkEV.text = $"{pokemon.SpAtk_EVs}";
        _spatkIV.text = "31";
        _spatkValue.text = $"{pokemon.GetCalculatedStat( Stat.SpAttack )}";

        _spdefEV.text = $"{pokemon.SpDef_EVs}";
        _spdefIV.text = "31";
        _spdefValue.text = $"{pokemon.GetCalculatedStat( Stat.SpDefense )}";

        _speEV.text = $"{pokemon.Spe_EVs}";
        _speIV.text = "31";
        _speValue.text = $"{pokemon.GetCalculatedStat( Stat.Speed )}";

        SetVisualElementsActive( true );
    }

    public void ClearSlot()
    {
        SetVisualElementsActive( false );

        _bg.color = Color.grey;
        _trim.color = Color.grey;

        _pokemonName.text = "";
        _abilityName.text = "";
        _natureName.text = "";
        _itemName.text = "";

        _type1Icon.sprite = null;
        _type2Icon.sprite = null;

        _itemIcon.sprite = null;

        _speciesPortrait.sprite = null;

        _ballIcon.sprite = null;

        // _genderIcon.gameObject.SetActive( false );
        // _genderIcon.sprite = null;

        // _shinyIcon.gameObject.SetActive( false );

        _moveName_1.text = "";
        _moveName_2.text = "";
        _moveName_3.text = "";
        _moveName_4.text = "";

        _moveIcon_1.sprite = null;
        _moveIcon_2.sprite = null;
        _moveIcon_3.sprite = null;
        _moveIcon_4.sprite = null;

        _hpEV.text = $"";
        _hpIV.text = "";
        _hpValue.text = $"";

        _atkEV.text = $"";
        _atkIV.text = "";
        _atkValue.text = $"";

        _defEV.text = $"";
        _defIV.text = "";
        _defValue.text = $"";

        _spatkEV.text = $"";
        _spatkIV.text = "";
        _spatkValue.text = $"";

        _spdefEV.text = $"";
        _spdefIV.text = "";
        _spdefValue.text = $"";

        _speEV.text = $"";
        _speIV.text = "";
        _speValue.text = $"";
    }

    private void SetVisualElementsActive( bool value )
    {
        _pokemonName.gameObject.SetActive( value );
        _abilityName.gameObject.SetActive( value );
        _natureName.gameObject.SetActive( value );
        _type1Icon.gameObject.SetActive( value );
        _type2Icon.gameObject.SetActive( value );
        _ballIcon.gameObject.SetActive( value );
        _speciesPortrait.gameObject.SetActive( value );

        _itemName.gameObject.SetActive( value );
        _itemIcon.gameObject.SetActive( value );

        _moveName_1.gameObject.SetActive( value );
        _moveName_2.gameObject.SetActive( value );
        _moveName_3.gameObject.SetActive( value );
        _moveName_4.gameObject.SetActive( value );

        _moveIcon_1.gameObject.SetActive( value );
        _moveIcon_2.gameObject.SetActive( value );
        _moveIcon_3.gameObject.SetActive( value );
        _moveIcon_4.gameObject.SetActive( value );

        _hpEV.gameObject.SetActive( value );
        _hpIV.gameObject.SetActive( value );
        _hpValue.gameObject.SetActive( value );

        _atkEV.gameObject.SetActive( value );
        _atkIV.gameObject.SetActive( value );
        _atkValue.gameObject.SetActive( value );

        _defEV.gameObject.SetActive( value );
        _defIV.gameObject.SetActive( value );
        _defValue.gameObject.SetActive( value );

        _spatkEV.gameObject.SetActive( value );
        _spatkIV.gameObject.SetActive( value );
        _spatkValue.gameObject.SetActive( value );

        _spdefEV.gameObject.SetActive( value );
        _spdefIV.gameObject.SetActive( value );
        _spdefValue.gameObject.SetActive( value );

        _speEV.gameObject.SetActive( value );
        _speIV.gameObject.SetActive( value );
        _speValue.gameObject.SetActive( value );
    }
}
