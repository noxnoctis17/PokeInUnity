using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public enum ItemButtonFunction { Item, Exit }
public class Button_ItemSlot : Button_Basic
{
    [SerializeField] private ItemButtonFunction _itemButtonFunction;
    [SerializeField] private TextMeshProUGUI _itemName;
    [SerializeField] private TextMeshProUGUI _itemCountText;
    [SerializeField] private Image _itemIcon;
    private UI_BagScreen _bagScreen;
    public ItemButtonFunction ItemButtonFunction => _itemButtonFunction;
    public Item Item { get; private set; }
    public float RectHeight { get; private set; }
    public ItemCategory PocketCategory { get; private set; }

    public void Initialize( UI_BagScreen bagScreen, Item item )
    {
        _bagScreen = bagScreen;
        RectHeight = RectTransform.rect.height;

        if( _itemButtonFunction == ItemButtonFunction.Exit )
            return;
            
        SetSlot( item );
    }

    public void SetSlot( Item item )
    {
        if( _itemButtonFunction == ItemButtonFunction.Exit )
            return;

        Item = item;
    }

    public void UpdateSlot()
    {
        if( _itemButtonFunction == ItemButtonFunction.Exit )
            return;
            
        _itemName.text      = Item.ItemSO.Name;
        _itemCountText.text = $"{Item.ItemCount}";
        _itemIcon.sprite    = Item.ItemSO.Icon;
    }

    public override void OnSubmit( BaseEventData eventData )
    {
        base.OnSubmit( eventData );

        if( _itemButtonFunction == ItemButtonFunction.Exit )
        {
            // ExecuteEvents.Execute( gameObject, eventData, ExecuteEvents.cancelHandler );
            _bagScreen.OnBack();
        }
        else
        _bagScreen.OnSubmit( eventData, this );
    }

    public override void OnSelect( BaseEventData eventData )
    {
        base.OnSelect( eventData );
        _bagScreen.OnSelect( eventData, this );
    }

    public override void OnCancel( BaseEventData eventData )
    {
        base.OnCancel( eventData );
        _bagScreen.OnCancel( eventData, this );
    }
}
