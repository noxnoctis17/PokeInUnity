using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
using System.Collections.Generic;
using TMPro;
using DG.Tweening;
using System.Reflection;

public class StadiumTeamDisplaySlot : MonoBehaviour
{

    [Header( "Slot Colors" )]
    [SerializeField] private Image _bg;
    [SerializeField] private Image _trim;

    [Header( "Text Fields" )]
    [SerializeField] private TextMeshProUGUI _pokemonName;
    [SerializeField] private TextMeshProUGUI _abilityName;
    [SerializeField] private TextMeshProUGUI _natureText;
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

    private async void OnEnable()
    {
        // await FadeCardTo( 0f, 0f );
    }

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
        _abilityName.text = $"{pokemon.AbilityID}";
        _natureText.text = $"{pokemon.Nature}";
        _type1Icon.sprite = TypeIconAtlas.TypeIcons[pokemon.PokeSO.Type1];
        _type2Icon.sprite = pokemon.PokeSO.Type2 != pokemon.PokeSO.Type1 ? TypeIconAtlas.TypeIcons[pokemon.PokeSO.Type2] : null;
        _ballIcon.sprite = PokeBallIconAtlas.PokeBallIcons[pokemon.Ball];
        _speciesPortrait.sprite = pokemon.PokeSO.IdleDownSprites[0];

        //--Item
        _itemName.text = $"{pokemon.HeldItem?.ItemName}";
        _itemIcon.sprite = pokemon.HeldItem?.Icon;

        //--Moves
        _moveName_1.text = pokemon.Moves[0]?.Name;
        _moveName_2.text = pokemon.Moves[1]?.Name;
        _moveName_3.text = pokemon.Moves[2]?.Name;
        _moveName_4.text = pokemon.Moves[3]?.Name;

        _moveIcon_1.sprite = pokemon.Moves[0] != null ? TypeIconAtlas.TypeIcons[pokemon.Moves[0].Type] : null;
        _moveIcon_2.sprite = pokemon.Moves[1] != null ? TypeIconAtlas.TypeIcons[pokemon.Moves[1].Type] : null;
        _moveIcon_3.sprite = pokemon.Moves[2] != null ? TypeIconAtlas.TypeIcons[pokemon.Moves[2].Type] : null;
        _moveIcon_4.sprite = pokemon.Moves[3] != null ? TypeIconAtlas.TypeIcons[pokemon.Moves[3].Type] : null;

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
    }
}
