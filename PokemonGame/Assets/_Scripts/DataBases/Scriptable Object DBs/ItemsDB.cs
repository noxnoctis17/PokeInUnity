using System.Collections.Generic;
using UnityEngine;

public class ItemsDB : MonoBehaviour
{
    private static Dictionary<string, ItemSO> _itemDB;

    public static void Init()
    {
        _itemDB = new();

        var dbArray = Resources.LoadAll<ItemSO>( "" );
        foreach( var itemSO in dbArray ){
            if( _itemDB.ContainsKey( itemSO.Name ) ){
                Debug.LogError( $"Duplicate Item: {itemSO.Name}" );
                continue;
            }

            _itemDB[itemSO.Name] = itemSO;

        }
    }

    public static ItemSO GetItemByName( string itemName )
    {
        if( !_itemDB.ContainsKey( itemName ) )
        {
            Debug.LogError( "Move not found in Move Database!" );
            return null;
        }
        
        return _itemDB[itemName];
    }

    public static List<ItemSO> GetBattleItems()
    {
        List<ItemSO> battleItems = new();

        foreach( var kvp in _itemDB )
        {
            var item = kvp.Value;
            
            if( item.BattleEffectID != ItemBattleEffectID.None )
                battleItems.Add( item );
        }

        return battleItems;
    }

    public static List<ItemSO> GetBalls()
    {
        List<ItemSO> ballItems = new();

        foreach( var kvp in _itemDB )
        {
            var item = kvp.Value;
            
            if( item is PokeballItemSO ball )
            {
                ballItems.Add( ball );
            }
        }

        return ballItems;
    }
}
