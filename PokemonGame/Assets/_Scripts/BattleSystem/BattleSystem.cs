using System.Collections;
using System;
using System.Linq;
using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;
using Unity.Cinemachine;
using UnityEngine.EventSystems;
using NoxNoctisDev.StateMachine;

public enum BattleStateEnum { ActionSelect, Busy, SelectingNextPokemon }
public enum BattleFlag { SpeedChange, TrickRoom, Redirect, Uproar }

public enum BattleType { WildBattle_1v1, WildBattle_2v2, TrainerSingles, TrainerDoubles, TrainerMulti_2v1, TrainerMulti_2v2, AI_Singles, AI_Doubles, PvP_Singles, PvP_Doubles }

[Serializable]
public class BattleSystem : MonoBehaviour
{
    [SerializeField] private GameObject _battleSystemUIContainer;

    [Header( "States" )]
    public StateStackMachine<BattleSystem> StateMachine;
    [SerializeField] private BattleSystem_BusyState _busyState;    
    [SerializeField] private BattleSystem_ActionSelectState _actionSelectState;
    [SerializeField] private BattleSystem_AITurnState _aiTurnState;
    [SerializeField] private BattleSystem_RunCommandQueueState _runCommandQueueState;
    [SerializeField] private BattleSystem_ForceSelectPokemonState _forceSelectPokemonState;
    [SerializeField] private BattleSystem_RoundEndPhaseState _roundEndPhaseState;
    [SerializeField] private PostBattleSummary _postBattleSummary;
    public BattleSystem_BusyState BusyState => _busyState;
    public BattleSystem_ActionSelectState ActionSelectState => _actionSelectState;
    public BattleSystem_AITurnState AITurnState => _aiTurnState;
    public BattleSystem_RunCommandQueueState CommandQueueState => _runCommandQueueState;
    public BattleSystem_ForceSelectPokemonState ForceSelectPokemonState => _forceSelectPokemonState;
    public BattleSystem_RoundEndPhaseState RoundEndPhaseState => _roundEndPhaseState;

#region Private Serialized References
    //================================[ REFERENCES ]===========================================
    //--Serialized Fields/private-----------------------------------------
    [SerializeField] private BattleCommandCenter _commandCenter;
    [SerializeField] private BattleArena _battleArena;
    [SerializeField] private BattleComposer _battleComposer;
    [SerializeField] private List<BattleAI> _activeAITrainers;
    [SerializeField] private List<BattleHUD> _playerHUDs;
    [SerializeField] private List<BattleHUD> _enemyTrainerHUDs;
    [SerializeField] private GameObject _playerMenus;
    [SerializeField] private AbilityCutIn _abilityCutIn;
    [SerializeField] private UI_BattleMenu _battleMenu;
    [SerializeField] private UI_FightMenu _fightMenu;
    [SerializeField] private UI_PokemonScreen_BattleMode _pkmnMenu;
    [SerializeField] private UI_PartyDisplay _partyDisplay;
    [SerializeField] private GameObject _thrownPokeBall;
    [SerializeField] private CinemachineCamera _singleTargetCamera;
#endregion
#region Private References
    //--Private-----------------------------------------------------------
    private BattleType _battleType;
    private Dictionary<BattleFlag, bool> _battleFlags;
    private List<BattleUnit> _playerUnits;
    private List<BattleUnit> _enemyUnits;
    private Queue<Func<IEnumerator>> _eventQueue;
    private Queue<Func<IEnumerator>> _uiQueue;
    private bool _topVictory;
    private bool _bottomVictory;
    private bool _allowEXP;
#endregion
#region Public Getters and Properties
    //--public/getters/properties----------------------------------------------
    public static BattleSystem Instance;
    public BattleCommandCenter CommandCenter => _commandCenter;
    public Dictionary<BattleFlag, bool> BattleFlags => _battleFlags;
    public static bool BattleIsActive { get; private set; }
    public BattleComposer BattleComposer => _battleComposer;
    public EventSystem EventSystem => GlobalReferences.Instance.EventSystem;
    public BattleType BattleType => _battleType;
    public BattleArena BattleArena => _battleArena;
    public List<BattleAI> ActiveAITrainers => _activeAITrainers;
    //--Units
    public BattleTrainer TopTrainer1 => _topTrainer1;
    public BattleTrainer TopTrainer2 => _topTrainer2;
    public BattleTrainer BottomTrainer1 => _bottomTrainer1;
    public BattleTrainer BottomTrainer2 => _bottomTrainer2;
    public List<BattleUnit> PlayerUnits => _playerUnits;
    public List<BattleUnit> EnemyUnits => _enemyUnits;
    public List<BattleUnit> FaintedUnits { get; private set; }
    public BattleUnit SwitchUnitToPosition;
    public Move LastUsedMove { get; private set; }
    //--HUD
    public List<BattleHUD> PlayerHUDs => _playerHUDs;
    public List<BattleHUD> EnemyHUDs => _enemyTrainerHUDs;
    //--Dialogue/Damage Text
    public AbilityCutIn AbilityCutIn => _abilityCutIn;
    public static Action<Func<IEnumerator>> EnqueueEventCoroutine;
    public static Action<Func<IEnumerator>> EnqueueUICoroutine;
    public static Transform DamageTakenPopupPrefab;
    //--Menus and Screens
    public UI_BattleMenu PlayerBattleMenu => _battleMenu;
    public UI_FightMenu FightMenu => _fightMenu;
    public UI_PokemonScreen_BattleMode PKMNMenu => _pkmnMenu;
    public UI_PartyDisplay PartyDisplay => _partyDisplay;
    //--EXP
    public int TotalPartyExpGain { get; private set; }
    public int TotalPartyEffortGain { get; private set; }
#endregion
#region State Machine
//=============================[ STATE MACHINE ]===============================================================

    private BattleStateEnum _battleStateEnum;
    public BattleStateEnum BattleStateEnum => _battleStateEnum;
    public StateStackMachine<BattleSystem> BattleSystemStateMachine { get; private set; }
#endregion
#region  Events
//================================[ EVENTS ]===================================================================
    public static event Action OnBattleStarted;
    public static event Action OnBattleEnded;
    public static event Action OnCommandAdded;
    public static event Action OnCommandRemoved;
    public Action<BattleResults> OnDeliverBattleResults;
#endregion
//----------------------------------------------------------------------------
    public bool BattleOver { get; private set; }
    private bool _isForcedSwitch;
    private bool _isAIHardSwitch;
    private bool _eventQueueProcessing;
    private bool _uiQueueProcessing;

#region Pokemon and Pokemon Parties
//=========================[ POKEMON AND PLAYER/TRAINER PARTIES ]================================================
    //--private
    private BattleTrainer _topTrainer1, _topTrainer2, _bottomTrainer1, _bottomTrainer2;
    private Inventory _playerInventory;
    public int _unitInSelectionIndex = 0;

    //--public/getters/properties
    public Inventory PlayerInventory => _playerInventory;
    public int UnitInSelectionIndex => _unitInSelectionIndex;
    public BattleUnit UnitInSelectionState => _playerUnits[_unitInSelectionIndex];
    public int ActivePlayerUnitsCount => _playerUnits.Count( u => u !=null && u.Pokemon != null && u.Pokemon.CurrentHP > 0 );
    public int ActiveSecondPlayerUnitsCount = 0;
    public int ActiveEnemyUnitsCount => _enemyUnits.Count( u => u !=null && u.Pokemon != null && u.Pokemon.CurrentHP > 0 );
    public Pokemon WildPokemon { get; private set; }
    public WildPokemon EncounteredPokemon { get; private set; }
    public bool IsForcedSwitch => _isForcedSwitch;
    public bool HandleFaintCompleted { get; private set; } //--this will become deprecated if we're now handling fainted pokemon post round end phases like we should be.
#endregion
//============================================================================================================
    public Battlefield Field { get; private set; }

#region Command System
//====================================[ COMMAND SYSTEM ]=======================================================

    public List<IBattleCommand> CommandList { get; private set; }
    public Queue<IBattleCommand> CommandQueue { get; private set; }
    private UseMoveCommand _useMoveCommand;
    private UseItemCommand _useItemCommand;
    private SwitchPokemonCommand _switchPokemonCommand;
    private RunFromBattleCommand _runFromBattleCommand;
#endregion
//======================================[ ROUND LOG ]=========================================================
    public CustomLogSession RoundLog { get; private set; }
    public int Rounds { get; private set; }
    public Action OnNewRound;

//============================================================================================================
//============================================================================================================
//============================================================================================================

    private void OnEnable()
    {
        Instance = this;
        StateMachine = new( this );
        CommandCenter.Setup( this );
        _playerInventory = PlayerReferences.Instance.PlayerInventory;
        RoundLog = new();
        Rounds = 0;

        _roundEndPhaseState.Init();
        MoveSuccessDB.Init();
        MoveConditionDB.Init();
        CourtConditionDB.Init();
        FieldConditionDB.Init();

        _activeAITrainers = new();
        _playerUnits = new();
        _enemyUnits = new();
        FaintedUnits = new();
        CommandQueue = new Queue<IBattleCommand>();
        CommandList = new List<IBattleCommand>();
        Field = new( this );
        InitializeBattleFlags();

        //--UI Queue, currently encompasses dialogue/system messages & ability cut ins -- 12/01/25
        _eventQueue = new();
        _uiQueue = new();
        EnqueueEventCoroutine = ( cr ) => AddToEventQueue( cr );
        EnqueueUICoroutine = ( cr ) => AddToUIQueue( cr );
        StartCoroutine( EventQueueRunner() );
        StartCoroutine( UIQueueRunner() );

        _topVictory = false;
        _bottomVictory = false;
        TotalPartyExpGain = 0;
        TotalPartyEffortGain = 0;
        BattleIsActive = true;

        OnBattleStarted?.Invoke();

        OnNewRound += IncrementRounds;
    }

    private void OnDisable()
    {
        OnNewRound -= IncrementRounds;
        _roundEndPhaseState.Clear();
        Instance = null;
    }

