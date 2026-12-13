using System.Collections.Generic;
using UnityEngine;

public class UI_StadiumStorage_SelectForTeamState_ContextMenu : MonoBehaviour, IOnCancelListener
{
    [SerializeField] private UI_StadiumStorage _storageScreen;
    [SerializeField] private List<Button_ContextMenuBackListener> _backListeners;
    private RectTransform _rect;
    private bool _initialized;
    private Button_StadiumStorage_TeamSelectSlot _currentTeamSlotButton;

    public void Open( Button_StadiumStorage_TeamSelectSlot teamSelectSlot )
    {
        Initialize();
        
        _currentTeamSlotButton = teamSelectSlot;
        GoToSlot( teamSelectSlot );
        gameObject.SetActive( true );
    }
    
    public void Close()
    {
        _currentTeamSlotButton = null;
        _storageScreen.ResumeState();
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

    private void GoToSlot( Button_StadiumStorage_TeamSelectSlot slot )
    {
        float xOffset = _rect.rect.width + 10;
        Vector2 slotPos = slot.Rect.position;
        Vector2 contextPos = new( slotPos.x + xOffset, slotPos.y );

       _rect.position = contextPos;
    }

    public void Summary()
    {
        _storageScreen.EnterSummaryStateFromTeamSelect( _currentTeamSlotButton );
        Close();
    }

    public void Swap()
    {
        // //--Pops open the edit/training screen
        _storageScreen.EnterSwapForTeamState( _currentTeamSlotButton );
        gameObject.SetActive( false );
    }

    public void Remove()
    {
        var remove = _currentTeamSlotButton.PokemonInSlot;
        _storageScreen.SelectForTeamState.RemovePokemonFromCurrentTeam( remove );
        Close();
    }

    public void Back()
    {
        Close();
    }
}
