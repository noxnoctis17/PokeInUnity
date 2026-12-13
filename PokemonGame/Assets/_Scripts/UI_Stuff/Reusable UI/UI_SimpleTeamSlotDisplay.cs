using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using TMPro;

public class UI_SimpleTeamSlotDisplay : MonoBehaviour
{
    [Header( "Slot Colors" )]
    [SerializeField] private Image _bg;
    [SerializeField] private Image _trim;

    [Header( "Text Fields" )]
    [SerializeField] private TextMeshProUGUI _pokemonName;
    [SerializeField] private TextMeshProUGUI _abilityName;
    [SerializeField] private TextMeshProUGUI _natureName;
    [SerializeField] private TextMeshProUGUI _itemName;

    [Header( "Image/Icon Fields" )]
    [SerializeField] private Image _type1Icon;
    [SerializeField] private Image _type2Icon;
    [SerializeField] private Image _itemIcon;
    [SerializeField] private Image _pokemonSprite;
    [SerializeField] private Image _ballIcon;
    [SerializeField] private Image _genderIcon;
    [SerializeField] private Image _shinyIcon;

    public void UpdateDisplay( TrainerPokemon pokemon )
    {
        UpdateDisplayColors( pokemon );

        _pokemonName.text = pokemon.NickName;
        _abilityName.text = ExtensionMethods.Nicify( pokemon.Ability.ToString() );
        _natureName.text = pokemon.Nature.ToString();
        _itemName.text = pokemon.Item != null ? pokemon.Item.Name : "-";

        _type1Icon.sprite = CommonIconAtlas.TypeIcons[pokemon.PokeSO.Type1];
        _type1Icon.gameObject.SetActive( true );

        if( pokemon.PokeSO.Type2 != PokemonType.None && pokemon.PokeSO.Type2 != pokemon.PokeSO.Type1 )
        {
            _type2Icon.sprite = CommonIconAtlas.TypeIcons[pokemon.PokeSO.Type2];
            _type2Icon.gameObject.SetActive( true );
        }
        else
        {
            _type2Icon.gameObject.SetActive( false );
            _type2Icon.sprite = null;
        }

        if( pokemon.Item != null )
        {
            _itemIcon.sprite = pokemon.Item.Icon;
            _itemIcon.gameObject.SetActive( true );
        }
        else
        {
            _itemIcon.gameObject.SetActive( false );
            _itemIcon.sprite = null;
        }

        _pokemonSprite.sprite = pokemon.PokeSO.IdleDownSprites[0];
        _pokemonSprite.gameObject.SetActive( true );

        _ballIcon.sprite = PokeBallIconAtlas.PokeBallIcons[pokemon.Ball];
        _ballIcon.gameObject.SetActive( true );

        _genderIcon.sprite = CommonIconAtlas.GenderIcons[pokemon.Gender];
        _genderIcon.gameObject.SetActive( true );
        
        if( pokemon.Shiny )
            _shinyIcon.gameObject.SetActive( true );
        else
            _shinyIcon.gameObject.SetActive( false );
    }

    public void UpdateDisplayColors( TrainerPokemon pokemon )
    {
        var typeColors = TypeColorsDB.GetTypeColors( pokemon.PokeSO.Type1, pokemon.PokeSO.Type2 );

        _bg.color = typeColors.Primary;
        _trim.color = typeColors.Secondary;
    }

    public void UpdateDisplay( Pokemon pokemon )
    {
        var typeColors = TypeColorsDB.GetTypeColors( pokemon.PokeSO.Type1, pokemon.PokeSO.Type2 );

        _bg.color = typeColors.Primary;
        _trim.color = typeColors.Secondary;

        _pokemonName.text = pokemon.NickName;
        _abilityName.text = ExtensionMethods.Nicify( pokemon.Ability.ToString() );
        _natureName.text = pokemon.CurrentNature.ToString();
        _itemName.text = pokemon.HeldItem != null ? pokemon.HeldItem.Name : "-";

        _type1Icon.sprite = CommonIconAtlas.TypeIcons[pokemon.PokeSO.Type1];
        _type1Icon.gameObject.SetActive( true );

        if( pokemon.PokeSO.Type2 != PokemonType.None && pokemon.PokeSO.Type2 != pokemon.PokeSO.Type1 )
        {
            _type2Icon.sprite = CommonIconAtlas.TypeIcons[pokemon.PokeSO.Type2];
            _type2Icon.gameObject.SetActive( true );
        }
        else
        {
            _type2Icon.gameObject.SetActive( false );
            _type2Icon.sprite = null;
        }

        if( pokemon.HeldItem != null )
        {
            _itemIcon.sprite = pokemon.HeldItem.Icon;
            _itemIcon.gameObject.SetActive( true );
        }
        else
        {
            _itemIcon.gameObject.SetActive( false );
            _itemIcon.sprite = null;
        }

        _pokemonSprite.sprite = pokemon.PokeSO.IdleDownSprites[0];
        _pokemonSprite.gameObject.SetActive( true );

        _ballIcon.sprite = PokeBallIconAtlas.PokeBallIcons[pokemon.CurrentBall];
        _ballIcon.gameObject.SetActive( true );

        _genderIcon.sprite = CommonIconAtlas.GenderIcons[pokemon.Gender];
        _genderIcon.gameObject.SetActive( true );
    }

    public void ClearSlot()
    {
        _bg.color = Color.grey;
        _trim.color = Color.grey;

        _pokemonName.text = "";
        _abilityName.text = "";
        _natureName.text = "";
        _itemName.text = "";

        _type1Icon.gameObject.SetActive( false );
        _type1Icon.sprite = null;
        _type2Icon.gameObject.SetActive( false );
        _type2Icon.sprite = null;

        _itemIcon.gameObject.SetActive( false );
        _itemIcon.sprite = null;

        _pokemonSprite.gameObject.SetActive( false );
        _pokemonSprite.sprite = null;

        _ballIcon.gameObject.SetActive( false );
        _ballIcon.sprite = null;

        _genderIcon.gameObject.SetActive( false );
        _genderIcon.sprite = null;

        _shinyIcon.gameObject.SetActive( false );
    }
}
