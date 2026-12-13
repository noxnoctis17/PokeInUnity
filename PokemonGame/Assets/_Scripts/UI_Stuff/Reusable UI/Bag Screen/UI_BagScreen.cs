using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Pool;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using NoxNoctisDev.StateMachine;
using UnityEngine.EventSystems;
using UnityEditor;

public enum BagScreenConfiguration { Battle, Pause, }

public class UI_BagScreen : State<MenuManager>
{
    public MenuManager MenuManager { get; private set; }
    private bool _initialized;
    [Header( "Internal Modes" )]
    [SerializeField] private UI_BagScreen_PauseMode _pauseMode;
    [SerializeField] private UI_BagScreen_BattleMode _battleMode;
    [SerializeField] private BagScreenConfiguration _bagScreenConfig;
    [SerializeField] private LearnMove_Pause _learnMoveMenu;
    [SerializeField] private UI_BagScreen_UseItemState _useItemState;
    [Header( "Item Pool" )]
    [SerializeField] private Button_ItemSlot _itemButtonPrefab;
    [SerializeField] private Transform _itemPoolContainer;
    [Space( 20 )]
    [Header( "Visual Elements" )]
    [SerializeField] private GameObject _pocketIconContainer;
    [SerializeField] private TextMeshProUGUI _itemName;
    [SerializeField] private TextMeshProUGUI _itemDescription;
    [Space( 20 )]
    [SerializeField] private UI_PartyDisplay _partyDisplay;
    [Space( 20 )]
    [SerializeField] private BagPocket[] _pockets;
    private BagPocket _currentPocket;
    private bool _canChangePockets;
    private ObjectPool<Button_ItemSlot> _itemPool;
    private RectTransform _currentPocketRect;
    private Button_ItemSlot _selectedButton;
    public BagPocket CurrentPocket { get { return _currentPocket; } set { CurrentPocketSetter( value ); } }
    public Button InitialButton { get; private set; }
    public Button LastButton { get; private set; }
    public Inventory PlayerInventory { get; private set; }
    public Item ItemSelected { get; private set; }
    public LearnMove_Pause LearnMoveMenu => _learnMoveMenu;
    public UI_BagScreen_UseItemState UseItemState => _useItemState;
    public ObjectPool<Button_ItemSlot> ItemPool => _itemPool;
    public TextMeshProUGUI ItemName => _itemName;
    public TextMeshProUGUI ItemDescription => _itemDescription;
    public UI_PartyDisplay PartyDisplay => _partyDisplay;
    public Action<Button_ItemSlot> OnButtonSelected;
    public Action OnItemListRequest;
    public event Action OnPocketChanged;
    
    //--Constants
    const int ITEMS_IN_VIEWPORT = 10;
    const int ITEMS_LEFT_BEFORE_SCROLL = 2;
    const int STARTING_UNIQUE_ITEMS_IN_BAG = 0;
    const int MAX_UNIQUE_ITEMS_IN_BAG = 999;

    public void ConfigureOperatingState( BagScreenConfiguration config )
    {
        _bagScreenConfig = config;
        SetAvailablePockets();

        switch( _bagScreenConfig )
        {
            case BagScreenConfiguration.Pause:
                SetPartyDisplayContext( PartyDisplayContext.Pause );
            break;

            case BagScreenConfiguration.Battle:
                SetPartyDisplayContext( PartyDisplayContext.Battle );
            break;
        }
    }