    public void Open()
    {
        gameObject.SetActive( true );
        _battleSystemUIContainer.SetActive( true );
    }

    public void Close()
    {
        gameObject.SetActive( false );
        _battleSystemUIContainer.SetActive( false );
    }

    //--Battle System State Functions. The Current BattleSystem doesn't necessarily progress through states
    //--In a way that is significant. Currently, the flow of the battle system is mostly hard-coded, and
    //--depending on the current point in the flow, the state will change between busy, playeraction, and selecting a pokemon
    //--if the user's pokemon has been fainted (or eventually if forced to switch by shit like self u-turn or enemy roar)
    //--therefore, based on the actual code executed for each particular state, i don't think it's necessary to manage a state machine
    //--the one upside of using a state stack machine is being able to literally stack and pop each "state" in any order we might need
    //--eliminating any manual management of the states beyond pushing or popping the current state. buut...
    //--we're literally ONLY managing the player's controls in each state. as long as we call the appropriate "state"
    //--function, the correct set of controls should be set at any given time.

    //--11/25/25, 2:08am, we're adding a god damn state stack machine lol. even though the current states are trivial, the
    //--turn manager existing as a state makes sense, and more importantly, for doubles we need slightly more fine-grained control
    //--over the player's action select state. this state will then allow the battle menu to enter a target select state, depending
    //--on if there's multiple enemy units. the action select state will persist until all player units have added an action to a temporary list
    //--and then it will push the turn manager state to the top of the stack, with the action select state being the state machine's "base state"

    public void PopState(){
        StateMachine.Pop();
    }

    public void ChangeState( State<BattleSystem> newState ){
        StateMachine.ChangeState( newState );
    }

    public void PushState( State<BattleSystem> newState ){
        StateMachine.Push( newState );
    }

    public void SetBusyState()
    {
        if( BattleType == BattleType.AI_Singles || BattleType == BattleType.AI_Doubles )
            return;

        if( PlayerBattleMenu.InternalStates.CurrentState != PlayerBattleMenu.PausedState )
            PlayerBattleMenu.OnPauseState?.Invoke();
    }

    public void SetStateEnum( BattleStateEnum state )
    {
        _battleStateEnum = state;
    }

    public void SetUnitInSelectionState( int i )
    {
        _unitInSelectionIndex = i;
    }

    public void IncrementRounds()
    {
        Rounds++;
    }

    public void HandleTwoTurnMoves( BattleUnit unit )
    {
        // Debug.Log( $"[Charge] Handling Two Turn Moves!" );
        if( unit.Flags[UnitFlags.Charging].IsActive && unit.Flags[UnitFlags.Charging].Count > 0 )
        {
            var move = unit.Flags[UnitFlags.Charging].Move;
            List<BattleUnit> targets = new() { unit.Flags[UnitFlags.Charging].Target, };
            // Debug.Log( $"[Charge] {unit.Pokemon.NickName} was charging {move.MoveSO.Name}! Adding it to the command list...!" );
            SetMoveCommand( unit, targets, move );
        }
        
        if( unit.Flags[UnitFlags.Recharging].IsActive )
        {
            OnCommandAdded?.Invoke();
        }
    }

    private void InitializeBattleFlags()
    {
        _battleFlags = new();

        foreach( BattleFlag flag in Enum.GetValues( typeof( BattleFlag ) ) )
        {
            _battleFlags[flag] = false;
        } 
    }

    public void SetCommandList( List<IBattleCommand> commandList )
    {
        CommandList = commandList;
    }

    private void ExitUnits()
    {
        List<BattleUnit> activeUnits = GetActiveUnits();

        foreach( var unit in activeUnits )
        {
            Field.Weather?.OnExitWeather?.Invoke( unit.Pokemon );
            unit.Pokemon.BattleItemEffect?.OnItemExit?.Invoke( unit );
        }
    }
    
    private void ClearCourts()
    {
        foreach( var court in Field.ActiveCourts )
        {
            foreach( var condition in court.Value.Conditions.Values )
            {
                condition?.OnEnd?.Invoke( this, Field );

                foreach( var unit in court.Value.Units )
                {
                    condition?.OnExitCourt?.Invoke( unit, Field );
                }
            }

            court.Value.Conditions.Clear();
        }

        Field.ActiveCourts.Clear();
    }

    public void SetBattleFlag( BattleFlag flag, bool value )
    {
        // Debug.Log( $"Setting BattleFlag: {flag} to {value}" );
        if( _battleFlags.ContainsKey( flag ) )
            _battleFlags[flag] = value;
        else
            Debug.LogError( "Battleflag not found!" );
    }

    public void SetLastUsedMove( Move move )
    {
        LastUsedMove = move;
    }

    public BattleUnit HandleRedirection( BattleUnit attacker, BattleUnit target, Move move )
    {
        if( move.MoveTarget == MoveTarget.Self || move.MoveTarget == MoveTarget.Ally || move.MoveTarget == MoveTarget.AllySide || move.MoveTarget == MoveTarget.All || move.MoveTarget == MoveTarget.AllField )
            return target;

        // Debug.Log( $"[Battle System] Redirection set! Handling Redirection..." );
        var opponents = GetOpposingUnits( attacker );
        BattleUnit newTarget = target;

        for( int i = 0; i < opponents.Count; i++ )
        {
            var opp = opponents[i];
            if( opp.Pokemon.TransientStatus?.ID == TransientConditionID.CenterOfAttention )
            {
                // Debug.Log( $"[Battle System] Redirection target found! Setting new target to: {opp.Pokemon.NickName}" );
                newTarget = opp;
            }
            else if( opp.Pokemon.AbilityID == AbilityID.LightningRod && move.MoveType == PokemonType.Electric )
            {
                newTarget = opp;
            }
            else
                continue;
        }

        return newTarget;
    }

    public bool IsImprisoned( Move move, BattleUnit attacker )
    {
        if( attacker.ImprisonedBy == null )
            return false;

        var imprisoner = attacker.ImprisonedBy;
        for( int i = 0; i < imprisoner.ActiveMoves.Count; i++ )
        {
            var m = imprisoner.ActiveMoves[i];
            if( move.MoveSO == m.MoveSO )
                return true;
            else
                continue;
        }

        return false;
    }

    public void EnablePokemonSelectScreen()
    {            
        if( PlayerBattleMenu.InternalStates.CurrentState == PlayerBattleMenu.PausedState )
            PlayerBattleMenu.OpenPartyScreen();
    }

    public void AddToEventQueue( Func<IEnumerator> cr, [System.Runtime.CompilerServices.CallerFilePath] string file = "", [System.Runtime.CompilerServices.CallerLineNumber] int line = 0 )
    {
        _eventQueue.Enqueue( cr );
        // Debug.Log( $"[Event Queue] {_eventQueue.Peek()} was Enqueued from {System.IO.Path.GetFileName( file )}:{line}" );
    }

    private IEnumerator EventQueueRunner()
    {
        while( true )
        {
            if( _eventQueue.Count > 0 )
            {
                _eventQueueProcessing = true;
                var next = _eventQueue.Dequeue();
                // Debug.Log( $"[Event Queue] Starting Event Coroutine: {next()}" );
                yield return next();
                _eventQueueProcessing = false;
                // Debug.Log( $"[Event Queue] Finished Event Coroutine: {next()}" );
            }
            else
            {
                yield return null;
            }

            // Debug.Log( $"[Event Queue] The Event Queue's Count > 0 is: {_eventQueue.Count}" );
        }
    }

    public IEnumerator WaitForEventQueue()
    {
        if( _eventQueue == null )
            yield break;
            
        yield return new WaitUntil( () => _eventQueue.Count == 0 && !_eventQueueProcessing );
        yield return WaitForUIQueue();
    }

    public void AddDialogue( string dialogue )
    {
        AddToUIQueue( () => DialogueManager.Instance.PlaySystemMessageCoroutine( dialogue ) );
        RoundLog.Add( dialogue );
    }

    public void AddToUIQueue( Func<IEnumerator> cr, [System.Runtime.CompilerServices.CallerFilePath] string file = "", [System.Runtime.CompilerServices.CallerLineNumber] int line = 0 )
    {
        _uiQueue.Enqueue( cr );
        // Debug.Log( $"[UI Queue] {_uiQueue.Peek()} was Enqueued from {System.IO.Path.GetFileName( file )}:{line}" );
    }

    private IEnumerator UIQueueRunner()
    {
        while( true )
        {
            if( _uiQueue.Count > 0 )
            {
                _uiQueueProcessing = true;
                var next = _uiQueue.Dequeue();
                // Debug.Log( $"[UI Queue] Starting UI Coroutine: {next()}" );
                yield return next();
                // Debug.Log( $"[UI Queue] Waiting for Dialogue State to End." );
                yield return new WaitUntil( () => GameStateController.Instance.CurrentStateEnum != GameStateType.Dialogue );
                // Debug.Log( $"[UI Queue] Finished UI Coroutine: {next()}" );
                _uiQueueProcessing = false;
            }
            else
            {
                yield return null;
            }

            // Debug.Log( $"[UI Queue] The UI Queue's Count > 0 is: {_uiQueue.Count}" );
        }
    }

    public IEnumerator WaitForUIQueue()
    {
        if( _uiQueue == null )
            yield break;
            
        yield return new WaitUntil( () => _uiQueue.Count == 0 && !_uiQueueProcessing );
    }

    public IEnumerator CreateLifeStealEvent( BattleUnit drainedUnit, BattleUnit healedUnit, int stolenHP )
    {
        drainedUnit.Pokemon.DecreaseHP( stolenHP );
        AudioController.Instance.PlaySFX( SoundEffect.DamageEffective );
        yield return drainedUnit.Animator.PlayTakeDamageAnimation();
        yield return drainedUnit.BattleHUD.UpdateHPCoroutine();
        yield return drainedUnit.BattleHUD.WaitForHPUpdate();

        yield return new WaitForSeconds( 0.1f );

        healedUnit.Pokemon.IncreaseHP( stolenHP );
        AudioController.Instance.PlaySFX( SoundEffect.HPRestore );
        yield return healedUnit.Animator.PlayHealAnimation();
        yield return healedUnit.BattleHUD.UpdateHPCoroutine();
        yield return healedUnit.BattleHUD.WaitForHPUpdate();
        
        AddDialogue( $"{drainedUnit.Pokemon.NickName} had its health drained by Leech Seed and given to {healedUnit.Pokemon.NickName}!");
    }

