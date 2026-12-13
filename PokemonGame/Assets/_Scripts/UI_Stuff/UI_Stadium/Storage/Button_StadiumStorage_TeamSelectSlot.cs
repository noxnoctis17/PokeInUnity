using UnityEngine;
using UnityEngine.EventSystems;
using System;

public class Button_StadiumStorage_TeamSelectSlot : Button_Basic
{
    private UI_StadiumStorage _storageScreen;
    private UI_StadiumStorage_SelectForTeamState _selectForTeamState;
    [SerializeField] private RectTransform _rect;
    [SerializeField] private UI_SimpleTeamSlotDisplay _teamSlotDisplay;
    public RectTransform Rect => _rect;
    public TrainerPokemon PokemonInSlot { get; private set; }
    public event Action<Button_StadiumStorage_TeamSelectSlot> OnTeamSlotSelected;
    
    public void Setup( UI_StadiumStorage storageScreen, UI_StadiumStorage_SelectForTeamState selectState, TrainerPokemon pokemon )
    {
        _storageScreen = storageScreen;
        _selectForTeamState = selectState;

        if( pokemon != null )
            SetSlot( pokemon );
        else
            _teamSlotDisplay.ClearSlot();
    }

    public void SetSlot( TrainerPokemon pokemon )
    {
        PokemonInSlot = pokemon;
        UpdateDisplay( PokemonInSlot );
    }

    private void UpdateDisplay( TrainerPokemon pokemon )
    {
        _teamSlotDisplay.UpdateDisplay( pokemon );
    }

    public void ClearSlot()
    {
        _teamSlotDisplay.ClearSlot();
        PokemonInSlot = null;
    }

    public override void OnSubmit( BaseEventData baseEventData )
    {
        base.OnSubmit( baseEventData );

        if( PokemonInSlot == null )
            return;

        _selectForTeamState.OpenContextMenu( this );
    }

    public override void OnSelect( BaseEventData baseEventData )
    {
        base.OnSelect( baseEventData );
        OnTeamSlotSelected?.Invoke( this );
    }
}
