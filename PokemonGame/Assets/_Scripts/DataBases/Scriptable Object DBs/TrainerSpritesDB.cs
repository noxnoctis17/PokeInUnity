using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TrainerSpritesDB
{
    private static Dictionary<string, TrainerSpritesSO> _trainerSpritesDB;
    public static bool Loaded { get; private set; }

    public static void Init()
    {
        if( Loaded )
            return;

        _trainerSpritesDB = new();

        var db = Resources.LoadAll<TrainerSpritesSO>( "" );

        foreach( var sprite in db )
        {
            var key = sprite.CharacterName;
            if( _trainerSpritesDB.ContainsKey( key ) )
            {
                Debug.LogError( $"Duplicate Trainer Sprite SO!" );
                continue;
            }

            _trainerSpritesDB[key] = sprite;
        }

        Loaded = true;
    }

    public static TrainerSpritesSO GetTrainerSpritesByName( string name )
    {
        if( _trainerSpritesDB.TryGetValue( name, out var sprites ) )
            return sprites;
        else
        {
            Debug.LogError( $"Trainer not found in sprites database!" );
            return null;
        }
    }

    public static List<TrainerSpritesSO> RequestAll()
    {
        return _trainerSpritesDB.Values.ToList();
    }

    public static void Clear()
    {
        _trainerSpritesDB.Clear();
        _trainerSpritesDB = null;
        Loaded = false;
    }
}