    private void DisplayTrainerHUDs( bool bottom1, bool bottom2, bool top1, bool top2 )
    {
        _playerHUDs[0].gameObject.SetActive( bottom1 );
        _playerHUDs[1].gameObject.SetActive( bottom2 );
        _enemyTrainerHUDs[0].gameObject.SetActive( top1 );
        _enemyTrainerHUDs[1].gameObject.SetActive( top2 );
    }

    //--Start setting up a battle. Anything that starts a battle needs to set the Battle Type. The Battle Type is responsible
    //--for HOW the Battle Stage will set itself up. From there, it will add all necessary unit positions to a list
    //--SOMEHOW, we will then assign all necessary Battle Unit objects from the Stage to their correct references here
    //--in the Battle System
    public void InitializeWildBattle( BattleTrainer player, BattleTrainer cpu, WildPokemon encounteredMon )
    {
        _battleType = BattleType.WildBattle_1v1;

        //--top Trainer
        _topTrainer1 = cpu;

        //--Bottom Trainer (Player)
        _bottomTrainer1 = player;

        //--Assign Wild Pokemon to reference fields
        AssignWildPokemon( encounteredMon );

        AudioController.Instance.PlayMusic( MusicTheme.BattleThemeDefault, 10f );

        StartCoroutine( BattleSetup( true, false, true, false, true, null ) );
    }

    public void InitializeTrainerSingles( BattleTrainer player, BattleTrainer cpu, Action<BattleResults> deliverBattleResults, bool allowEXP, StadiumArena arena = null )
    {
        _battleType = BattleType.TrainerSingles;
        OnDeliverBattleResults = deliverBattleResults;
        _allowEXP = allowEXP;

        //--Top Trainer
        _topTrainer1 = cpu;

        //--Bottom Trainer (Player)
        _bottomTrainer1 = player;
        _bottomTrainer1.InitializePartyScreen();
        // _playerMenus.SetActive( true );

        AudioController.Instance.PlayMusic( cpu.BattleTheme, 10f );

        StartCoroutine( BattleSetup( true, false, true, false, true, arena ) );
    }

    public void InitializeTrainerDoubles( BattleTrainer player, BattleTrainer cpu, Action<BattleResults> deliverBattleResults, bool allowEXP, StadiumArena arena = null )
    {
        _battleType = BattleType.TrainerDoubles;
        OnDeliverBattleResults = deliverBattleResults;
        _allowEXP = allowEXP;

        //-Top Trainer
        _topTrainer1 = cpu;

        //--Enabling the second unit HUD for doubles
        for( int i = 0; i < _enemyTrainerHUDs.Count; i++ )
            _enemyTrainerHUDs[i].gameObject.SetActive( true );
        
        //--Bottom Trainer
        _bottomTrainer1 = player;
        _bottomTrainer1.InitializePartyScreen();
        // _playerMenus.SetActive( true );

        //--Enabling the second unit HUD for doubles
        for( int i = 0; i < _playerHUDs.Count; i++ )
            _playerHUDs[i].gameObject.SetActive( true );

        AudioController.Instance.PlayMusic( cpu.BattleTheme, 10f );

        StartCoroutine( BattleSetup( true, true, true, true, true, arena ) );
    }

    public void InitializeAISingles( BattleTrainer topTrainer, BattleTrainer bottomTrainer, Action<BattleResults> deliverBattleResults, StadiumArena arena = null )
    {
        _battleType = BattleType.AI_Singles;
        OnDeliverBattleResults = deliverBattleResults;

        //--Top Court CPU Trainer
        _topTrainer1 = topTrainer;

        //--Bottom Court CPU Trainer
        _bottomTrainer1 = bottomTrainer;

        int coin = UnityEngine.Random.Range( 0, 2 );
        MusicTheme theme = coin == 0 ? topTrainer.BattleTheme : bottomTrainer.BattleTheme;
        AudioController.Instance.PlayMusic( theme, 5f );

        StartCoroutine( BattleSetup( true, false, true, false, false, arena ) );
    }

    private IEnumerator BattleSetup( bool bottom1, bool bottom2, bool top1, bool top2, bool battleMenu, StadiumArena arena )
    {
        _unitInSelectionIndex = 0;
        PushState( _busyState );
        yield return null;

        yield return BattleArena.PrepareArena( this, arena );

        DisplayTrainerHUDs( bottom1, bottom2, top1, top2 );

        yield return BeginBattle();
    }

    public void AddAITrainer( BattleAI ai )
    {
        _activeAITrainers.Add( ai );
    }

    public void AssignUnits_1v1( BattleUnit playerUnit, BattleUnit enemyUnit )
    {
        _playerUnits.Add( playerUnit );
        _enemyUnits.Add( enemyUnit );
        Field.AddCourts( CourtLocation.TopCourt, _enemyUnits, _topTrainer1 );
        Field.AddCourts( CourtLocation.BottomCourt, _playerUnits, _bottomTrainer1 );
    }

    public void AssignUnits_2v2( List<BattleUnit> playerUnits, List<BattleUnit> enemyUnits )
    {
        _playerUnits = playerUnits;
        _enemyUnits = enemyUnits;
        Field.AddCourts( CourtLocation.TopCourt, _enemyUnits, _topTrainer1 );
        Field.AddCourts( CourtLocation.BottomCourt, _playerUnits, _bottomTrainer1 );
    }

    //--When a Wild Battle is triggered by WildPokemonEvents.OnPlayerEncounter (a player runs into a wild mon),
    //--the BattleController's InitWildBattle() is called. That method eventually passes the Encounter's reference
    //--to the BattleSystem so that BattleState_Setup can properly call Setup() on the EnemyUnit to properly add the
    //--Wild Encounter as the EnemyUnit's Pokemon
    private void AssignWildPokemon( WildPokemon wildPokemon )
    {
        WildPokemon = _topTrainer1.Party[0]; //--this is the cloned instance actively taking part in the battle
        EncounteredPokemon = wildPokemon;
    }

    //--Need to make a round start phase!
    public IEnumerator BeginBattle()
    {
        Field.SetWeather( WeatherController.Instance.CurrentWeather );
        RoundLog.Add( $"===[Beginning Battle]===" );
        if( BattleType == BattleType.WildBattle_1v1 )
            RoundLog.Add( $"{BottomTrainer1?.TrainerName} vs {WildPokemon?.NickName}" );
        else
            RoundLog.Add( $"{BottomTrainer1?.TrainerName} vs {TopTrainer1?.TrainerName}" );

        List<BattleUnit> activePokemon = GetActiveUnits();

        yield return new WaitUntil( () => !_battleArena.CMBrain.IsBlending );

        yield return null;
        //--Check for weather-setting abilites, and execute OnEnterWeather on every active pokemon per weather ability check.
        //--I can probably put the second loop inside the if check, but let's see if this works first --11/30/25

        //--Run all on enter abilities
        foreach( var unit in activePokemon )
        {
            RoundLog.Add( $"Go, {unit.Pokemon.NickName}!" );

            unit.Pokemon.Ability?.OnAbilityEnter?.Invoke( unit.Pokemon, GetOpposingUnits( unit ), Field );

            unit.SetFlagActive( UnitFlags.ChoiceItem, false );
            unit.SetLastUsedMove( null );
            unit.Pokemon.BattleItemEffect?.OnItemEnter?.Invoke( unit );

            yield return null;

            foreach( var unitCheckStatusChange in activePokemon )
            {
                AddToEventQueue( () => ShowStatusChanges( unitCheckStatusChange ) );
                yield return null;
                yield return WaitForEventQueue();
            }
            
            yield return WaitForUIQueue();

            //--Turns taken in battle is defaulted to -1 so that we can simply increment a newly switched in pokemon at the very end of a round
            //--along side every other pokemon on the field. this would make a newly swapped in pokemon have taken 0 turns in battle
            //--for the first turn you can actually choose a command for them, which is correct.
            unit.ResetTurnsTakenInBattle(); //--Sets turns taken to -1
            unit.IncreaseTurnsTakenInBattle(); //--Since this is the beginning of a battle, the end of a round hasn't happened yet, so we increment here in its place, setting each turn taken to 0
            yield return new WaitForSeconds( 0.25f );
        }

        yield return new WaitForSeconds( 0.25f );

        IncrementRounds();

        if( BattleType == BattleType.AI_Singles || BattleType == BattleType.AI_Doubles )
            PushState( _aiTurnState ); //--ai battles don't use the player's battle menu. i'll add some other navigable spectator menu instead
        else
        {
            //--Finally enter and open the battle menu
            GlobalReferences.Instance.MenuManager.EnterBattleMenuTree();
            PushState( _actionSelectState );
        }
    }

    public void TriggerAbilityCutIn( Pokemon pokemon )
    {
        AddToUIQueue( () => _abilityCutIn.CutIn( pokemon, Field.GetUnitCourt( pokemon ).Location ) );
        RoundLog.Add( $"{pokemon.NickName}'s Ability {pokemon.AbilityID} cut-in triggered!" );
    }

    public void SetForcedSwitch( bool value )
    {
        _isForcedSwitch = value;
        //--need to deconstruct what exactly this is doing. i know it's sorta blocking battle progression to allow for
        //--switches to be made
        //--but i'm a better coder now, and i can probably rely on a callback or something to 
        //--handle whatever this is handling, which will be better situationally
        //--but yeah figure out what this is actually doing and what we might be able to do about it
        //--and if it is going to be necessary even at all once we migrate the fainted pokemon replacement code out of
        //--HandleFaintedPokemon() to ReplaceFaintedPokemon()
        //--it's likely we only need this for phaze/pivot move based switches, in which case those can absolutely use a
        //--callback instead
    }

