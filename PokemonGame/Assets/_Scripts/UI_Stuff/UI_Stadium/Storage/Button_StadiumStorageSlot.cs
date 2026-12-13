using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public class Button_StadiumStorageSlot : Button_Basic
{
    private UI_StadiumStorage _storageScreen;
    [SerializeField] private Image _pokemonSprite;
    [SerializeField] private StorageSlot _slot;
    [SerializeField] private RectTransform _rect;
    [SerializeField] private Image _illegalIcon;
    private readonly Color _transparent = new( 1f, 1f, 1f, 0f );
    private readonly Color _opaque = new( 1f, 1f, 1f, 1f );
    private bool _isLegal;
    public RectTransform Rect => _rect;
    public StorageSlot AssignedSlot => _slot;
    public event Action<Button_StadiumStorageSlot> OnSlotSelected;

    private void OnDisable()
    {
        _storageScreen.OnSelectForTeamStateEntered -= CheckForTeamLegality;
        _storageScreen.OnSelectForTeamStateExited -= DisableIllegalIcon;
    }
    
    public void Setup( UI_StadiumStorage storageScreen )
    {
        _storageScreen = storageScreen;
        _illegalIcon.gameObject.SetActive( false );

        _storageScreen.OnSelectForTeamStateEntered += CheckForTeamLegality;
        _storageScreen.OnSelectForTeamStateExited += DisableIllegalIcon;
    }

    public override void OnSelect( BaseEventData baseEventData )
    {
        base.OnSelect( baseEventData );
        OnSlotSelected?.Invoke( this );
    }

    public override void OnSubmit( BaseEventData baseEventData )
    {
        base.OnSubmit( baseEventData );

        switch( _storageScreen.MenuState )
        {
            case StorageMenuState.Base:

                if( _slot.CurrentPokemonID == StorageSlot.NO_POKEMON )
                    return;

                _storageScreen.OpenContextMenu( this );

            break;

            case StorageMenuState.Move:

                _storageScreen.MoveState.TryPlacePokemon();

            break;

            case StorageMenuState.SelectForTeam:

                if( _slot.CurrentPokemonID == StorageSlot.NO_POKEMON )
                    return;

                if( !_isLegal )
                {
                    DialogueManager.Instance.PlaySystemMessage( $"This Pokemon cannot be added to a team! Please check its training!" );
                    return;
                }

                _storageScreen.SelectForTeamState.AddPokemonToCurrentTeam( _storageScreen.Storage.GetPokemonByID( _slot.CurrentPokemonID ) );

            break;

            case StorageMenuState.SwapForTeam:

                if( _slot.CurrentPokemonID == StorageSlot.NO_POKEMON )
                    return;

                if( !_isLegal )
                {
                    DialogueManager.Instance.PlaySystemMessage( $"This Pokemon cannot be added to a team! Please check its training!" );
                    return;
                }

                var removePokemon = _storageScreen.SelectForTeamState.PokemonHighlightedForSwap;
                var addPokemon = _storageScreen.Storage.GetPokemonByID( _slot.CurrentPokemonID );

                _storageScreen.SelectForTeamState.SwapPokemonInSlot( removePokemon, addPokemon );
                _storageScreen.ReturnToSelectForTeamState();

            break;
        }
    }

    public override void OnCancel( BaseEventData eventData )
    {
        base.OnCancel( eventData );
        _storageScreen.CloseContextMenu();
    }

    public void UpdateButton( StorageSlot slot )
    {
        _slot = slot;

        if( _slot.CurrentPokemonID != StorageSlot.NO_POKEMON )
        {
            var pokemon = _storageScreen.Storage.GetPokemonByID( slot.CurrentPokemonID );
            _pokemonSprite.sprite = pokemon.PokeSO.IdleDownSprites[0];
            _pokemonSprite.color = _opaque;
        }
        else
        {
            _pokemonSprite.color = _transparent;
            _pokemonSprite.sprite = null;
        }

        if( _storageScreen.MenuState == StorageMenuState.SelectForTeam )
            CheckForTeamLegality();
    }

    private void DisableIllegalIcon()
    {
        _illegalIcon.gameObject.SetActive( false );
    }

    private void CheckForTeamLegality()
    {
        if( _slot.CurrentPokemonID == StorageSlot.NO_POKEMON )
        {
            DisableIllegalIcon();
            return;
        }

        var pokemon = _storageScreen.Storage.GetPokemonByID( _slot.CurrentPokemonID );
        
        if( CheckForMoveLegality( pokemon ) )
        {
            _isLegal = true;
            _illegalIcon.gameObject.SetActive( false );
        }
        else
        {
            _isLegal = false;
            _illegalIcon.gameObject.SetActive( true );
        }
    }

    private bool CheckForMoveLegality( TrainerPokemon pokemon )
    {
        return pokemon.Moves.Count > 0;
    }
}