    public void Initialize()
    {
        if( _initialized )
            return;

        //--Party Display
        _partyDisplay ??= new();
        GameEvents.OnPartyUpdated += SetCurrentParty;

        //--Initialize a new ObjectPool of Buttons for each Item
        _itemPool = new( () => { return ItemPoolCreate(); },
        itemButton => { /*ItemPoolGet( itemButton );*/ },
        itemButton => { ItemPoolRelease( itemButton ); },
        itemButton => { ItemPoolDestroy( itemButton ); },
        //--Handle Dupes, Starting Amount in Pool, Max Amount in Pool------------------------
        false, STARTING_UNIQUE_ITEMS_IN_BAG, MAX_UNIQUE_ITEMS_IN_BAG );

        //--Set Inventory
        PlayerInventory = PlayerReferences.Instance.PlayerInventory;

        //--Events
        //--These are observer events from the inventory. we want the item list and the item pool to update when
        //--inventory changes happen from outside of the bag screen, so we subscribe to them once here in Init()
        //--and no where else so we don't have duplicate subs
        PlayerInventory.OnItemRemoved       += ReleaseExpendedItemToPool;
        PlayerInventory.OnInventoryUpdated  += UpdateItemList;

        //--Add Available Pockets
        // SetAvailablePockets();
        CurrentPocket = _pockets[0];

        //--Intialize all Pockets and their Exit Buttons
        InitializePockets();

        //--Select Initial Button
        //--Initial button is set when we update the item list
        //--Update the Item List
        UpdateItemList();

        //--Grab the viewport's rect for scrolling
        _currentPocketRect = CurrentPocket.RectTransform;

        //--Set Pocket Icons and set initial pocket
        CurrentPocket.OnCurrentPocket?.Invoke();

        _initialized = true;
    }

    public void SetPartyDisplayContext( PartyDisplayContext context )
    {
        _partyDisplay.SetContext( context );
    }

    public void SetCurrentParty( List<Pokemon> party )
    {
        _partyDisplay.SetParty( party );
    }

    public override void EnterState( MenuManager menuManager )
    {
        MenuManager = menuManager;

        //--Events
        OnPocketChanged += SelectFirstButtonInPocket;
        OnButtonSelected += SetSelectedButton;
        OnItemListRequest += UpdateItemList;
        GameEvents.OnDialogueStateEntered += SetItemButtons_Interactable_False;
        GameEvents.OnDialogueStateExited += SetItemButtons_Interactable_True;
        GlobalReferences.Instance.PlayerInput.UI.Navigate.performed += NavigatePockets;
        GlobalReferences.Instance.PlayerInput.UI.Navigate.performed += SelectLastOnEmptyNavigate;

        UpdateItemList();

        //--Enable Item Buttons
        SetItemButtons_Interactable( true );

        //--Disable Party Buttons
        _partyDisplay.SetPartyButtons_Interactable( false );

        //--Open Menu
        gameObject.SetActive( true );

        SelectFirstButtonInPocket();
    }

    public override void ResumeState()
    {
        Debug.Log( $"{this} ReturnToState()" );

        //--Enable Item Buttons
        SetItemButtons_Interactable( true );

        //--Disable Party Buttons
        _partyDisplay.SetPartyButtons_Interactable( false );

        //--Events
        OnPocketChanged += SelectFirstButtonInPocket;
        OnButtonSelected += SetSelectedButton;
        OnItemListRequest += UpdateItemList;
        GameEvents.OnDialogueStateEntered += SetItemButtons_Interactable_False;
        GameEvents.OnDialogueStateExited += SetItemButtons_Interactable_True;
        GlobalReferences.Instance.PlayerInput.UI.Navigate.performed += NavigatePockets;
        GlobalReferences.Instance.PlayerInput.UI.Navigate.performed += SelectLastOnEmptyNavigate;

        //--Select Appropriate Button
        SelectFirstButtonInPocket();
    }

    public override void PauseState()
    {
        Debug.Log( $"{this} PauseState()" );

        //--Events
        OnPocketChanged -= SelectFirstButtonInPocket;
        OnButtonSelected -= SetSelectedButton;
        OnItemListRequest -= UpdateItemList;
        GameEvents.OnDialogueStateEntered -= SetItemButtons_Interactable_False;
        GameEvents.OnDialogueStateExited -= SetItemButtons_Interactable_True;
        GlobalReferences.Instance.PlayerInput.UI.Navigate.performed -= NavigatePockets;
        GlobalReferences.Instance.PlayerInput.UI.Navigate.performed -= SelectLastOnEmptyNavigate;

        //--Disable Item Buttons
        SetItemButtons_Interactable( false );
    }