    public void SetHandleFaintCompleted( bool value )
    {
        HandleFaintCompleted = value;
    }

    public void SetAIHardSwitch( bool value )
    {
        _isAIHardSwitch = value;
    }

    public bool IsPokemonSelectedToShift( Pokemon pokemon )
    {
        // Debug.Log( "Checking if Pokemon is already selected" );
        //--We need to use the _commandList instead of the _commandQueue, because the queue doesn't get filled until all commands are added to the list
        //--The list then sorts itself appropriately, and feeds everything into the queue for the queue to run or dequeue accordingly.
        foreach( IBattleCommand command in CommandList )
        {
            // Debug.Log( command.GetType() );
            if( command is SwitchPokemonCommand )
            {
                var switchCommand = command as SwitchPokemonCommand;
                // Debug.Log( $"Command is a SwitchPokemonCommand to switch in: {switchCommand.GetPokemon().NickName}" );
                // Debug.Log( $"The Selected Pokemon to shift is: {pokemon.NickName}" );
                if( switchCommand.GetPokemon() == pokemon )
                {
                    return true;
                }
            }
        }

        return false;
    }

    public List<BattleUnit> GetActiveUnits()
    {
        List<BattleUnit> activePokemon = new();

        for( int i = 0; i < _playerUnits.Count; i++ )
            activePokemon.Add( _playerUnits[i] );

        for( int i = 0; i < _enemyUnits.Count; i++ )
            activePokemon.Add( _enemyUnits[i] );

        if( _battleFlags[BattleFlag.TrickRoom] )
            activePokemon = activePokemon.OrderBy( u => u.Pokemon.Speed ).ToList();
        else
            activePokemon = activePokemon.OrderByDescending( u => u.Pokemon.Speed ).ToList();

        return activePokemon;
    }

    public BattleUnit GetPokemonBattleUnit( Pokemon pokemon )
    {
        var activePokemon = GetActiveUnits();
        BattleUnit unit = null;

        // Debug.Log( $"[Get BattleUnit] Looking for {pokemon.NickName}'s ({pokemon.PID}) BattleUnit" );
        for( int i = 0; i < activePokemon.Count; i++ )
        {
            // Debug.Log( $"[Get BattleUnit] Checking {activePokemon[i]}, pokemon is: {activePokemon[i].Pokemon.NickName} ({pokemon.PID})" );
            
        if( pokemon.PID == activePokemon[i].Pokemon.PID )
                unit = activePokemon[i];
        }

        // if( unit != null )
            // Debug.Log( $"[Get BattleUnit] Get Battle Unit {unit.Pokemon.NickName} ({pokemon.PID})" );
        // else
            // Debug.Log( $"[Get BattleUnit] Unit not in battle or not found!" );
            
        return unit;
    }

    public List<BattleUnit> GetAllyUnits( BattleUnit unit )
    {
        if( _playerUnits.Contains( unit ) )
            return _playerUnits;
        else if( _enemyUnits.Contains( unit ) )
            return _enemyUnits;
        
        Debug.LogError( $"Unit not found! Uh oh!" );
        return null;
    }

    public List<BattleUnit> GetOpposingUnits( BattleUnit unit )
    {
        if( _playerUnits.Contains( unit ) )
            return _enemyUnits;
        else if( _enemyUnits.Contains( unit ) )
            return _playerUnits;
        
        Debug.LogError( $"Unit not found! Uh oh!" );
        return null;
    }

    public List<BattleUnit> GetAllyUnits( Pokemon pokemon )
    {
        if( _bottomTrainer1.Party.Contains( pokemon ) )
            return _playerUnits;
        else if( _topTrainer1.Party.Contains( pokemon ) )
            return _enemyUnits;
        
        Debug.LogError( $"Unit not found! Uh oh!" );
        return null;
    }

    public List<BattleUnit> GetOpposingUnits( Pokemon pokemon )
    {
        if( _bottomTrainer1.Party.Contains( pokemon ) )
            return _enemyUnits;
        else if( _topTrainer1.Party.Contains( pokemon ) )
            return _playerUnits;
        
        Debug.LogError( $"Unit not found! Uh oh!" );
        return null;
    }

    public List<Pokemon> GetAllyParty( Pokemon pokemon )
    {
        if( TopTrainer1.Party.Contains( pokemon ) )
            return TopTrainer1.Party;
        else
            return BottomTrainer1.Party;
    }

    public List<Pokemon> GetOpposingParty( Pokemon pokemon )
    {
        if( TopTrainer1.Party.Contains( pokemon ) )
            return BottomTrainer1.Party;
        else
            return TopTrainer1.Party;
    }

    public List<Pokemon> GetAllyParty( string pid )
    {
        for( int i = 0; i < TopTrainer1.Party.Count; i++ )
        {
            var mon = TopTrainer1.Party[i];
            if( mon.PID == pid )
                return TopTrainer1.Party;
            else
                continue;
        }

        for( int i = 0; i < BottomTrainer1.Party.Count; i++ )
        {
            var mon = BottomTrainer1.Party[i];
            if( mon.PID == pid )
                return BottomTrainer1.Party;
            else
                continue;
        }

        Debug.LogError( $"Pokemon PID not found in either party! You're fucked!" );
        return null;
    }

    public List<Pokemon> GetOpposingParty( string pid )
    {
        for( int i = 0; i < TopTrainer1.Party.Count; i++ )
        {
            var mon = TopTrainer1.Party[i];
            if( mon.PID == pid )
                return BottomTrainer1.Party;
            else
                continue;
        }

        for( int i = 0; i < BottomTrainer1.Party.Count; i++ )
        {
            var mon = BottomTrainer1.Party[i];
            if( mon.PID == pid )
                return TopTrainer1.Party;
            else
                continue;
        }

        Debug.LogError( $"Pokemon PID not found in either party! You're fucked!" );
        return null;
    }

    public bool TryGetOpposingTrainer( BattleTrainer trainer, out BattleTrainer opposingTrainer )
    {
        if( trainer == TopTrainer1 )
        {
            opposingTrainer = BottomTrainer1;
            return true;
        }

        if( trainer == BottomTrainer1 )
        {
            opposingTrainer = TopTrainer1;
            return true;
        }

        opposingTrainer = null;
        return false;
    }

    //--Will call this where necessary in HandleFaintedPokemon()
    //--We won't be applying exp directly to pokemon immediately during battle. instead,
    //--The entire party will gain the combined EXP after battle is over. mons that participated
    //--at all will gain full exp, mons that did not will gain, for now, 75%
    //--I may actually need to place a method that actually applies the exp into the PokemonParty script
    //--since it will occur after battle. or, just have a "post battle" state before the battle system
    //--ends. that sounds more appropriate
    private IEnumerator HandleExpGain( BattleUnit faintedUnit )
    {
        if( BattleType == BattleType.AI_Singles || BattleType == BattleType.AI_Doubles )
            yield break;

        //--Exp Gain
        int expYield = faintedUnit.Pokemon.PokeSO.ExpYield;
        int unitLevel = faintedUnit.Pokemon.Level;
        float trainerBonus = ( BattleType == BattleType.TrainerSingles || BattleType == BattleType.TrainerDoubles ) ? 1.5f : 1f;

        int expGain = Mathf.FloorToInt( expYield * unitLevel * trainerBonus ) / 7;

        //--Effort Points Gain
        int effortYield = faintedUnit.Pokemon.PokeSO.EffortYield;

        //--Add to totals
        TotalPartyExpGain += expGain;
        TotalPartyEffortGain += effortYield;

        // Debug.Log( $"[Battle System][Handle Exp Gain] {faintedUnit.Pokemon.NickName} has fainted! Exp: {TotalPartyExpGain}, EP: {TotalPartyEffortGain}" );

        yield return null;
    }

    public float GetTotalEffectiveness( Move move, BattleUnit target )
    {
        return TypeChart.GetEffectiveness( move.MoveType, target.Pokemon.PokeSO.Type1 ) * TypeChart.GetEffectiveness( move.MoveType, target.Pokemon.PokeSO.Type2 );
    }

    private bool MoveTargetSelfSide( Move move )
    {
        if( move.MoveTarget == MoveTarget.Self )
            return true;

        if( move.MoveTarget == MoveTarget.Ally )
            return true;

        if( move.MoveTarget == MoveTarget.AllySide )
            return true;

        if( move.MoveTarget == MoveTarget.AllField )
            return true;

        return false;
    }

    private void ApplyAbilityStatStageChange( Pokemon attacker, Pokemon target, Stat stat, int change )
    {
        List<StatStage> changes = new(){ new(){ Stat = stat, Change = change } };
        StageChangeSource source = new()
        {
            Pokemon = attacker,
            Source = StageChangeSourceType.Ability,
        };

        target.ApplyStatStageChange( changes, source );
    }

