using System.Collections;
using NoxNoctisDev.StateMachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class UI_BagScreen_PauseMode : MonoBehaviour
{
    [SerializeField] private UI_BagScreen _bagScreen;

    public void OnSubmit( BaseEventData data, Button_ItemSlot button )
    {
        UseItem( button.Item );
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

    public void OnBack()
    {
        _bagScreen.MenuManager.Pop();
    }

    public void UseItem( Item item )
    {
        _bagScreen.SetSelectedItem( item );
        _bagScreen.MenuManager.Push( _bagScreen.UseItemState );
    }
}