    public override void ExitState()
    {
        Debug.Log( $"{this} ExitState()" );

        //--Events
        OnPocketChanged -= SelectFirstButtonInPocket;
        OnButtonSelected -= SetSelectedButton;
        OnItemListRequest -= UpdateItemList;
        GameEvents.OnDialogueStateEntered -= SetItemButtons_Interactable_False;
        GameEvents.OnDialogueStateExited -= SetItemButtons_Interactable_True;
        GlobalReferences.Instance.PlayerInput.UI.Navigate.performed -= NavigatePockets;
        GlobalReferences.Instance.PlayerInput.UI.Navigate.performed -= SelectLastOnEmptyNavigate;

        gameObject.SetActive( false );
    }

    private Button_ItemSlot ItemPoolCreate()
    {
        var itemButton = Instantiate( _itemButtonPrefab, _itemPoolContainer );
        // var fixScale = Vector3.one;
        // itemButton.transform.localScale = fixScale;
        return itemButton;
    }

    private void ItemPoolRelease( Button_ItemSlot itemButton )
    {
        itemButton.gameObject.SetActive( false );
        itemButton.gameObject.transform.SetParent( _itemPoolContainer );
    }

    private void ItemPoolDestroy( Button_ItemSlot itemButton )
    {
        Destroy( itemButton.gameObject );
    }

    private void CurrentPocketSetter( BagPocket pocket )
    {
        _currentPocket = pocket;
        _currentPocket.OnCurrentPocket?.Invoke();
    }

    private void NavigatePockets( InputAction.CallbackContext context )
    {
        Vector2 direction = context.ReadValue<Vector2>();
        // Debug.Log( $"Navigate Pockets direction: {direction}" );

        if( _canChangePockets )
        {
            //--Player moved Right through the menu
            if( direction.x > 0 )
                NextPocketRight();

            //--Player moved Left through the menu
            if( direction.x < 0 )
                NextPocketLeft();
        }
    }

    private void NextPocketRight()
    {
        //--Hide the current pocket's scrollview contents
        CurrentPocket.ItemPocket.SetActive( false );
        CurrentPocket.OnPreviousPocket?.Invoke();
        // Debug.Log( $"Previous Pocket: {_currentPocket.ItemPocket.name}" );

        //--Navigate forwards through the array of available pockets
        for( int i = 0; i < _pockets.Length; i++ )
        {
            if( _pockets[i] == CurrentPocket )
            {
                // Debug.Log( $"Previous Pocket Index: {i}" );
                int lastIndex = _pockets.Length - 1;
                int nextIndex = i + 1;

                if( _pockets[i] == _pockets[lastIndex] )
                    CurrentPocket = _pockets[0];
                else
                    CurrentPocket = _pockets[nextIndex];
                
                // Debug.Log( $"Current Pocket Index: {i}" );
                break;
            }
        }

        //--Set Initial Button
        InitialButton = CurrentPocket.ItemButtons[0].ThisButton;

        //--Show the new current pocket's scrollview contents
        CurrentPocket.ItemPocket.SetActive( true );
        // Debug.Log( $"Current Pocket: {_currentPocket.ItemPocket.name}" );
        //--Notify the current BagScreen its pocket has been changed so it can select the new initial button
        OnPocketChanged?.Invoke();
    }

    private void NextPocketLeft()
    {
        //--Hide the current pocket's scrollview contents
        CurrentPocket.ItemPocket.SetActive( false );
        CurrentPocket.OnPreviousPocket?.Invoke();
        // Debug.Log( $"Previous Pocket: {_currentPocket.ItemPocket.name}" );

        //--Navigate backwards through the array of available pockets
        for( int i = 0; i < _pockets.Length; i++ )
        {
            if( _pockets[i] == CurrentPocket )
            {
                // Debug.Log( $"Previous Pocket Index: {i}" );
                int lastIndex = _pockets.Length - 1;
                int nextIndex = i - 1;

                if( _pockets[i] == _pockets[0] )
                    CurrentPocket = _pockets[lastIndex];
                else
                    CurrentPocket = _pockets[nextIndex];
                
                // Debug.Log( $"Current Pocket Index: {i}" );
                break;
            }
        }

        //--Set Initial Button
        InitialButton = CurrentPocket.ItemButtons[0].ThisButton;

        //--Show the new current pocket's scrollview contents
        CurrentPocket.ItemPocket.SetActive( true );
        // Debug.Log( $"Current Pocket: {_currentPocket.ItemPocket.name}" );
        //--Notify the current BagScreen its pocket has been changed so it can select the new initial button
        OnPocketChanged?.Invoke();
    }

