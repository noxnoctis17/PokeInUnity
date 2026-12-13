using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;

public class StadiumTeamPortraitDisplay : MonoBehaviour
{
    [Header( "Pokemon Portraits" )]
    [SerializeField] private Image _trainerPortrait;
    [SerializeField] private Image _pokemonPortrait_1;
    [SerializeField] private Image _pokemonPortrait_2;
    [SerializeField] private Image _pokemonPortrait_3;
    [SerializeField] private Image _pokemonPortrait_4;
    [SerializeField] private Image _pokemonPortrait_5;
    [SerializeField] private Image _pokemonPortrait_6;

    [Header( "Fainted X" )]
    [SerializeField] private Image _fainted_1;
    [SerializeField] private Image _fainted_2;
    [SerializeField] private Image _fainted_3;
    [SerializeField] private Image _fainted_4;
    [SerializeField] private Image _fainted_5;
    [SerializeField] private Image _fainted_6;

    private Color TRANSPARENT = new( 1f, 1f, 1f, 0f );
    private Color OPAQUE = new( 1f, 1f, 1f, 1f );

    public void UpdateDisplay( StadiumTrainerCard card )
    {
        Image[] pokemonPortraits = new Image[]{ _pokemonPortrait_1, _pokemonPortrait_2, _pokemonPortrait_3, _pokemonPortrait_4, _pokemonPortrait_5, _pokemonPortrait_6 };
        _trainerPortrait.sprite = card.TrainerAppearance.Portrait.Idle[0];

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

    public void UpdatePostBattleDisplay( BattleTrainer trainer )
    {
        Image[] pokemonPortraits = new Image[]{ _pokemonPortrait_1, _pokemonPortrait_2, _pokemonPortrait_3, _pokemonPortrait_4, _pokemonPortrait_5, _pokemonPortrait_6 };
        Image[] faintedXs = new Image[]{ _fainted_1, _fainted_2, _fainted_3, _fainted_4, _fainted_5, _fainted_6 };
        
        _trainerPortrait.sprite = trainer.Portrait;

        for( int i = 0; i < pokemonPortraits.Length; i++ )
        {
            if( i <= trainer.Party.Count - 1 )
            {
                pokemonPortraits[i].color = OPAQUE;

                if( trainer.Party[i].CurrentHP > 0 )
                    pokemonPortraits[i].sprite = trainer.Party[i].PokeSO.Portrait_Normal;
                else
                {
                    pokemonPortraits[i].sprite = trainer.Party[i].PokeSO.Portrait_Hurt;
                    faintedXs[i].gameObject.SetActive( true );
                }
            }
            else
            {
                pokemonPortraits[i].color = TRANSPARENT;
                pokemonPortraits[i].sprite = null;
                faintedXs[i].gameObject.SetActive( false );
            }
        }
    }
}