    public bool MoveSuccess( BattleUnit attacker, BattleUnit target, Move move, bool aiCheck = false )
    {
        //--Move Success DB Key
        var key = move.MoveSO.Name;

        if( ( move.MoveSO.Flags.Contains( MoveFlags.Charge ) || move.MoveSO.Flags.Contains( MoveFlags.TwoTurnMove ) ) && MoveSuccessDB.MoveSuccess.ContainsKey( key ) )
        {
            bool needsToCharge = MoveSuccessDB.MoveSuccess[key].OnCheckChargeSuccessSkip?.Invoke( attacker, target, move, this ) ?? false;

            //--If a 2 turn/charge move needs to go through their charge turn, return true success, and skip all other checks.
            if( needsToCharge )
                return true;
        }

        //--This checks if the target of a move is currently protecting itself.
        if( !MoveTargetSelfSide( move ) )
        {
            if( target.Pokemon.TransientStatus?.ID == TransientConditionID.Protect && !move.MoveSO.Flags.Contains( MoveFlags.ProtectIgnore ) )
            {
                AddDialogue( $"{target.Pokemon.NickName} protects itself!" );
                return false;
            }
        }

        if( target.Pokemon.AbilityID == AbilityID.LightningRod && move.MoveType == PokemonType.Electric )
        {
            TriggerAbilityCutIn( target.Pokemon );

            target.Pokemon.AddStatusEvent( StatusEventType.Text, $"{target.Pokemon.NickName} drew in the attack with its Lightning Rod!" );
            ApplyAbilityStatStageChange( attacker.Pokemon, target.Pokemon, Stat.SpAttack, 1 );
            return false;
        }

        if( target.Pokemon.AbilityID == AbilityID.StormDrain && move.MoveType == PokemonType.Water )
        {
            TriggerAbilityCutIn( target.Pokemon );

            target.Pokemon.AddStatusEvent( StatusEventType.Text, $"{target.Pokemon.NickName} drew in the attack with its Storm Drain!" );
            ApplyAbilityStatStageChange( attacker.Pokemon, target.Pokemon, Stat.SpAttack, 1 );
            return false;
        }

        if( target.Pokemon.AbilityID == AbilityID.FlashFire && move.MoveType == PokemonType.Fire )
        {
            TriggerAbilityCutIn( target.Pokemon );
            StatusEffectSource source = new()
            {
                Pokemon = attacker.Pokemon,
                Source = EffectSource.Ability,
            };
            
            target.Pokemon.SetVolatileStatus( VolatileConditionID.FlashFire, source );
            return false;
        }

        if( target.Pokemon.AbilityID == AbilityID.SapSipper && move.MoveType == PokemonType.Grass )
        {
            TriggerAbilityCutIn( target.Pokemon );

            target.Pokemon.AddStatusEvent( StatusEventType.Text, $"{target.Pokemon.NickName} absorbed the attack!" );
            ApplyAbilityStatStageChange( attacker.Pokemon, target.Pokemon, Stat.Attack, 1 );
            return false;
        }

        if( target.Pokemon.AbilityID == AbilityID.WaterAbsorb && move.MoveType == PokemonType.Water )
        {
            TriggerAbilityCutIn( target.Pokemon );

            float maxHP = target.Pokemon.MaxHP;
            int heal = Mathf.CeilToInt( maxHP * 0.25f );
            target.Pokemon.IncreaseHP( heal );
            target.Pokemon.AddStatusEvent( StatusEventType.Heal, $"{target.Pokemon.NickName} absorbed the attack and restored its HP!" );
            return false;
        }
        
        if( GetTotalEffectiveness( move, target ) == 0 && move.MoveSO.MoveCategory != MoveCategory.Status )
        {
            if( !aiCheck )
                AddDialogue( $"It doesn't effect {target.Pokemon.NickName}..." );

            return false;
        }

        if( move.MoveType == PokemonType.Ground && ( target.Pokemon.Ability?.ID == AbilityID.Levitate || target.Flags[UnitFlags.Ungrounded].IsActive ) )
        {
            if( !aiCheck )
                AddDialogue( $"It doesn't effect {target.Pokemon.NickName}..." );

            return false;
        }

        if( move.MoveSO.MoveCategory == MoveCategory.Status && move.MoveSO.MoveEffects.SevereStatus == SevereConditionID.PAR && target.Pokemon.CheckTypes( PokemonType.Electric ) )
        {
            if( !aiCheck )
                AddDialogue( $"It doesn't effect {target.Pokemon.NickName}..." );

            return false;
        }

        if( move.MoveSO.Flags.Contains( MoveFlags.Powder ) && target.Pokemon.CheckTypes( PokemonType.Grass ) )
        {
            if( !aiCheck )
                AddDialogue( $"It doesn't effect {target.Pokemon.NickName}..." );

            return false;
        }

        //--Taunt check. We should really convert the status lists to dictionaries or something...
        if( move.MoveSO.MoveCategory == MoveCategory.Status && attacker.Pokemon.VolatileStatuses.ContainsKey( VolatileConditionID.Taunt ) )
        {
            AddDialogue( $"{attacker.Pokemon.NickName} is taunted! It can't use {move.MoveSO.Name}!" );
            return false;
        }

        //--Priority Blocking
        if( move.Priority > MovePriority.Zero ) 
        {
            //--Quick Guard
            var opposingCourt = Field.GetOpposingCourtLocation( attacker );
            var oppCourtConditions = Field.ActiveCourts[opposingCourt].Conditions;
            if( !MoveTargetSelfSide( move ) && oppCourtConditions.ContainsKey( CourtConditionID.QuickGuard ) )
            {
                if( !aiCheck )
                    AddDialogue( $"{target.Pokemon.NickName} is protected by Quick Guard!" );

                return false;
            }

            if( !MoveTargetSelfSide( move ) && oppCourtConditions.ContainsKey( CourtConditionID.AbilityPriorityGuard ) )
            {
                if( !aiCheck )
                    AddDialogue( $"But it's blocked by the opponent's ability!" );

                return false;
            }

            //--Psychic Terrain
            if( !MoveTargetSelfSide( move ) && Field.Terrain?.ID == TerrainID.Psychic )
            {
                if( !aiCheck )
                    AddDialogue( $"But it's blocked by the Psychic terrain!" );

                return false;
            }
        }

        //--Semi Invulnerability of moves Phantom Force, Fly, Dig, and Dive.
        //--The AI can't ever process a move in the case of this currently (02/12/26), so we should skip this check for the ai altogether until i come up with
        //--an option for the ai to use here. in most cases, the ai should simply attack, or switch to a tank that can defend properly against the move (such as a flying type vs dig)
        if( !aiCheck )
        {
            if( target.Flags[UnitFlags.SemiInvulnerable].IsActive )
            {
                bool hurricane = move.MoveSO.Name == "Hurricane" && target.Pokemon.VolatileStatuses.ContainsKey( VolatileConditionID.SkyHigh );
                bool earthquake = false;
                bool surf = false;

                if( hurricane )
                {
                    AddDialogue( $"The move reaches {target.Pokemon.NickName} up in the sky...!" );
                }
                else if( earthquake )
                {
                    AddDialogue( $"The move shakes the earth around {target.Pokemon.NickName} underground...!" );
                }
                else if( surf )
                {
                    AddDialogue( $"The move disrupts the waters around {target.Pokemon.NickName} underwater...!" );
                }
                else
                {
                    AddDialogue( $"But the move is unable to reach {target.Pokemon.NickName}!" );
                    return false;
                }
            }
        }

        if( move.MoveTarget == MoveTarget.Ally && ( BattleType == BattleType.AI_Singles || BattleType == BattleType.TrainerSingles || target.Pokemon.IsFainted ) )
        {
            if( !aiCheck )
                AddDialogue( $"But the move failed!" );

            return false;
        }

        //--Move Success Database Check
        if( MoveSuccessDB.MoveSuccess.ContainsKey( key ) )
        {
            var moveSuccess = MoveSuccessDB.MoveSuccess[key];
            bool successful = moveSuccess.OnCheckSuccess( attacker, target, move, this );
            
            if( !aiCheck )
            {
                if( successful )
                {
                    if( moveSuccess.SuccessMessage != null )
                        AddDialogue( moveSuccess.SuccessMessage?.Invoke( attacker.Pokemon ) );
                }
                else
                {
                    if( moveSuccess.FailureMessage != null )
                        AddDialogue( moveSuccess.FailureMessage?.Invoke( attacker.Pokemon ) );
                }
            }

            return successful;
        }

        return true;
    }

    public IEnumerator ShowStatusChanges( BattleUnit unit )
    {
        // Debug.Log( $"[Show Status Changes] Unit: {unit}, {unit.Pokemon.NickName}" );
        var pokemon = unit.Pokemon;

        if( pokemon.StatusChanges.Count == 0 )
            yield break;

        while( pokemon.StatusChanges.Count > 0 )
        {
            var statusEvent = pokemon.StatusChanges.Dequeue();

            if( statusEvent.Type == StatusEventType.StatChange )
            {
                if( statusEvent.StageChange > 0 )
                    AudioController.Instance.PlaySFX( SoundEffect.StatUp );
                else
                    AudioController.Instance.PlaySFX( SoundEffect.StatDown );

                // Debug.Log( $"[Show Status Changes] Stat Change Event" );
                yield return unit.Animator.PlayStatChangeAnimation( statusEvent.StageChange );
                yield return null;
                yield return null;
                // Debug.Log( $"[Show Status Changes] Stat Change Event Complete" );
            }

            if( statusEvent.Type == StatusEventType.Damage )
            {
                // Debug.Log( $"[Show Status Changes] Damage Event" );
                AudioController.Instance.PlaySFX( SoundEffect.DamageEffective );
                yield return unit.Animator.PlayTakeDamageAnimation();
                yield return unit.BattleHUD.UpdateHPCoroutine();
                yield return unit.BattleHUD.WaitForHPUpdate();
                // Debug.Log( $"[Show Status Changes] Damage Event Complete" );
            }

            if( statusEvent.Type == StatusEventType.Heal )
            {
                // Debug.Log( $"[Show Status Changes] Heal Event" );
                AudioController.Instance.PlaySFX( SoundEffect.HPRestore );
                yield return unit.Animator.PlayHealAnimation();
                yield return unit.BattleHUD.UpdateHPCoroutine();
                yield return unit.BattleHUD.WaitForHPUpdate();
                // Debug.Log( $"[Show Status Changes] Heal Event Complete" );
            }

            if( statusEvent.Type == StatusEventType.SevereStatusDamage )
            {
                // Debug.Log( $"[Show Status Changes] Severe Status Damage Event" );
                if( pokemon.SevereStatus != null && StatusIconAtlas.StatusIcons[pokemon.SevereStatus.ID].VFX != null )
                {
                    var vfxObj = Instantiate( StatusIconAtlas.StatusIcons[pokemon.SevereStatus.ID].VFX );
                    vfxObj.transform.SetPositionAndRotation( unit.PokeTransform.position, unit.PokeTransform.rotation );
                    Destroy( vfxObj, 2f );
                }

                AudioController.Instance.PlaySFX( SoundEffect.DamageEffective );
                yield return unit.Animator.PlayTakeDamageAnimation();
                yield return unit.BattleHUD.UpdateHPCoroutine();
                yield return unit.BattleHUD.WaitForHPUpdate();
                // Debug.Log( $"[Show Status Changes] Severe Status Damage Event Complete" );
            }

            if( statusEvent.Type == StatusEventType.SevereStatusPassive )
            {
                // Debug.Log( $"[Show Status Changes] Severe Status Passive Event" );
                if( pokemon.SevereStatus != null && StatusIconAtlas.StatusIcons[pokemon.SevereStatus.ID].VFX != null )
                {
                    var vfxObj = Instantiate( StatusIconAtlas.StatusIcons[pokemon.SevereStatus.ID].VFX );
                    vfxObj.transform.SetPositionAndRotation( unit.PokeTransform.position, unit.PokeTransform.rotation );
                    Destroy( vfxObj, 2f );
                }
                // Debug.Log( $"[Show Status Changes] Severe Status Passive Event Complete" );
            }

            // Debug.Log( $"[Show Status Changes] Checking if there's a message to add" );
            if( !string.IsNullOrEmpty( statusEvent.Message ) )
            {
                // Debug.Log( $"[Show Status Changes] Message isn't null! Message: {statusEvent.Message}" );
                AddDialogue( statusEvent.Message );
            }

            yield return null;
            yield return WaitForUIQueue();
        }

    }

