using UnityEngine;
using UnityEngine.EventSystems;

public class UI_PokemonScreen_BattleMode : MonoBehaviour
{
    [SerializeField] private BattleSystem _battleSystem;
    [SerializeField] private UI_BattleMenu _battleMenu;
    [SerializeField] private UI_PokemonScreen _partyScreen;
    public BattleSystem BattleSystem => _battleSystem;
    public UI_BattleMenu BattleMenu => _battleMenu;

    public void OnSubmit( BaseEventData baseEventData, PokemonButton button )
    {
        var currentUnit = _battleSystem.UnitInSelectionState;
        var pokemon = button.Pokemon;

        if( pokemon == null )
        {
            Debug.LogError( $"No Pokemon attached to button! Returning!" );
            return;
        }

        if( currentUnit == null )
        {
            Debug.LogError( $"No unit currently in selection state! Returning!" );
            return;
        }

        //--Can't select a fainted pokemon for switching
        if( pokemon.IsFainted )
        {
            DialogueManager.Instance.PlaySystemMessage( $"{pokemon.NickName} is unable to fight!", true );
            return;
        }
        
        //--Check if Active Unit is trapped
        if( currentUnit.Flags[UnitFlags.Trapped].IsActive )
        {
            DialogueManager.Instance.PlaySystemMessage( $"{currentUnit.Pokemon.NickName} can't switch! It's trapped in the arena!", true );
            return;
        }

        //--Check if selected unit is already in battle. This is mostly for doubles.
        for( int i = 0; i < _battleSystem.PlayerUnits.Count; i++ )
        {
            if( pokemon == _battleSystem.PlayerUnits[i].Pokemon ){
                DialogueManager.Instance.PlaySystemMessage( "This Pokemon is already in battle!", true );
                return;
            }
        }

        //--Check if selected unit is already in the queue to be sent out. This is mostly for doubles.
        if( _battleSystem.IsPokemonSelectedToShift( pokemon ) )
        {
            DialogueManager.Instance.PlaySystemMessage( "This Pokemon is already selected!", true );
            return;
        }

        //--We're popping the state here because the above two conditions need to keep the party screen open! --11/26/25
        _battleMenu.PopMenuState();

        //--Handle a forced-switch state
        if( _battleSystem.IsForcedSwitch )
        {
            //--If switch is caused by a faint, we don't add the command to the command queue
            _battleSystem.CommandCenter.SetForcedSwitchMon( pokemon, _battleSystem.SwitchUnitToPosition );
        }
        else
        {
            //--We use the current unit in selection so we know which BattleUnit slot to send our selected switch-in to. --12/1/26
            _battleSystem.SetSwitchPokemonCommand( pokemon, currentUnit );
            // BattleUIActions.OnCommandUsed?.Invoke();
            // BattleUIActions.OnSubMenuClosed?.Invoke();
        }
    }

    public void OnSelect( BaseEventData baseEventData, PokemonButton button )
    {
        
    }

    public void OnDeselect( BaseEventData baseEventData, PokemonButton button )
    {
        
    }

    public void OnCancel( BaseEventData baseEventData, PokemonButton button )
    {
        OnBack();
    }

    public void OnBack()
    {
        if( _battleSystem.IsForcedSwitch )
        {
            DialogueManager.Instance.PlaySystemMessage( "You need to select a Pokemon!", true );
            return;
        }
        else if( _partyScreen.MenuManager.CurrentState == _partyScreen )
            _battleMenu.PopMenuState();
    }
}