    public void SetSelectedItem( Item item )
    {
        ItemSelected = item;
    }

    public void UpdateSelectedItemDisplay( string name, string description )
    {
        _itemName.text = name;
        _itemDescription.text = description;
    }

    private void ReleaseExpendedItemToPool( Item item )
    {
        foreach( var itemButton in CurrentPocket.ItemButtons )
        {
            if( itemButton.ItemButtonFunction == ItemButtonFunction.Exit )
                continue;

            if( ReferenceEquals( itemButton.Item, ItemSelected ) )
            {
                CurrentPocket.ItemButtons.Remove( itemButton );
                _itemPool.Release( itemButton );
                ItemSelected = null;
                break;
            }
        }
    }

    private void PopulatePockets()
    {
        foreach( var pocket in _pockets )
        {
            pocket.Initialize();
        }
    }

    private void SortItemsToPockets( Button_ItemSlot itemButton )
    {
        if( itemButton.ItemButtonFunction == ItemButtonFunction.Exit )
            return;

        if( itemButton.Item == null )
        {
            Debug.LogError( $"Empty Item Button Passed! Returning!" );
            return;
        }

        ItemCategory itemCategory = itemButton.Item.ItemSO.ItemCategory;
        int childCount;

        foreach( var pocket in _pockets )
        {
            switch( itemCategory )
            {
                case ItemCategory.Medicine:
                    if( pocket.ItemCategory == ItemCategory.Medicine )
                    {
                        itemButton.gameObject.transform.SetParent( pocket.ItemPocket.transform );
                        childCount = pocket.ItemPocket.transform.childCount;
                        // Debug.Log( $"Medicine Pocket child count is: {childCount}" );
                        itemButton.gameObject.transform.SetSiblingIndex( Mathf.Max( childCount - 2, 0 ) );
                    }
                break;

                case ItemCategory.PokeBall:
                    if( pocket.ItemCategory == ItemCategory.PokeBall )
                    {
                        itemButton.gameObject.transform.SetParent( pocket.ItemPocket.transform );
                        childCount = pocket.ItemPocket.transform.childCount;
                        // Debug.Log( $"PokeBall Pocket child count is: {childCount}" );
                        itemButton.gameObject.transform.SetSiblingIndex( Mathf.Max( childCount - 2, 0 ) );
                        
                    }
                break;

                case ItemCategory.TM:
                    if( _bagScreenConfig == BagScreenConfiguration.Pause )
                    {
                        if( pocket.ItemCategory == ItemCategory.TM ){
                            itemButton.gameObject.transform.SetParent( pocket.ItemPocket.transform );
                            childCount = pocket.ItemPocket.transform.childCount;
                            // Debug.Log( $"TM Pocket child count is: {childCount}" );
                            itemButton.gameObject.transform.SetSiblingIndex( Mathf.Max( childCount - 2, 0 ) );
                        }
                    }
                    else
                    {
                        itemButton.gameObject.transform.SetParent( _itemPoolContainer.transform );
                        itemButton.gameObject.SetActive( false );
                    }
                break;

                case ItemCategory.Training:
                    if( _bagScreenConfig == BagScreenConfiguration.Pause )
                    {
                        if( pocket.ItemCategory == ItemCategory.Training )
                        {
                            itemButton.gameObject.transform.SetParent( pocket.ItemPocket.transform );
                            childCount = pocket.ItemPocket.transform.childCount;
                            // Debug.Log( $"Training Pocket child count is: {childCount}" );
                            itemButton.gameObject.transform.SetSiblingIndex( Mathf.Max( childCount - 2, 0 ) );
                        }
                    }
                    else
                    {
                        itemButton.gameObject.transform.SetParent( _itemPoolContainer.transform );
                        itemButton.gameObject.SetActive( false );
                    }
                break;
            }
        }
    }