    //--Check to see if a pokemon is fainted
    //--I think i should...oh. I did add FNT as a status condition
    //--I should utilize that instead of adding a random bool to each pokemon.
    //--FNT should probably be applied immediately in the case that a pokemon's HP
    //--reahces <= 0. I need to then figure out a way to manage the Command Queue
    //--in case of a faint. In singles, all input commands are cleared after a pokemon
    //--faints. this works because the priority and status updates function in a way that
    //--unit switching and items will always go first, then moves will be run with
    //--respect to priority and unit speed, and then the board state will update
    //--with field effects or status effects ticking appropriately as the final thing
    //--CheckForFainted() should perhaps therefore be called in two places.
    //--Once after each move used by a pokemon currently out (total of 4 assuming doubles)
    //--or in the case of a move's recoil, or things like life orb, rough skin, other abilities, etc
    //--and then once after game board update in the case of statuses like BRN, FRST, PSN, TOX
    public IEnumerator CheckForFaint( BattleUnit checkUnit )
    {
        // Debug.Log( $"[Move Command][UI Queue][Check For Faint] Checking for faint on {checkUnit.Pokemon.NickName}" );
        if( checkUnit.Pokemon.CurrentHP >= 1 )
            yield break;
        else
            checkUnit.Pokemon.CurrentHP = 0;

        if( checkUnit.Pokemon.IsFainted )
            yield break; //--If the pokemon has already fainted from an earlier phase check, we shouldn't run this

        checkUnit.Pokemon.CureSevereStatus(); //--Clear any potential Severe Status, which would prevent FNT from being assigned
        checkUnit.Pokemon.ClearAllVolatileStatus(); //--This also happens on faint, so it should be taken care of. Reminder to do so on switch too
        checkUnit.Pokemon.CureTransientStatus();
        checkUnit.Pokemon.CureAllBindingStatuses();
        checkUnit.ResetTurnsTakenInBattle();
        checkUnit.SetFlagActive( UnitFlags.ChoiceItem, false );
        checkUnit.SetUnitTrapped( false );
        checkUnit.SetLastUsedMove( null );
        checkUnit.Pokemon.ClearStatStages();

        checkUnit.Pokemon.SetFainted(); //--Set fainted status condition
        yield return checkUnit.Animator.PlayFaintAnimation(); //--fainted animation placeholder

        checkUnit.SetFlagActive( UnitFlags.FaintedPreviousTurn, true );

        if( _bottomTrainer1.Party.Contains( checkUnit.Pokemon ) )
        {
            checkUnit.Pokemon.Ability?.OnAbilityExit?.Invoke( checkUnit.Pokemon, _enemyUnits, Field );
            checkUnit.Pokemon.BattleItemEffect?.OnItemExit?.Invoke( checkUnit );
            Field.Weather?.OnExitWeather?.Invoke( checkUnit.Pokemon );
            Field.Terrain?.OnExitTerrain?.Invoke( checkUnit );

            var courtEffects = Field.GetUnitCourt( checkUnit ).Conditions;
            foreach( var effect in courtEffects )
                effect.Value.OnExitCourt?.Invoke( checkUnit, Field );

            AddDialogue( $"Your {checkUnit.Pokemon.NickName} fainted!" );
            yield return WaitForUIQueue();
        }
        else
        {
            if( checkUnit.Pokemon == WildPokemon )
            {
                AddDialogue( $"The wild {checkUnit.Pokemon.NickName} fainted!" );
                yield return WaitForUIQueue();
            }
            else if( BattleType == BattleType.TrainerSingles || BattleType == BattleType.TrainerDoubles || BattleType == BattleType.AI_Singles || BattleType == BattleType.AI_Doubles )
            {
                checkUnit.Pokemon.Ability?.OnAbilityExit?.Invoke( checkUnit.Pokemon, _playerUnits, Field );
                checkUnit.Pokemon.BattleItemEffect?.OnItemExit?.Invoke( checkUnit );
                Field.Weather?.OnExitWeather?.Invoke( checkUnit.Pokemon );
                Field.Terrain?.OnExitTerrain?.Invoke( checkUnit );

                var courtEffects = Field.GetUnitCourt( checkUnit ).Conditions;
                foreach( var effect in courtEffects )
                    effect.Value.OnExitCourt?.Invoke( checkUnit, Field );
                    
                AddDialogue( $"The Enemy {checkUnit.Pokemon.NickName} fainted!" );
                yield return WaitForUIQueue();
            }
        }

        yield return HandleFaintedPokemon( checkUnit );
        yield return null;
    }

    public bool CheckForBattleOver( List<Pokemon> activePokemon, Pokemon nextPokemon )
    {
        Debug.Log( $"[Battle System] Checking if the battle has ended..." );

        if( nextPokemon == null && activePokemon.Count == 0 )
        {
            Debug.Log( $"[Battle System] Battle is over!" );
            BattleOver = true;
            return true;
        }
        else
            return false;
    }

    public void SetTopVictory( bool value )
    {
        _topVictory = value;
    }

    public void SetBottomVictory( bool value )
    {
        _bottomVictory = value;
    }

    //--Command Level
    public IEnumerator HandleFaintedPokemon( BattleUnit faintedUnit )
    {
        FaintedUnits.Add( faintedUnit );

        List<IBattleCommand> commandsToRemove = new();
        bool removeFaintedUnitFromQueue = false;
        //--Get the fainted unit's commands from the command queue, if it had any, and if there was only one single target command left also get that for removal
        foreach( var command in CommandQueue )
        {
            if( faintedUnit.Pokemon.CurrentHP > 0 )
                break;
                
            //--If the command's user is the fainted unit, we flag it for removal from the queue
            if( command.User.Pokemon == faintedUnit.Pokemon )
                removeFaintedUnitFromQueue = true;

            //--In a singles battle, if the alive pokemon has a command in the queue that targets the fainted pokemon (in the case a pokemon fainted from recoil or something),
            //--then we need to grab it up for removal. Attacking moves do not go off post-faint in single battles. I may be able to clean up my double battle re-targeting
            //--by handling that here instead of where ever the hell it's handled in the run queue state. And i really do need to clean that logic up lol it's ugly as hell. --03/25/26. --this was taken care of a couple of weeks ago. doubles re-targeting was left alone and ugly, though. --5/12/26
            if( BattleType == BattleType.TrainerSingles || BattleType == BattleType.AI_Singles )
            {
                if( CommandQueue.Count == 1 && command is UseMoveCommand moveCommand )
                {
                    if( moveCommand.SingleTarget.Pokemon == faintedUnit.Pokemon )
                        commandsToRemove.Add( moveCommand );
                }
            }
        }

        //--Remove Fainted Unit's command from the queue
        if( removeFaintedUnitFromQueue )
            RemoveUnitCommandFromQueue( faintedUnit );

        //--If there was only 1 more command found from the still alive mon that targeted the fainted unit, remove it. Attacks do not go off post-faint in single battles.
        if( commandsToRemove.Count > 0 )
        {
            for( int i = 0; i < commandsToRemove.Count; i++ )
                RemoveCommandFromQueue( commandsToRemove[i ] );
        }

        yield return _runCommandQueueState.ReorderCommands();

        yield return new WaitUntil( () => !_isForcedSwitch );
        yield return null;

        SetHandleFaintCompleted( true );
    }

