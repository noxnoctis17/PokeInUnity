using UnityEngine;
using UnityEngine.EventSystems;

public class UI_BagScreen_BattleMode : MonoBehaviour
{
    //--Item Buttons on submit should actually open a context menu
    //--the context menu will have, contextually, Use, Give, Cancel
    //--These will be mapped to the corrosponding buttons here and in pause mode
    //--once in our UseItemFromBag state, which will be renamed to "UseItemOnPokemon"
    //--Pokemon buttons, which will ideally be a combined Button_BagPokemonSlot
    //--where the "use item" that gets triggered on a pokemon associated with
    //--a given button, which i believe is what happens now, is of course triggered
    //--on submit. time to go buy grated cheese and sausages. --12/06/26, 11:28pm
    [SerializeField] private BattleSystem _battleSystem;
    [SerializeField] private UI_BattleMenu _battleMenu;
    [SerializeField] private UI_BagScreen _bagScreen;
    [SerializeField] private UI_PartyDisplay _partyDisplay;

    public void OnSubmit( BaseEventData data, Button_ItemSlot button )
    {
        var item = button.Item;
        var category = item.ItemSO.ItemCategory;

        if( category == ItemCategory.PokeBall )
        {
            if( item.ItemSO.CheckIfUsable( null ) )
            {
                if( _battleSystem.BattleType == BattleType.TrainerSingles || _battleSystem.BattleType == BattleType.TrainerDoubles )
                {
                    DialogueManager.Instance.PlaySystemMessage( "You can't steal another trainer's Pokemon!" );
                    return;
                }

                UsePokeball( item );
            }
                
        }
        else if( category == ItemCategory.Medicine || category == ItemCategory.Berry )
        {
            UseItem( item );
        }
        else
            DialogueManager.Instance.PlaySystemMessage( "You can't use this item during battle!" );
    }

    public void OnSelect( BaseEventData data, Button_ItemSlot button )
    {

    }

    public void OnDeselect( BaseEventData data, Button_ItemSlot button )
    {
        
    }

    public void OnCancel( BaseEventData data, Button_ItemSlot button )
    {
        OnBack();
    }

    public void UseItem( Item item )
    {
        _bagScreen.SetSelectedItem( item );
        _bagScreen.MenuManager.Push( _bagScreen.UseItemState );
    }

    public void UsePokeball( Item item )
    {
        Debug.Log( "We made it to UsePokeBall()" );
        _bagScreen.SetSelectedItem( item );
        SetItemCommand( null, item );
    }

    private void SetItemCommand( Pokemon pokemon, Item item )
    {
        var user = _battleSystem.UnitInSelectionState;
        _battleMenu.BattleSystem.SetUseItemCommand( user, pokemon, item );

        _battleMenu.PopMenuState();
    }
    
    public void OnBack()
    {
        if( _bagScreen.MenuManager.CurrentState != _bagScreen )
            _bagScreen.MenuManager.Pop();
        else
            _battleMenu.PopMenuState();
    }
}
