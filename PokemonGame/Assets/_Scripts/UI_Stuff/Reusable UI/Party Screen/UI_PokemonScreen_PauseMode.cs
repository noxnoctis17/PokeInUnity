using UnityEngine;
using UnityEngine.EventSystems;

public class UI_PokemonScreen_PauseMode : MonoBehaviour
{
    [SerializeField] private UI_PauseMenu _pauseMenu;
    [SerializeField] private UI_PokemonScreen _partyScreen;

    public void OnSubmit( BaseEventData baseEventData, PokemonButton button )
    {
        if( _partyScreen.IsSwitchingPokemon )
        {
            if( button.Pokemon == _partyScreen.ContextMenu.ContextPokemon )
            {
                DialogueManager.Instance.PlaySystemMessage( $"You have to select a different Pokemon!", true );
                return;
            }
            else
                _partyScreen.ContextMenu.SetSwitchToPokemon( button.Pokemon );
        }
        else
        {
            _partyScreen.ContextMenu.Initialize( button.Pokemon, button );
            _partyScreen.MenuManager.Push( _partyScreen.ContextMenu );
        }
    }

    public void OnSelect( BaseEventData baseEventData, PokemonButton button )
    {
        
    }

    public void OnDeselect( BaseEventData baseEventData, PokemonButton button )
    {
        
    }

    public void OnCancel( BaseEventData baseEventData, PokemonButton button )
    {
        OnBack();
    }

    public void OnBack()
    {
        if( _partyScreen.IsSwitchingPokemon )
        {
            DialogueManager.Instance.PlaySystemMessage( $"You have to select a different Pokemon!" );
            return;
        }
        else if( _partyScreen.MenuManager.CurrentState == _partyScreen )
            _partyScreen.MenuManager.Pop();
    }
}