    private void InitializePockets()
    {
        //--Initialize Exit Buttons
        foreach( var pocket in _pockets )
        {
            pocket.Initialize();

            foreach( var itemButton in pocket.ItemButtons )
            {
                if( itemButton.ItemButtonFunction == ItemButtonFunction.Exit )
                {
                    itemButton.Initialize( this, null );
                }
            }
        }
    }

    private void SetAvailablePockets()
    {
        foreach( var pocket in _pockets )
        {
            if( _bagScreenConfig == BagScreenConfiguration.Pause )
            {
                pocket.SetAvailable( true );
            }
            else
            {
                switch( pocket.ItemCategory )
                {
                    case ItemCategory.Medicine:
                    case ItemCategory.PokeBall:
                    case ItemCategory.Berry:
                        pocket.SetAvailable( true );
                    break;

                    default:
                        pocket.SetAvailable( false );
                    break;
                }
            }
        }
    }

    private void UpdateItemList()
    {
        // Debug.Log( $"Bag Display {_bagScreenContext}'s UpdateItemList()" );
        //--Instantiate a new item button inside the respective item button container for each item in
        //--the player's invenvtory that isn't accounted for. Sometimes this is all items.
        if( _itemPool.CountActive < PlayerInventory.ItemList.Count )
        {
            int amountToGet = PlayerInventory.ItemList.Count;

            foreach( var item in PlayerInventory.ItemList )
            {
                if( amountToGet > _itemPool.CountActive )
                {
                    var itemButton = _itemPool.Get();
                    itemButton.Initialize( this, item );
                    SortItemsToPockets( itemButton );
                    itemButton.gameObject.SetActive( true );
                }
            }

            //--Setup New Item Buttons
            //--Assign all new buttons to their respective pocket's item button list
            PopulatePockets();
        }   
        else
        {
            //--Update Existing Item Info in all pockets
            foreach( var pocket in _pockets )
            {
                foreach( var itemButton in pocket.ItemButtons )
                {
                    itemButton.UpdateSlot();
                }
            }
        }

        // Debug.Log( $"Bag Display {_bagScreenContext}'s Current Pocket's child count is: {CurrentPocket.ItemPocket.transform.childCount}" );
        //--Set Initial Button to the first Item Button in the List
        InitialButton = CurrentPocket.ItemButtons[0].ThisButton;

        //--If the last selected item no longer exists, the LastButton was nulled or already null, or the ItemCount of the
        //--last selected item was reduced to 0 on use, and use called updateitemlist, we should set the last button
        //--to null so the selector doesn't try to select it
        //--this will need to be changed when i convert this stuff to use object pooling instead of destroy and instantiate
        if( ItemSelected == null || ItemSelected.ItemCount == 0  )
        {
            LastButton = null;
        }
        else
        {
            LastButton = CurrentPocket.ItemButtons.First( item => item.Item.ItemSO.Name == ItemSelected.ItemSO.Name ).ThisButton;
        }
    }

    public void OnSubmit( BaseEventData data, Button_ItemSlot button )
    {
        switch( _bagScreenConfig )
        {
            case BagScreenConfiguration.Pause:
                _pauseMode.OnSubmit( data, button );
            break;

            case BagScreenConfiguration.Battle:
                _battleMode.OnSubmit( data, button );
            break;
        }
    }

    public void OnSelect( BaseEventData data, Button_ItemSlot button )
    {
        if( button.ItemButtonFunction == ItemButtonFunction.Exit )
        {
            UpdateSelectedItemDisplay( "Exit", "Exit Bag Menu." ); 
        }
        else
        {
            var item = button.Item;
            UpdateSelectedItemDisplay( item.ItemSO.Name, item.ItemSO.Description ); 
        }

        OnButtonSelected?.Invoke( button );
        
        switch( _bagScreenConfig )
        {
            case BagScreenConfiguration.Pause:
                _pauseMode.OnSelect( data, button );
            break;

            case BagScreenConfiguration.Battle:
                _battleMode.OnSelect( data, button );
            break;
        }
    }

