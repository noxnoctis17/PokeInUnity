using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PokemonDB
{
    private static Dictionary<(string Species, int Form), PokemonSO> _pokemonSpeciesDB;
    public static bool Loaded { get; private set; }

    public static void Init()
    {
        if( Loaded )
            return;

        _pokemonSpeciesDB = new();

        var dbArray = Resources.LoadAll<PokemonSO>( "" );
        foreach( var pokeSO in dbArray )
        {
            var key = ( pokeSO.Species, pokeSO.Form );

            pokeSO.BuildTMDB();

            if( _pokemonSpeciesDB.ContainsKey( key ) )
            {
                Debug.LogError( "Duplicate Pokemon Species" );
                continue;
            }

            _pokemonSpeciesDB[key] = pokeSO;
        }

        Loaded = true;
    }

    public static void Unload()
    {
        if( !Loaded )
            return;

        _pokemonSpeciesDB.Clear();
        Loaded = false;
    }

    public static PokemonSO GetPokemonBySpecies( ( string species, int form ) key )
    {
        if( !_pokemonSpeciesDB.ContainsKey( key ) )
        {
            Debug.LogError( "Pokemon not found in Pokemon Database!" );
            return null;
        }
        
        return _pokemonSpeciesDB[key];
    }

    public static List<PokemonSO> RequestAllSpecies()
    {
        return _pokemonSpeciesDB.Values.ToList();
    }
}
