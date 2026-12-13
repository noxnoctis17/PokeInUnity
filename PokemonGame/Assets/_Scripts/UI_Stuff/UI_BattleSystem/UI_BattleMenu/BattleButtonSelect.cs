using UnityEngine;
using UnityEngine.EventSystems;

public enum BattleMenuState { Fight, PKMN, Bag, Run }
public class Button_BattleMenu : Button_Basic
{
    [SerializeField] private UI_BattleMenu _battleMenu;
    [SerializeField] private BattleMenuState _stateToPush;
    private BattleUIActions _battleUIActions;

    private void Start()
    {
        _battleUIActions = _battleMenu.BUIActions;
    }

    public override void OnSelect( BaseEventData eventData )
    {
        base.OnSelect( eventData );
        _battleMenu.SetLastButton( this );
    }

    public override void OnSubmit( BaseEventData eventData )
    {
        base.OnSubmit( eventData );

        switch( _stateToPush )
        {
            case BattleMenuState.Fight:

                _battleMenu.PushMenuState( _battleMenu.FightMenu );

            break;

            case BattleMenuState.PKMN:

                _battleMenu.PushMenuState( _battleMenu.PokemonScreen );

            break;

            case BattleMenuState.Bag:

                if( _battleMenu.BattleSystem.BattleType == BattleType.TrainerSingles || _battleMenu.BattleSystem.BattleType == BattleType.TrainerDoubles )
                    DialogueManager.Instance.PlaySystemMessage( $"Items are not allowed during trainer battles!", true );
                else
                    _battleMenu.PushMenuState( _battleMenu.BagScreen );

            break;

            case BattleMenuState.Run:

                _battleMenu.PushMenuState( _battleMenu.RunMenu );

            break;
        }
    }
}