    public void OnDeselect( BaseEventData data, Button_ItemSlot button )
    {
        switch( _bagScreenConfig )
        {
            case BagScreenConfiguration.Pause:
                _pauseMode.OnDeselect( data, button );
            break;

            case BagScreenConfiguration.Battle:
                _battleMode.OnDeselect( data, button );
            break;
        }
    }

    public void OnCancel( BaseEventData data, Button_ItemSlot button )
    {
        switch( _bagScreenConfig )
        {
            case BagScreenConfiguration.Pause:
                _pauseMode.OnCancel( data, button );
            break;

            case BagScreenConfiguration.Battle:
                _battleMode.OnCancel( data, button );
            break;
        }
    }

    public void OnBack()
    {
        switch( _bagScreenConfig )
        {
            case BagScreenConfiguration.Pause:
                _pauseMode.OnBack();
            break;

            case BagScreenConfiguration.Battle:
                _battleMode.OnBack();
            break;
        }
    }

    public void SubmitBattleCommand( Pokemon pokemon, Item item )
    {
        
    }

    private void SelectFirstButtonInPocket()
    {
        _currentPocket.ItemButtons[0].ThisButton.Select();
    }

    private void SetSelectedButton( Button_ItemSlot itemButton )
    {
        _selectedButton = itemButton;
        LastButton = itemButton.ThisButton;

        HandleScrolling();
    }

    private void HandleScrolling()
    {
        var currentPosition = _selectedButton.RectTransform.localPosition.y;
        var startScrollingPosition = ITEMS_IN_VIEWPORT - ITEMS_LEFT_BEFORE_SCROLL;
        float scrollPosition = currentPosition - startScrollingPosition * -_selectedButton.RectHeight;
        _currentPocketRect.localPosition = new Vector2( _currentPocketRect.localPosition.x, -scrollPosition );
    }

    private void SetItemButtons_Interactable_True()
    {
        SetItemButtons_Interactable( true );
    }
    
    private void SetItemButtons_Interactable_False()
    {
        SetItemButtons_Interactable( false );
    }

    public void SetItemButtons_Interactable( bool value )
    {
        // Debug.Log( $"SetItemButtons_Interactable: {isInteractable}" );
        _canChangePockets = value;
        foreach( Button_ItemSlot button in CurrentPocket.ItemButtons )
            button.ThisButton.interactable = value;
    }

    private void SelectLastOnEmptyNavigate( InputAction.CallbackContext context )
    {
        if( EventSystem.current.currentSelectedGameObject != null )
            return;
        
        Vector2 direction = context.ReadValue<Vector2>();

        if( direction.y > 0 || direction.y < 0 )
        {
            Debug.LogError( $"Attempting to reselect last button on empty navigate... ... ..." );
            LastButton.Select();
        }
    }
}

[Serializable]
public class BagPocket
{
    [SerializeField] private ItemCategory _itemCategory;
    [SerializeField] private GameObject _itemPocket;
    [SerializeField] private RectTransform _currentPocketRect;
    [SerializeField] private Image _pocketIcon;
    public bool Available { get; private set; }
    public RectTransform RectTransform => _currentPocketRect;
    public ItemCategory ItemCategory => _itemCategory;
    public GameObject ItemPocket => _itemPocket;
    public List<Button_ItemSlot> ItemButtons { get; private set; }
    public Action OnCurrentPocket;
    public Action OnPreviousPocket;

    public void Initialize()
    {
        OnCurrentPocket += SetIconActive;
        OnPreviousPocket += SetIconInactive;

        SetButtons();
    }

    public void SetAvailable( bool value )
    {
        Available = value;
    }

    private void SetButtons()
    {
        // Debug.Log( "BagPocket SetButtons()" );
        var itemButtonArray = _itemPocket.GetComponentsInChildren<Button_ItemSlot>();
        ItemButtons = itemButtonArray.ToList();
    }

    private void SetIconActive()
    {
        if( _pocketIcon != null )
            _pocketIcon.color = Color.yellow;
    }

    private void SetIconInactive()
    {
        if( _pocketIcon != null )
            _pocketIcon.color = Color.white;
    }

}
