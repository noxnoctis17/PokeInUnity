using UnityEngine;
using System;
using System.Collections.Generic;

public class StadiumArenaManager : MonoBehaviour
{
    [SerializeField] private StadiumArena[] _arenas;

    public StadiumArena GetArenaPrefabFromID( StadiumArenaID id )
    {
        for( int i = 0; i < _arenas.Length; i++ )
        {
            if( _arenas[i].ID == StadiumArenaID.None )
                Debug.LogError( $"Arena with no ID found! Object Name: {_arenas[i].gameObject.name}" );
            else if( _arenas[i].ID == id )
                return _arenas[i];
        }

        Debug.LogError( $"Arena ID {id} not found!" );
        return null;
    }
}

public enum StadiumArenaID
{
    None,
    Stadium1FreeBattle_Dawn,
    Stadium1FreeBattle_Day,
    Stadium1FreeBattle_Dusk,
    Stadium1FreeBattle_Night,
}