    public IEnumerator ReplaceFaintedPokemon( BattleUnit faintedUnit )
    {
        //--If Player Unit has fainted
        if( _playerUnits.Contains( faintedUnit ) )
        {
            //--For singles BattleTypes, we immediately clear the queue and let the player change pokemon
            //--if they have any more remaining in their party. if not, the battle ends, the player should be
            //--brought back to the last visited poke center
            var activePokemon = _playerUnits.Select( u => u.Pokemon ).Where( p => p.CurrentHP > 0 ).ToList();
            var nextPokemon = BottomTrainer1.GetHealthyPokemon( dontInclude: activePokemon );

            if( CheckForBattleOver( activePokemon, nextPokemon ) )
            {
                _topVictory = true;
                yield return PostBattleScreen();
                yield break;
            }
            else if( nextPokemon == null && activePokemon.Count > 0 )
            {
                //--Continue the battle using the active pokemon. this is for double battles, where you lose an active mon and have no more left in your party to send out.
                // _playerUnits.Remove( faintedUnit );
                //--Create a function to set the fainted unit's hud to a nice fat pokeball X like in SV
                
            }
            else if( nextPokemon != null )
            {
                if( faintedUnit.IsAI )
                {
                    faintedUnit.BattleAI.Blackboard.UpdateTeamPieceValues();
                    SetForcedSwitch( true );
                    var switchIn = faintedUnit.BattleAI.RequestedForcedSwitch();
                    yield return CommandCenter.PerformSwitchPokemonCommand( switchIn, faintedUnit, true );
                    yield return new WaitUntil( () => !_isForcedSwitch );
                }
                else
                {
                    yield return CommandCenter.ForcedSwitchPartyMenu( faintedUnit );
                    yield return new WaitUntil( () => !_isForcedSwitch );
                }
            }
        }
        else //--If Enemy Unit has fainted
        {
            //--For singles BattleTypes, we immediately clear the queue. In the case of an enemy trainer,
            //--we send out their next available pokemon, and if not, the battle is ended because the player won
            if( faintedUnit.Pokemon == WildPokemon )
            {
                _bottomVictory = true;
                yield return HandleExpGain( faintedUnit );
                yield return PostBattleScreen();
                yield break;
            }
            else
            {
                //--Add exp gained from the fainted enemy mon to the exp gained pool. then we can go ahead and handle force-switching/ending the battle
                yield return HandleExpGain( faintedUnit );
                var activeEnemyPokemon = _enemyUnits.Select( u => u.Pokemon ).Where( p => p.CurrentHP > 0 ).ToList();
                var remainingPokemon = TopTrainer1.GetHealthyPokemon( dontInclude: activeEnemyPokemon );

                if( CheckForBattleOver( activeEnemyPokemon, remainingPokemon ) )
                {
                    _bottomVictory = true;
                    yield return PostBattleScreen();
                    yield break;
                }
                else if( remainingPokemon == null && activeEnemyPokemon.Count > 0 )
                {
                    //--Continue the battle using the active pokemon. this is for double battles, where you lose an active mon and have no more left in your party to send out.
                    // _enemyUnits.Remove( faintedUnit );
                    //--Create a function to set the fainted unit's hud to a nice fat pokeball X like in SV
                }
                else if( remainingPokemon != null )
                {
                    faintedUnit.BattleAI.Blackboard.UpdateTeamPieceValues();
                    SetForcedSwitch( true );
                    var switchIn = faintedUnit.BattleAI.RequestedForcedSwitch();
                    yield return CommandCenter.PerformSwitchPokemonCommand( switchIn, faintedUnit, true );
                    yield return new WaitUntil( () => !_isForcedSwitch );
                }
            }
        }
    }

    public void ClearFaintedPokemonList()
    {
        FaintedUnits.Clear();
    }

    public IEnumerator ThrowPokeball( Item ball )
    {
        // var playerBallPosition = PlayerReferences.Instance.PlayerCenter.position;
        var playerBallPosition = _bottomTrainer1.TrainerCenter.transform.position;
        _playerInventory.UsePokeball( ball );

        PokeballItemSO ballItem = (PokeballItemSO)ball.ItemSO;
        PokeBallType ballType = ballItem.BallType;

        AddDialogue( $"You threw a {ball.ItemSO.Name}!" );
        yield return WaitForUIQueue();

        var thrownBall = Instantiate( _thrownPokeBall, playerBallPosition, Quaternion.identity );
        var originalPos = _enemyUnits[0].transform;
        Vector3 originalScale = _enemyUnits[0].transform.localScale;
        Vector3 ballBouncePos = new ( 0f, 0.5f, 0f );

        thrownBall.GetComponentInChildren<PokeballAnimator>().SetBallSprite( ball.ItemSO.Icon );

        AudioController.Instance.PlaySFX( SoundEffect.BattleBallThrow );
        var sequence = DOTween.Sequence();
        sequence.Append( thrownBall.transform.DOJump( _enemyUnits[0].transform.position, 3f, 1, 0.75f ) );
        sequence.Append( thrownBall.transform.DOJump( _enemyUnits[0].transform.position + ballBouncePos, 1f, 1, 0.75f ) );

        yield return sequence.WaitForCompletion();
        yield return _enemyUnits[0].Animator.PlayCaptureAnimation( thrownBall.transform );
        AudioController.Instance.PlaySFX( SoundEffect.BattleBallDrop );
        yield return thrownBall.transform.DOMoveY( originalPos.position.y, 0.5f ).WaitForCompletion();

        _singleTargetCamera.LookAt = thrownBall.transform;
        _singleTargetCamera.gameObject.SetActive( true );

        int shakeCount = TryToCatchPokemon( _enemyUnits[0].Pokemon, (PokeballItemSO)ball.ItemSO );
        // Debug.Log( _enemyUnit.PokeSO.CatchRate );
        // Debug.Log( $"Shake Count: {shakeCount}" );

        for( int i = 0; i < Mathf.Min( shakeCount, 3 ); i++ )
        {
            yield return new WaitForSeconds( 0.5f );
            AudioController.Instance.PlaySFX( SoundEffect.BattleBallShake );
            yield return thrownBall.GetComponentInChildren<PokeballAnimator>().TryCaptureShake();
        }

        if( shakeCount == 4 )
        {
            //--Pokemon is Caught
            AudioController.Instance.PlaySFX( SoundEffect.BattleBallClick );
            yield return new WaitUntil( () => !AudioController.Instance.IsPlayingSFX );
            AudioController.Instance.PlaySFX( SoundEffect.CatchSuccess );
            AddDialogue( $"{_enemyUnits[0].Pokemon.NickName} was caught!" );
            yield return WaitForUIQueue();
            yield return thrownBall.GetComponentInChildren<PokeballAnimator>().Fadeout( 1.5f, true );
            
            _singleTargetCamera.gameObject.SetActive( false );
            Destroy( thrownBall );
            yield return HandleExpGain( _enemyUnits[0] );
            //--Pokemon is added to party post battle, so it doesn't gain exp from itself
            yield return PostBattleScreen( _enemyUnits[0].Pokemon, ballType );
        }
        else
        {
            //--Pokemon eats your ass
            yield return new WaitForSeconds( 1f );
            yield return thrownBall.GetComponentInChildren<PokeballAnimator>().Fadeout( 0.25f, false );
            yield return _enemyUnits[0].Animator.PlayBreakoutAnimation( originalPos );
            _singleTargetCamera.gameObject.SetActive( false );

            Destroy( thrownBall );

            if( shakeCount == 0 )
                AddDialogue( $"It broke free!" );
            if( shakeCount == 1 )
                AddDialogue( $"Argh, almost caught!" );
            if( shakeCount == 2 )
                AddDialogue( $"Shoot, it was so close!" );
            if( shakeCount == 3 )
                AddDialogue( $"F U C K     ! ! !" );

            yield return WaitForUIQueue();
        }
    }

    private int TryToCatchPokemon( Pokemon pokemon, PokeballItemSO pokeball ){
        // Debug.Log( $"Ball Catchrate: {pokeball.CatchRate}" );
        float a = ( 3 * pokemon.MaxHP - 2 * pokemon.CurrentHP ) * pokemon.PokeSO.CatchRate * pokeball.CatchRate * SevereConditionsDB.GetStatusBonus( pokemon.SevereStatus ) / ( 3 * pokemon.MaxHP );

        if( a >= 255 )
            return 4;

        float b = 1048560 / Mathf.Sqrt( Mathf.Sqrt( 16711680 / a) );

        int shakeCount = 0;

        while( shakeCount < 4 ){
            if( UnityEngine.Random.Range( 0, 65535 ) >= b )
                break;

            shakeCount++;
        }

        return shakeCount;
    }

    public IEnumerator PostBattleScreen( Pokemon caughtPokemon = null, PokeBallType ball = PokeBallType.PokeBall )
    {
        // _battleStateEnum = BattleStateEnum.Busy;
        // SetBusyState();
        WaitForSeconds wait = new( 0.5f );

        //--Add Caught Pokemon to Party here AFTER exp calculations, so it doesn't gain EXP from itself being caught LOL
        if( caughtPokemon != null)
            PlayerReferences.Instance.PlayerTrainer.AddPokemon( caughtPokemon, ball );

        //--10/19/26--We removed this. this was actually quite good, i had forgotten that i added a neat callback to battle trainers like this
        //--however we now need something the battle system uses universally that can be used conditionally per the originating battle caller.
        //--a callback passed in from the battle caller allows us to do all sorts of things in unique circumstances, and will almost certainly
        //--be useful for story-related triggers n stuff. so for this reason, as good as this was, we have out grown these action calls.
        //--We may eventually want a "CaughtPokemonManager" class of some kind that more properly handles capturing a pokemon
        //--such as allowing inspection, sending to box or bench, releasing immediately, etc.

        // //--Post Trainer Battle
        // if( BattleType == BattleType.TrainerSingles || BattleType == BattleType.TrainerDoubles )
        //     _topTrainer1.OnDefeated?.Invoke();

        // if(  BattleType == BattleType.AI_Singles || BattleType == BattleType.AI_Doubles )
        // {
        //     _topTrainer1.OnDefeated?.Invoke();
        //     _bottomTrainer1.OnDefeated?.Invoke();
        // }

        yield return wait;
        EndBattle();
    }

