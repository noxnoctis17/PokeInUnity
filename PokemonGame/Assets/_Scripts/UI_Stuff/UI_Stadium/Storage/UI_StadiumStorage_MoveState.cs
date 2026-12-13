using UnityEngine;
using UnityEngine.UI;

public class UI_StadiumStorage_MoveState : MonoBehaviour
{
    [SerializeField] private Image _movingPokemonSprite;
    private RectTransform _rect;
    private UI_StadiumStorage _storageScreen;
    private TrainerPokemon _pokemon;
    private StorageSlot _sourceSlot;
    private StorageSlot _highlightedSlot;

    public void Enter( UI_StadiumStorage storageScreen, Button_StadiumStorageSlot slotButton )
    {
        _storageScreen = storageScreen;
        _sourceSlot = slotButton.AssignedSlot;
        _pokemon = _storageScreen.Storage.GetPokemonByID( _sourceSlot.CurrentPokemonID );
        _movingPokemonSprite.sprite = _pokemon.PokeSO.IdleDownSprites[0];

        _rect = GetComponent<RectTransform>();

        //--Subscribe to slot selection updates
        SubscribeToSlots();

        GoToSlot( slotButton );
        gameObject.SetActive( true );
    }

    public void Exit()
    {
        UnsubscribeToSlots();
        gameObject.SetActive( false );
        _sourceSlot = null;
        _pokemon = null;
        _movingPokemonSprite.sprite = null;
    }

    private void GoToSlot( Button_StadiumStorageSlot slotButton )
    {
        Vector3 highlightedPos = slotButton.Rect.position;
        _rect.position = highlightedPos;
    }

    public void TryPlacePokemon()
    {
        if( _highlightedSlot.CurrentPokemonID == StorageSlot.NO_POKEMON )
        {
            //--move pokemon to empty slot
            _highlightedSlot.UpdateSlot( _sourceSlot.CurrentPokemonID );
            _sourceSlot.ClearSlot();

            _storageScreen.Storage.RequestSaveStorage();
            _storageScreen.ExitMoveState();
        }
        else
        {
            //--Swap Pokemon
            int highlightedID = _highlightedSlot.CurrentPokemonID;
            
            _highlightedSlot.UpdateSlot( _pokemon.StadiumID );
            _sourceSlot.UpdateSlot( highlightedID );

            _storageScreen.Storage.RequestSaveStorage();
            _storageScreen.ExitMoveState();
        }
    }

    private void SubscribeToSlots()
    {
        for( int i = 0; i < _storageScreen.SlotButtons.Count; i++ )
        {
            _storageScreen.SlotButtons[i].OnSlotSelected += SetHighlightedSlot;
        }
    }

    private void UnsubscribeToSlots()
    {
        for( int i = 0; i < _storageScreen.SlotButtons.Count; i++ )
        {
            _storageScreen.SlotButtons[i].OnSlotSelected -= SetHighlightedSlot;
        }
    }

    private void SetHighlightedSlot( Button_StadiumStorageSlot slotButton )
    {
        _highlightedSlot = slotButton.AssignedSlot;
        GoToSlot( slotButton );
    }
}
