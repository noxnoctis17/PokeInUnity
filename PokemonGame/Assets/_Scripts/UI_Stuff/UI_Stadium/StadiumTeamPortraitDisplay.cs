using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;

public class StadiumTeamPortraitDisplay : MonoBehaviour
{
    [SerializeField] private Image _trainerPortrait;
    [SerializeField] private Image _pokemonPortrait_1;
    [SerializeField] private Image _pokemonPortrait_2;
    [SerializeField] private Image _pokemonPortrait_3;
    [SerializeField] private Image _pokemonPortrait_4;
    [SerializeField] private Image _pokemonPortrait_5;
    [SerializeField] private Image _pokemonPortrait_6;

    private Color TRANSPARENT = new( 1f, 1f, 1f, 0f );
    private Color OPAQUE = new( 1f, 1f, 1f, 1f );

    public void UpdateDisplay( StadiumTeam card )
    {
        Image[] pokemonPortraits = new Image[]{ _pokemonPortrait_1, _pokemonPortrait_2, _pokemonPortrait_3, _pokemonPortrait_4, _pokemonPortrait_5, _pokemonPortrait_6 };
        _trainerPortrait.sprite = card.TrainerSprites.Portrait;

        for( int i = 0; i < pokemonPortraits.Length; i++ )
        {
            if( i <= card.Team.Count - 1 )
            {
                pokemonPortraits[i].color = OPAQUE;
                pokemonPortraits[i].sprite = card.Team[i].PokeSO.Portrait_Normal;
            }
            else
            {
                pokemonPortraits[i].color = TRANSPARENT;
                pokemonPortraits[i].sprite = null;
            }
        }
    }
}
