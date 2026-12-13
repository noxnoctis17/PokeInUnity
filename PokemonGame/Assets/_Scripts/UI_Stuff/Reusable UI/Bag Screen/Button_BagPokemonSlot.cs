using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

//--This class handles actually selecting a pokemon to use an already selected item on
//--Submitting on one of these buttons is the final step in using an item on a pokemon
//--so the functions here all handle the actual use of items on the pokemon associated
//--with the specific button that was submitted --12/07/26
public class Button_BagPokemonSlot : PokemonButton
{
    [SerializeField] private UI_BagScreen _bagScreen;
    private bool _busy;

    public override void OnSubmit( BaseEventData data )
    {
        if( _busy )
            return;

        base.OnSubmit( data );
            
        Debug.Log( $"Use {_bagScreen.ItemSelected.ItemSO.Name}, Count: {_bagScreen.ItemSelected.ItemCount}, on {Pokemon.NickName}" );

        var itemCategory = _bagScreen.ItemSelected.ItemSO.ItemCategory;

        switch( itemCategory )
        {
            case ItemCategory.TM:

                TMItemSO tm = (TMItemSO)_bagScreen.ItemSelected.ItemSO;
                StartCoroutine( UseTM( tm ) );

            break;

            case ItemCategory.Training:

                if( _bagScreen.ItemSelected.ItemSO is EvolutionItemsSO evoItem )
                {
                    StartCoroutine(UseEvolutionItem(evoItem));
                }

                break;

            default:

                StartCoroutine( UseItem_Pause() );

            break;
        }
    }

    public override void OnSelect( BaseEventData data )
    {
        base.OnSelect( data );
    }

    public override void OnCancel( BaseEventData data )
    {
        base.OnCancel( data );
        _bagScreen.MenuManager.Pop(); //--This should be popping the "UseItemOnPokemon" state, which returns to item selection inside of the bag menu.
    }

    private IEnumerator UseItem_Battle()
    {
        var itemUsable = PlayerReferences.Instance.PlayerInventory.CheckIfItemUsable( _bagScreen.ItemSelected, Pokemon );

        if( itemUsable )
        {
            _bagScreen.SubmitBattleCommand( Pokemon, _bagScreen.ItemSelected ); //--this submits an item command to the battle system! we need a replacement/reroute inside of the bag screen
        }
        else
            yield return DialogueManager.Instance.PlaySystemMessageCoroutine( "It won't have any effect!" );
        
        yield return null;
    }

    //--Check SV to see if using a TM keeps the player in the party field or forces them to use it again
    //--USE A TM
    private IEnumerator UseTM( TMItemSO tm )
    {
        Debug.Log( "UseTM()" );
        _busy = true;

        if( !tm.CheckIfUsable( Pokemon ) )
        {
            Debug.Log( "CheckCanLearnMove" );
            yield return DialogueManager.Instance.PlaySystemMessageCoroutine( $"{Pokemon.NickName} can't learn {tm.MoveSO.Name}! They're incompatible!" );

            _busy = false;
            yield break;
        }

        if( Pokemon.CheckHasMove( tm.MoveSO ) )
        {
            Debug.Log( "CheckHasMove" );
            yield return DialogueManager.Instance.PlaySystemMessageCoroutine( $"{Pokemon.NickName} already knows {tm.MoveSO.Name}!" );

            _busy = false;
            yield break;
        }

        if( Pokemon.TryLearnMove( tm.MoveSO ) )
        {
            Debug.Log( "TryLearnMove" );
            yield return DialogueManager.Instance.PlaySystemMessageCoroutine( $"{Pokemon.NickName} learned {tm.MoveSO.Name}!" );
        }
        else
        {

            bool moveLearnOver = false;
            bool learnedNewMove = false;

            Action<bool> onMoveLearnComplete = ( bool pokemonLearnedNewMove ) =>
            {
                //--This callback is retrieving two things:
                //--It's telling us that the move learn state is over, for the coroutine to continue
                //--and the bool it takes is receiving whether or not the move was actually learned
                moveLearnOver = true;
                learnedNewMove = pokemonLearnedNewMove;
            };

            yield return DialogueManager.Instance.PlaySystemMessageCoroutine( $"Which move will you set aside?" );

            Pokemon.TryReplaceMove( tm.MoveSO, _bagScreen.LearnMoveMenu, onMoveLearnComplete, _bagScreen );
            yield return new WaitUntil( () => moveLearnOver );

            if( learnedNewMove )
            {
                yield return DialogueManager.Instance.PlaySystemMessageCoroutine( $"{Pokemon.NickName} learned {tm.MoveSO.Name}!" );
                yield return DialogueManager.Instance.PlaySystemMessageCoroutine( $"It was added to its Current Moves!" );
            }
            else
            {
                yield return DialogueManager.Instance.PlaySystemMessageCoroutine( $"{Pokemon.NickName} learned {tm.MoveSO.Name}!" );
                yield return DialogueManager.Instance.PlaySystemMessageCoroutine( $"It was added to its Learned Moves!" );
            }
        }

        yield return new WaitForEndOfFrame();
        _busy = false;
    }

    //--USE AN EVOLUTION ITEM
    private IEnumerator UseEvolutionItem( EvolutionItemsSO evoItem )
    {
        //--Check for evolution. if it's null, we can't use this item to evolve!
        var evolution = Pokemon.CheckForEvolution( evoItem );

        if( evolution != null )
        {
            _busy = true;

            //--Evolve
            GameStateController.Instance.PushGameState( EvolutionManager.Instance );
            yield return EvolutionManager.Instance.Evolve( Pokemon, evolution );
            PlayerReferences.Instance.PlayerInventory.UseItem( _bagScreen.ItemSelected, Pokemon );

            //--Check if we used the last item, and if so pop use item on pokemon state back to item selection
            if( _bagScreen.ItemSelected == null || _bagScreen.ItemSelected.ItemCount == 0 )
            {
                yield return new WaitForEndOfFrame();
                _bagScreen.MenuManager.Pop();
            }

            _busy = false;
        }
        else
        {
            yield return DialogueManager.Instance.PlaySystemMessageCoroutine( "It won't have any effect!" );
            yield break;
        }

    }

    //--USE A FUCKING ITEM
    private IEnumerator UseItem_Pause()
    {
        var itemUsed = PlayerReferences.Instance.PlayerInventory.UseItem( _bagScreen.ItemSelected, Pokemon );

        if( itemUsed != null )
        {
            yield return DialogueManager.Instance.PlaySystemMessageCoroutine( itemUsed.UseText( Pokemon ) );

            if( _bagScreen.ItemSelected == null || _bagScreen.ItemSelected.ItemCount == 0 )
            {
                yield return new WaitForEndOfFrame();
                _bagScreen.MenuManager.Pop();
            }

        }
        else
        {
            yield return DialogueManager.Instance.PlaySystemMessageCoroutine( "It won't have any effect!" );
        }
        
        yield return null;
    }

}
