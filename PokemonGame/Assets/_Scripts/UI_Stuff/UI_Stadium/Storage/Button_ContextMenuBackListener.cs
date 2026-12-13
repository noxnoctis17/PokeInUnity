using UnityEngine;
using UnityEngine.EventSystems;

public class Button_ContextMenuBackListener : Button_Basic
{
    private IOnCancelListener _contextMenu;

    public void Setup( IOnCancelListener contextMenu )
    {
        _contextMenu = contextMenu;
    }

    public override void OnCancel( BaseEventData eventData )
    {
        base.OnCancel( eventData );
        _contextMenu.Back();
    }
}
