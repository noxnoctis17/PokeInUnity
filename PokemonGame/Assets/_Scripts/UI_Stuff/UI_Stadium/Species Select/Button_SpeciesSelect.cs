using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
using System.Collections.Generic;
using TMPro;

public class Button_SpeciesSelect : Button_Basic
{
    [SerializeField] private Image _portrait;
    [SerializeField] private TextMeshProUGUI _species;
    [SerializeField] private TextMeshProUGUI _baseHP;
    [SerializeField] private TextMeshProUGUI _baseAtk;
    [SerializeField] private TextMeshProUGUI _baseDef;
    [SerializeField] private TextMeshProUGUI _baseSpAtk;
    [SerializeField] private TextMeshProUGUI _baseSpDef;
    [SerializeField] private TextMeshProUGUI _baseSpe;
    [SerializeField] private TextMeshProUGUI _type1Text;
    [SerializeField] private TextMeshProUGUI _type2Text;
    [SerializeField] private Image _type1Icon;
    [SerializeField] private Image _type2Icon;
    private PokemonSO _pokeSO;
    private UI_StadiumSpeciesSelect _speciesSelect;
    public RectTransform RectTransform { get; private set; }
    public float RectHeight { get; private set; }

    public void Setup( UI_StadiumSpeciesSelect speciesSelect, PokemonSO pokeSO )
    {
        RectTransform = GetComponent<RectTransform>();
        RectHeight = RectTransform.rect.height;

        _speciesSelect = speciesSelect;
        _pokeSO = pokeSO;

        _portrait.sprite = _pokeSO.Portrait_Normal;

        _species.text = _pokeSO.Species;
        _baseHP.SetText( $"{_pokeSO.MaxHP}" );
        _baseAtk.SetText( $"{_pokeSO.Attack}" );
        _baseDef.SetText( $"{_pokeSO.Defense}" );
        _baseSpAtk.SetText( $"{_pokeSO.SpAttack}" );
        _baseSpDef.SetText( $"{_pokeSO.SpDefense}" );
        _baseSpe.SetText( $"{_pokeSO.Speed}" );

        _type1Icon.sprite = CommonIconAtlas.TypeIcons[_pokeSO.Type1];
        _type1Text.SetText( $"{_pokeSO.Type1}" );

        if( _pokeSO.Type2 != PokemonType.None && _pokeSO.Type2 != _pokeSO.Type1 )
        {
            _type2Icon.sprite = CommonIconAtlas.TypeIcons[_pokeSO.Type2];
            _type2Text.SetText( $"{_pokeSO.Type2}" );
            _type2Icon.gameObject.SetActive( true );
            _type2Text.gameObject.SetActive( true );
        }
        else
        {
            _type2Icon.gameObject.SetActive( false );
            _type2Text.gameObject.SetActive( false );
        }
    }

    public override void OnSelect( BaseEventData baseEventData )
    {
        base.OnSelect( baseEventData );

        _speciesSelect.OnSelectionUpdated?.Invoke( this );
    }

    public override void OnSubmit( BaseEventData baseEventData )
    {
        base.OnSubmit( baseEventData );
        _speciesSelect.OnSpeciesChosen?.Invoke( _pokeSO );
    }

    public override void OnCancel( BaseEventData eventData )
    {
        base.OnCancel( eventData );
        _speciesSelect.OnSpeciesChosen?.Invoke( null );
    }
}