    //--10/16/26--End Battle Adjustments/Rewrite
    //--step one should probably be to make this a coroutine
    //--step two is that it should probably be its own battle state
    //--a lot of issues that it currently has have to do with certain systems continuing to run
    //--even though a battle has ended, such as item ticks, or weather duration messages.
    //--the weather message is the biggest example, and the situation that breaks the most
    //--"the rain continues to fall" will have its message left up on screen after a battle has ended
    //--but the round end phases shouldn't continue to run to begin with if the battle has ended
    //--if a battle ends due to burn damage, round end phases should be aborted on the spot, and have all events dequeued
    //--this isn't directly related, but fainted pokemon replacement handling is also currently wrong. it's done the gen3 way currently
    //--fainted pokemon replacement should actually be the final round end phase. all round end phases play through before a fainted pokemon gets replaced
    //--so it makes sense it's simply a round end phase. it would then also get aborted when a battle has ended instead of making the player send out a replacement
    //--only for the battle to immediately end after
    public void EndBattle()
    {
        StopCoroutine( _runCommandQueueState.ExecuteCommandQueue() );
        StopCoroutine( WaitForUIQueue() );
        StopCoroutine( UIQueueRunner() );
        _uiQueue.Clear();
        
        ExitUnits(); //--Calls OnExit on active pokemon for weather and held items
        ClearCourts();

        if( BattleType == BattleType.AI_Singles || BattleType == BattleType.AI_Doubles )
        {
            foreach( var unit in _playerUnits )
            {
                unit.SetAI( false );
            }
        }

        for( int i = 0; i < _playerUnits.Count; i++ )
        {
            _playerUnits[i].Animator.Reset();
        }

        for( int i = 0; i < _enemyUnits.Count; i++ )
        {
            _enemyUnits[i].Animator.Reset();
        }

        if( BattleType == BattleType.WildBattle_1v1 )
        {
            EncounteredPokemon.Despawn();
            EncounteredPokemon = null;
        }

        _playerUnits.Clear();
        _enemyUnits.Clear();

        CommandQueue.Clear();
        CommandList.Clear();

        _battleArena.AfterBattleCleanup();
        
        DisplayTrainerHUDs( false, false, false, false );
        _playerMenus.SetActive( false );

        Field.SetWeather( WeatherConditionID.None );

        BattleIsActive = false;
        BattleOver = false;
        GameStateController.Instance.GameStateMachine.Pop();
        AudioController.Instance.PlayMusic( AudioController.Instance.LastOverworldTheme, 5f );

        OnBattleEnded?.Invoke();

        int exp = TotalPartyExpGain;
        int ep = TotalPartyEffortGain;
        TotalPartyExpGain = 0;
        TotalPartyEffortGain = 0;

        if( !_allowEXP && ( BattleType != BattleType.AI_Singles || BattleType != BattleType.AI_Doubles ) )
        {
            _postBattleSummary.gameObject.SetActive( true );
            _postBattleSummary.RunBattleSummary( exp, ep );
        }

        foreach( var aiTrainer in _activeAITrainers )
        {
            aiTrainer.gameObject.SetActive( false );
        }

        _activeAITrainers.Clear();

        // Debug.Log( RoundLog.ToString() );
        string path = Application.persistentDataPath + "/BattleLog.txt";
        System.IO.File.AppendAllText( path, RoundLog.ToString() + "\n" );
        RoundLog.Clear();

        BattleResults results = new()
        {
            BattleCompleted = true,
            BattleType = BattleType,

            TopTrainerVictory = _topVictory,
            BottomTrainerVictory = _bottomVictory,

            TopTrainer = _topTrainer1,
            BottomTrainer = _bottomTrainer1,
        };

        _topVictory = false;
        _bottomVictory = false;

        OnDeliverBattleResults?.Invoke( results );
    }

    private IEnumerator NextUnitInSelection()
    {
        PlayerBattleMenu.OnPauseState?.Invoke();
        //--Eventually we'll delay for things like animations and trigger other visual setups, like potentially showing the chosen action above the previous unit
        //--these things might as well be coroutines since there'll be tweening involved, so the delay can be built into the general duration of them
        yield return new WaitForSeconds( 0.5f );

        // Debug.Log( $"[Move Command] Current unit index in selection: {_unitInSelectionState}" );

        if( ActivePlayerUnitsCount == _playerUnits.Count )
        {
            var prevUnit = UnitInSelectionState;
            _unitInSelectionIndex++;
                
            if( _unitInSelectionIndex > ActivePlayerUnitsCount - 1 )
                _unitInSelectionIndex = Mathf.Clamp( _unitInSelectionIndex, 0, ActivePlayerUnitsCount - 1 );
            else if( !_playerUnits[_unitInSelectionIndex].Flags[UnitFlags.Charging].IsActive )
                PlayerBattleMenu.OnUnpauseState?.Invoke();

            var currentUnit = UnitInSelectionState;

            //--In the case of doubles, the first mon in selection has their two turn moves checked and handled in ActionSelectState.
            //--HandleTwoTurnMoves ends up here in NextUnitSelection, where we increment the unit selection index. If that index is actually incremented
            //--We need to check to see if the new mon has to have a two turn move handled. Also, should there ever be three mons on the field, this flow
            //--should theoretically just continue infinitely until all unit selection indices have their two turn moves resolved.
            if( currentUnit.Pokemon.PID != prevUnit.Pokemon.PID )
                HandleTwoTurnMoves( _playerUnits[_unitInSelectionIndex] );
        }

        // Debug.Log( $"[Move Command] Next unit index in selection: {_unitInSelectionState}" );

        yield return null;
    }

    public void BeginAIActionSelect()
    {
        if( StateMachine.CurrentState == _actionSelectState )
        {
            PopState();
            PushState( _aiTurnState );
        }
    }

    public void BeginCommandQueueState()
    {
        if( StateMachine.CurrentState == _aiTurnState )
            PopState();

        PushState( _runCommandQueueState );
    }

    public void ReturnToPreviousUnitInSelection()
    {
        // Debug.LogError( $"Returning to previous unit from {UnitInSelectionState.Pokemon.NickName}" );
        SetUnitInSelectionState( UnitInSelectionIndex - 1 );
        // Debug.LogError( $"{UnitInSelectionState.Pokemon.NickName} was previous unit. Removing their command...(Current Command Count: {CommandList.Count})" );
        RemoveUnitCommandFromGatheringQueue( UnitInSelectionState );
        // Debug.LogError( $"Attempted removing {UnitInSelectionState.Pokemon.NickName}'s previous command. (Current Command Count: {CommandList.Count})" );
    }

    public void RemoveUnitCommandFromGatheringQueue( BattleUnit unit )
    {
        int commandIndex = -1;
        for( int i = 0; i < CommandList.Count; i++ )
        {
            var command = CommandList[i];

            if( command.User.Pokemon == unit.Pokemon )
            {
                // Debug.LogError( $"Unit in selection: {UnitInSelectionState.Pokemon.NickName}, unit passed: {unit.Pokemon.NickName}, command's user: {command.User.Pokemon.NickName}, at command list index {i}. Breaking from loop...");
                commandIndex = i;
                break;
            }
        }

        if( commandIndex >= 0 )
        {
            CommandList.RemoveAt( commandIndex );
            OnCommandRemoved?.Invoke();
        }
    }

    private void RemoveUnitCommandFromQueue( BattleUnit unit )
    {
        List<IBattleCommand> newCommandList = new();

        foreach( var command in CommandQueue )
        {
            if( command.User.Pokemon != unit.Pokemon )
                newCommandList.Add( command );
        }

        CommandQueue.Clear();

        for( int i = 0; i < newCommandList.Count; i++ )
            AddCommand( newCommandList[i] );
    }

    private void RemoveCommandFromQueue( IBattleCommand removeCommand )
    {
        List<IBattleCommand> newCommandList = new();

        foreach( var command in CommandQueue )
        {
            if( command != removeCommand )
                newCommandList.Add( command );
            else
                continue;
        }

        CommandQueue.Clear();

        for( int i = 0; i < newCommandList.Count; i++ )
            AddCommand( newCommandList[i] );
    }

    public bool TryGetPokemonCommand( Pokemon pokemon, out UseMoveCommand command )
    {
        foreach( var comm in CommandQueue )
        {
            if( comm is UseMoveCommand moveCommand && moveCommand.User.Pokemon == pokemon )
            {
                command = moveCommand;
                return true;
            }
        }

        command = null;
        return false;
    }

    public void SetMoveCommand( BattleUnit attacker, List<BattleUnit> targets, Move move, bool aiCommand = false )
    {
        _useMoveCommand = new UseMoveCommand( move, attacker, targets, this );
        CommandList.Add( _useMoveCommand );

        if( !aiCommand )
        {
            OnCommandAdded?.Invoke();
            StartCoroutine( NextUnitInSelection() );
        }
    }

    public void SetUseItemCommand( BattleUnit user, Pokemon pokemon, Item item )
    {
        _useItemCommand = new UseItemCommand( this, user, pokemon, item );
        CommandList.Add( _useItemCommand );
        OnCommandAdded?.Invoke();
        StartCoroutine( NextUnitInSelection() );
    }

    public void SetSwitchPokemonCommand( Pokemon pokemon, BattleUnit unitPosition, bool aiSwitch = false )
    {
        _switchPokemonCommand = new SwitchPokemonCommand( pokemon, this, unitPosition, aiSwitch );
        CommandList.Add( _switchPokemonCommand );

        if( !aiSwitch )
        {
            OnCommandAdded?.Invoke();
            StartCoroutine( NextUnitInSelection() );
        }
    }

    public void SetRunFromBattleCommand( BattleUnit user )
    {
        _runFromBattleCommand = new RunFromBattleCommand( this, user );
        CommandList.Add( _runFromBattleCommand );
        OnCommandAdded?.Invoke();
        StartCoroutine( NextUnitInSelection() );
    }

    public void AddCommand( IBattleCommand command )
    {
        CommandQueue.Enqueue( command );
    }

#if UNITY_EDITOR

    private void OnGUI()
    {
        if( !StateMachineDisplays.Show_BattleSystemStateStack )
            return; 

        var style = new GUIStyle();
        style.font = Resources.Load<Font>( "Fonts/Gotham Bold Outlined" );
        style.fontSize = 30;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;
        style.richText = true;

        GUILayout.BeginArea( new Rect( 0, 500, 600, 500 ) );
        GUILayout.Label( "STATE STACK", style );

        foreach( var state in StateMachine.StateStack )
            GUILayout.Label( state.GetType().ToString(), style );

        GUILayout.EndArea();
    }

#endif

}

public struct BattleResults
{
    public bool BattleCompleted;
    public BattleType BattleType;
    public bool TopTrainerVictory;
    public bool BottomTrainerVictory;

    public BattleTrainer TopTrainer;
    public BattleTrainer BottomTrainer;
}
