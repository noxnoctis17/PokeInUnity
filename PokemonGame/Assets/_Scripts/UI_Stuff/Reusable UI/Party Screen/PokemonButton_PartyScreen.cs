using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class PokemonButton_PartyScreen : PokemonButton
{
    [SerializeField] private UI_PokemonScreen _partyScreen;
    
    public override void OnSubmit( BaseEventData eventData )
    {
        base.OnSubmit( eventData );
        _partyScreen.OnSubmit( eventData, this );
    }

    public override void OnSelect( BaseEventData eventData )
    {
        base.OnSelect( eventData );
        _partyScreen.OnSelect( eventData, this );
    }

    public override void OnDeselect( BaseEventData eventData )
    {
        base.OnDeselect( eventData );
        _partyScreen.OnDeselect( eventData, this );
    }

    public override void OnCancel( BaseEventData eventData )
    {
        _partyScreen.OnCancel( eventData, this );
    }

    public void CloseContextMenu()
    {
        if( _partyScreen.MenuManager.CurrentState == _partyScreen )
            _partyScreen.MenuManager.Pop();
    }
}
