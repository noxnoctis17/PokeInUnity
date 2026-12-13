using System.Collections.Generic;
using UnityEngine;

public class UI_StadiumStorage_ContextMenu : MonoBehaviour, IOnCancelListener
{
    [SerializeField] private UI_StadiumStorage _storageScreen;
    [SerializeField] private List<Button_ContextMenuBackListener> _backListeners;
    private RectTransform _rect;
    private bool _initialized;
    private Button_StadiumStorageSlot _currentSlotButton;

    public void Open( Button_StadiumStorageSlot slot )
    {
        Initialize();
        
        _currentSlotButton = slot;
        GoToSlot( slot );
        gameObject.SetActive( true );
    }
    
    public void Close()
    {
        _currentSlotButton = null;
        gameObject.SetActive( false );
    }

    private void Initialize()
    {
        if( _initialized )
            return;

        for( int i = 0; i < _backListeners.Count; i++ )
            _backListeners[i].Setup( this );

        _rect = GetComponent<RectTransform>();
        _initialized = true;
    }

    private void GoToSlot( Button_StadiumStorageSlot slot )
    {
        float xOffset = _rect.rect.width + 10;
        Vector2 slotPos = slot.Rect.position;
        Vector2 contextPos = new( slotPos.x + xOffset, slotPos.y );

       _rect.position = contextPos;
    }

    public void Summary()
    {
        //--Open generic summary window
        //--generic summary should be made to handle lists of pokemon from
        //--all different locations. in the case of storage, we can just feed the
        //--entire storage list, probably. it needs to be sorted by box number -> slot number

        _storageScreen.EnterSummaryState( _currentSlotButton );
    }

    public void Edit()
    {
        //--Pops open the edit/training screen
        _storageScreen.EnterEditState( _currentSlotButton );
    }

    public void Move()
    {
        //--begins movement state
        _storageScreen.EnterMoveState( _currentSlotButton );
    }

    public void Release()
    {
        //--removes entirely from storage and deletes from slot
        _storageScreen.HandleRelease( _currentSlotButton );
    }

    public void Back()
    {
        _storageScreen.CloseContextMenu();
    }
}
