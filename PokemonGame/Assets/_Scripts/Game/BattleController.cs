using System;
using UnityEngine;

public class BattleController : MonoBehaviour
{
    public static BattleController Instance;
    [SerializeField] private BattleSystem _battleSystem;

    private void OnEnable()
    {
        WildPokemonEvents.OnPlayerEncounter += InitWildBattle;
    }

    private void Awake()
    {
        Instance = this;
    }

    private void InitWildBattle( WildPokemon encounteredMon )
    {
        //--Push Game State
        GameStateController.Instance.GameStateMachine.Push( GameStateController.Instance.BattleState );
        
        //--Make Player BattleTrainer
        var playerTrainer = PlayerReferences.Instance.PlayerTrainer;
        var playerBattleTrainer = playerTrainer.MakeBattleTrainer();

        //--Make Wild Pokemon BattleTrainer
        var wildTrainer = BattleTrainerFactory.FromWild( new(){ encounteredMon.Pokemon } );
        
        //--Initialize Wild Battle
        _battleSystem.InitializeWildBattle( playerBattleTrainer, wildTrainer, encounteredMon );
    }

    public void InitTrainerBattle( BattleTrainer player, BattleTrainer cpu, BattleType battleType, Action<BattleResults> deliverBattleResults, bool allowEXP = true, StadiumArena arena = null )
    {
        //--Push Game State
        GameStateController.Instance.GameStateMachine.Push( GameStateController.Instance.BattleState );

        //--Initialize Trainer Battle
        if( battleType == BattleType.TrainerSingles )
            _battleSystem.InitializeTrainerSingles( player, cpu, deliverBattleResults, allowEXP, arena );

        if( battleType == BattleType.TrainerDoubles )
            _battleSystem.InitializeTrainerDoubles( player, cpu, deliverBattleResults, allowEXP, arena );
    }

    public void InitAITrainerBattle( BattleTrainer topTrainer, BattleTrainer bottomTrainer, BattleType battleType, Action<BattleResults> deliverBattleResults, StadiumArena arena = null )
    {
        //--Push Game State
        GameStateController.Instance.GameStateMachine.Push( GameStateController.Instance.BattleState );
        
        //--Initialize AI Trainer Battle
        if( battleType == BattleType.AI_Singles )
            _battleSystem.InitializeAISingles( topTrainer, bottomTrainer, deliverBattleResults, arena );
    }
}
