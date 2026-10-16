using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Collections;

public enum AIDecisionType { Attack, RandomMove, ChosenMove, OffensiveSwitch, DefensiveSwitch, SpeedControl, Weather, FakeOut, Protect, }
public enum PotentialToKO { Untouchable, HardWall, Sturdy, Safe, TwoHKO, Risky, Dangerous, OHKO }
public enum TempoState { WinningHard, Winning, Neutral, Losing, LosingHard }
public enum ExchangeState { Neutral, Pressure, OpponentForcedOut }
public enum SurvivalClass { FailedSacrifice, UsefulSacrifice, Safe, FragileCounterPressure, }
public class BattleAI : MonoBehaviour
{
    private int _round;
    public BattleSystem BattleSystem { get; private set; }
    public BattleTrainer OurTrainer { get; private set; }
    public BattleTrainer TheirTrainer { get; private set; }
    public bool IsDoubleBattle { get; private set; }

//-----------------------------------------------------------------------------------------------------
//-------------------------------[AI SYSTEM CLASSES]---------------------------------------------------
//-----------------------------------------------------------------------------------------------------

    public BattleAI_SubmitCommand SubmitCommand { get; private set; }
    public BattleAI_CandidateSelectors CandidateSelect { get; private set; }
    public BattleAI_ActionScoring ActionScoring { get; private set; }
    public BattleAI_ActionEvaluation ActionEvaluation { get; private set; }
    public BattleAI_EvaluateThreatResponse ThreatResponse { get; private set; }
    public BattleAI_Projection Projection { get; private set; }
    public BattleAI_BattleSim BattleSim { get; private set; }
    public BattleAI_UnitSim UnitSim { get; private set; }
    public BattleAI_FinalReasoning FinalReasoning { get; private set; }
    public BattleAI_RoleDetection RoleDetection { get; private set; }
    public BattleAI_StatSpreads StatSpreads { get; private set; }
    public BattleAI_ThreatIntent ThreatIntent { get; private set; }
    // public BattleAI_ThreatIntentEvaluation ThreatIntentEvaluation { get; private set; }
    public BattleAI_PairIntent PairIntent { get; private set; }
    public BattleAI_CoordinationIntent CoordinationIntent { get; private set; }
    public BattleAI_Blackboard Blackboard { get; private set; }

//-----------------------------------------------------------------------------------------------------
//-------------------------------------[TRACKERS]------------------------------------------------------
//-----------------------------------------------------------------------------------------------------

    public float TrainerSkillModifier { get; private set; } //--Eventually replace with Trainer Profile, containing personality and strategy preference weights + difficulty flags
    public int SwitchAmount { get; private set; }
    public int SetupAmount { get; private set; }
    public int Round => _round;
    public CurrentPlan CurrentPlan { get; private set; }
    public List<string> LevelDamageMoves { get; private set; }
    public CustomLogSession CurrentLog { get; private set; }
    public ActionEvaluation LastAction { get; private set; }

//-----------------------------------------------------------------------------------------------------
//---------------------------------[UNIT REFERENCES]---------------------------------------------------
//-----------------------------------------------------------------------------------------------------

    public BattleUnit CurrentUnitDeciding { get; private set; }
    public BattleAI_PokemonAdapter CurrentUnitAdapter { get; private set; }
    public Pokemon LastSentInPokemon { get; private set; }
    public List<IBattleAIUnit> LastOpposingPokemon { get; private set; }

//-----------------------------------------------------------------------------------------------------
//-----------------------------------------------------------------------------------------------------
//-----------------------------------------------------------------------------------------------------

    public void InitializeAI( BattleSystem battleSystem, List<BattleUnit> battleUnits, BattleTrainer ourTrainer, BattleTrainer theirTrainer )
    {
        BattleSystem = battleSystem;
        OurTrainer = ourTrainer;
        TheirTrainer = theirTrainer;

        if( battleSystem.BattleType != BattleType.WildBattle_1v1 )
            TrainerSkillModifier = 100f / 100f; //Mathf.Clamp01( battleSystem.TopTrainer1.TrainerSkillLevel / 100f ); //--Temporarily disabling this for now for testing. --07/02/2026

        if( battleSystem.BattleType == BattleType.TrainerDoubles || battleSystem.BattleType == BattleType.AI_Doubles )
            IsDoubleBattle = true;
        else
            IsDoubleBattle = false;

        UnitSim                 = new( this );
        Projection              = new( this );
        BattleSim               = new( this );
        SubmitCommand           = new( this );
        CandidateSelect         = new( this );
        ActionEvaluation        = new( this );
        ThreatResponse          = new( this );
        FinalReasoning          = new( this );
        RoleDetection           = new( this );
        StatSpreads             = new( this );
        ThreatIntent            = new( this );
        ActionScoring           = new( this );
        // ThreatIntentEvaluation  = new( this );
        Blackboard              = new( this );

        if( IsDoubleBattle )
        {
            PairIntent          = new( this );
            CoordinationIntent  = new( this );
        }

        _round = 0;
        SetupAmount = 0;

        Blackboard.Init( battleUnits );
    }

    public int Get_ConsecutiveSwitchPenalty()
    {
        int penalty = 0;
        for( int i = 0; i < SwitchAmount; i++ )
            penalty -= 30;

        return penalty;
    }

    public void IncreaseSwitchAmount()
    {
        SwitchAmount++;
    }

    public void ResetSwitchAmount()
    {
        SwitchAmount = 0;
    }

    public void IncreaseSetupAmount()
    {
        SetupAmount++;
    }

    public void ResetSetupAmount()
    {
        SetupAmount = 0;
    }

    public void SetLastSentInPokemon( Pokemon pokemon )
    {
        LastSentInPokemon = pokemon;
    }

    public void SetLastOpposingPokemon( List<IBattleAIUnit> opponents )
    {
        LastOpposingPokemon = opponents;
    }

    public List<Pokemon> GetRemainingAllyPokemon( Pokemon pokemon )
    {
        return BattleSystem.GetAllyParty( pokemon ).Where( p => p.CurrentHP > 0 ).ToList();
    }

    public List<Pokemon> GetRemainingOpposingPokemon( Pokemon pokemon )
    {
        return BattleSystem.GetOpposingParty( pokemon ).Where( p => p.CurrentHP > 0 ).ToList();
    }

    public List<BattleAI_PokemonAdapter> GetRemainingAllyAdapters( Pokemon pokemon )
    {
        if( Blackboard.OurTeamAdapters.ContainsKey( pokemon ) )
        {
            return Blackboard.OurTeamAdapters.Values.Where( p => p.Pokemon.CurrentHP > 0 ).ToList();
        }

        if( Blackboard.TheirTeamAdapters.ContainsKey( pokemon ) )
        {
            return Blackboard.TheirTeamAdapters.Values.Where( p => p.Pokemon.CurrentHP > 0 ).ToList();
        }

        return Blackboard.OurTeamAdapters.Values.ToList();
    }

    public List<IBattleAIUnit> GetRemainingPartyAs_IBattleAIUnits( Pokemon pokemon )
    {
        List<IBattleAIUnit> remaining = new();
        var party = GetTeamAs_IBattleAIUnit( pokemon );

        for( int i = 0; i < party.Count; i++ )
        {
            var mon = party[i];
            if( mon.EndHPR > 0f )
                remaining.Add( mon );
            else
                continue;
        }

        return remaining;
    }

    public List<BattleAI_PokemonAdapter> GetAllyTeamAs_Adapter( Pokemon pokemon )
    {
        List<BattleAI_PokemonAdapter> adapters = new();

        if( Blackboard.OurTeamAdapters.ContainsKey( pokemon ) )
        {
            foreach( var kvp in Blackboard.OurTeamAdapters )
            {
                adapters.Add( kvp.Value );
            }

            return adapters;
        }

        if( Blackboard.TheirTeamAdapters.ContainsKey( pokemon ) )
        {
            foreach( var kvp in Blackboard.TheirTeamAdapters )
            {
                adapters.Add( kvp. Value );
            }

            return adapters;
        }

        if( adapters.Count <= 0 )
            Debug.LogError( $"Pokemon not found in either team! You're fucked!" );

        return adapters;
    }

    public BattleAI_PokemonAdapter GetActiveAllyAs_Adapter( Pokemon pokemon )
    {
        bool ourUnits = false;
        bool theirUnits = false;

        foreach( var mon in Blackboard.OurActiveBattleAIUnits )
        {
            if( mon.Pokemon == pokemon )
                ourUnits = true;
            else
                continue;
        }

        if( !ourUnits )
        {
            foreach( var mon in Blackboard.TheirActiveBattleAIUnits )
            {
                if( mon.Pokemon == pokemon )
                    theirUnits = true;
                else
                    continue;
            }
        }

        if( ourUnits )
        {
            foreach( var mon in Blackboard.OurActiveBattleAIUnits )
            {
                if( mon.Pokemon == pokemon )
                    continue;
                else
                    return GetPokemonAs_Adapter( mon.Pokemon );
            }
        }

        if( theirUnits )
        {
            foreach( var mon in Blackboard.TheirActiveBattleAIUnits )
            {
                if( mon.Pokemon == pokemon )
                    continue;
                else
                    return GetPokemonAs_Adapter( mon.Pokemon );
            }
        }

        return null;
    }

    public BattleAI_PokemonAdapter GetPokemonAs_Adapter( Pokemon pokemon )
    {
        if( Blackboard.OurTeamAdapters.TryGetValue( pokemon, out var ourAdapter ) )
        {
            return ourAdapter;
        }

        if( Blackboard.TheirTeamAdapters.TryGetValue( pokemon, out var theirAdapter ) )
        {
            return theirAdapter;
        }

        Debug.LogError( $"Pokemon not found in either team! You're fucked!" );
        return null;
    }

    public List<IBattleAIUnit> GetTeamAs_IBattleAIUnit( Pokemon pokemon )
    {
        List<IBattleAIUnit> adapters = new();

        if( Blackboard.OurTeamAdapters.ContainsKey( pokemon ) )
        {
            foreach( var kvp in Blackboard.OurTeamAdapters )
            {
                adapters.Add( kvp.Value );
            }

            return adapters;
        }

        if( Blackboard.TheirTeamAdapters.ContainsKey( pokemon ) )
        {
            foreach( var kvp in Blackboard.TheirTeamAdapters )
            {
                adapters.Add( kvp.Value );
            }

            return adapters;
        }

        if( adapters.Count <= 0 )
            Debug.LogError( $"Pokemon not found in either team! You're fucked!" );

        return adapters;
    }

    public List<IBattleAIUnit> GetOpposingTeamAs_IBattleAIUnit( Pokemon pokemon )
    {
        List<IBattleAIUnit> adapters = new();

        if( Blackboard.OurTeamAdapters.ContainsKey( pokemon ) )
        {
            foreach( var kvp in Blackboard.TheirTeamAdapters )
            {
                adapters.Add( kvp.Value );
            }

            return adapters;
        }

        if( Blackboard.TheirTeamAdapters.ContainsKey( pokemon ) )
        {
            foreach( var kvp in Blackboard.OurTeamAdapters )
            {
                adapters.Add( kvp.Value );
            }

            return adapters;
        }

        if( adapters.Count <= 0 )
            Debug.LogError( $"Pokemon not found in either team! You're fucked!" );

        return adapters;
    }

    public BattleAI_PokemonAdapter GetPokemonAs_IBattleAIUnit( Pokemon pokemon )
    {
        if( Blackboard.OurTeamAdapters.TryGetValue( pokemon, out var ourAdapter ) )
        {
            return ourAdapter;
        }

        if( Blackboard.TheirTeamAdapters.TryGetValue( pokemon, out var theirAdapter ) )
        {
            return theirAdapter;
        }

        return null;
    }

    public List<IBattleAIUnit> GetActiveAllyUnits_AsBattleAIUnits( Pokemon pokemon )
    {
        if( Blackboard.OurTeamAdapters.ContainsKey( pokemon ) )
        {
            return Blackboard.OurActiveBattleAIUnits;
        }

        if( Blackboard.TheirTeamAdapters.ContainsKey( pokemon ) )
        {
            return Blackboard.TheirActiveBattleAIUnits;
        }

        Debug.LogError( $"Pokemon not found in either side's active units! You're fucked!" );
        return null;
    }

    public List<IBattleAIUnit> GetActiveOpposingUnits_AsBattleAIUnits( Pokemon pokemon )
    {
        if( Blackboard.OurTeamAdapters.ContainsKey( pokemon ) )
        {
            return Blackboard.TheirActiveBattleAIUnits;
        }

        if( Blackboard.TheirTeamAdapters.ContainsKey( pokemon ) )
        {
            return Blackboard.OurActiveBattleAIUnits;
        }

        Debug.LogError( $"Pokemon not found in either side's active units! You're fucked!" );
        return null;
    }

    public BattleUnit GetBattleUnit( Pokemon pokemon )
    {
        for( int i = 0; i < BattleSystem.PlayerUnits.Count; i++ )
        {
            var unit = BattleSystem.PlayerUnits[i];
            if( unit.Pokemon == pokemon )
                return unit;
        }

        for( int i = 0; i < BattleSystem.EnemyUnits.Count; i++ )
        {
            var unit = BattleSystem.EnemyUnits[i];
            if( unit.Pokemon == pokemon )
                return unit;
        }

        return null;
    }

    public List<IBattleAIUnit> CreateBattleAIUnits_FromBattleUnits( List<BattleUnit> units )
    {
        List<IBattleAIUnit> aiUnits = new();

        for( int i = 0; i < units.Count; i++ )
        {
            BattleAI_PokemonAdapter monAdapter = GetPokemonAs_Adapter( units[i].Pokemon );
            aiUnits.Add( monAdapter );
        }

        return aiUnits;
    }

    public List<IBattleAIUnit> CreateBattleAIUnits_FromPokemon( List<Pokemon> party )
    {
        List<IBattleAIUnit> aiUnits = new();

        for( int i = 0; i < party.Count; i++ )
        {
            BattleAI_PokemonAdapter monAdapter = GetPokemonAs_Adapter( party[i] );
            aiUnits.Add( monAdapter );
        }

        return aiUnits;
    }

    public Pokemon RequestedForcedSwitch()
    {
        var opposingUnits = BattleSystem.GetOpposingUnits( CurrentUnitDeciding );
        int oppPokemon = 0;

        Blackboard.UpdateTeamAdapters();
        Blackboard.SetActiveBattleAIUnits();

        for( int i = 0; i < opposingUnits.Count; i++ )
        {
            var opp = opposingUnits[i];
            if( opp.Pokemon != null )
                oppPokemon++;
            else
                continue;
        }

        if( oppPokemon <= 0 )
        {
            Debug.Log( $"[AI Scoring][Request Forced Switch] Chose to get a Vacuum Switch!" );
            return CandidateSelect.GetSwitch_Vacuum();
        }
        else
        {
            Debug.Log( $"[AI Scoring][Request Forced Switch] Chose to get a Revenge Switch!" );
            var opps = CreateBattleAIUnits_FromBattleUnits( opposingUnits );
            return CandidateSelect.GetSwitch_Revenge( opps, true ).Pokemon;
        }
    }

    public Pokemon RequestRandomSwitch()
    {
        var ourParty = BattleSystem.GetAllyParty( CurrentUnitDeciding.Pokemon );
        var ourActiveUnits = BattleSystem.GetAllyUnits( CurrentUnitDeciding );
        var bench = ourParty.Where( p => !ourActiveUnits.Any( u => u.Pokemon == p ) && p.CurrentHP > 0  ).ToList();

        int r = UnityEngine.Random.Range( 0, bench.Count );

        return bench[r];
    }

    public Pokemon RequestLead()
    {
        // Debug.Log( $"[AI] Lead pokemon requested using GetSwitch_Vacuum!" );
        return CandidateSelect.GetSwitch_Vacuum();
    }

    public void SetCurrentUnitAdapter( BattleAI_PokemonAdapter adapter )
    {
        CurrentUnitAdapter = adapter;
    }

    public IEnumerator DecideTurnCommands( Action incrementCommands )
    {
        CurrentLog = new();
        _round = BattleSystem.Rounds;
        Blackboard.UpdateTeamAdapters();
        Blackboard.SetCurrentFieldSnapshot();
        Blackboard.SetActiveBattleAIUnits();

        CoordinationIntentResult cir = default;
        if( IsDoubleBattle && Blackboard.TheirActiveBattleAIUnits.Count >= 2 && Blackboard.OurActiveBattleAIUnits.Count >= 2 )
        {
            var tim = PairIntent.BuildThreatInteractionMatrix();
            yield return null;

            var pir = PairIntent.GetPairIntentResult( tim );
            yield return null;
            yield return null;

            cir = CoordinationIntent.GetCoordinationIntentResult( pir );
            yield return null;
        }
        else if( IsDoubleBattle && Blackboard.TheirActiveBattleAIUnits.Count == 1 && Blackboard.OurActiveBattleAIUnits.Count >= 2 )
        {
            //--We should still create a CIR and jobs even if there's one unit left.
            //--We'll just skip the PIR analysis part and make sure the ai continues to coordinate
            //--both of its units to win the game. it shouldn't resort to fully singles style thinking
            //--just because there's only one opposing unit on the field. in fact, this scenario can even be
            //--taken advantage of to create unique coordinations/jobs
            cir = CoordinationIntent.GetCoordinationIntentResult( default, true );
            yield return null;
        }

        foreach( var unit in Blackboard.MyActiveUnits.Keys )
        {
            yield return ChooseCommand( unit, cir );
            incrementCommands?.Invoke();
            yield return null;
        }

        yield return null;
    }

    public IEnumerator ChooseCommand( BattleUnit unit, CoordinationIntentResult cir )
    {
        yield return null;

        //--Handle Adapters
        CurrentUnitDeciding = unit;
        CurrentUnitAdapter = GetPokemonAs_Adapter( unit.Pokemon );

        CurrentLog.Add( $"=====[Choose Command][TURN {_round} - {CurrentUnitAdapter.Name} ({CurrentUnitAdapter.RoleProfile.PrimaryRole}), Offensive Piece Value: {Blackboard.OurTeamPieceValues[CurrentUnitAdapter?.Pokemon].OffensiveValue}]=====" );

        if( CurrentUnitDeciding.Pokemon.IsFainted || CurrentUnitDeciding.Pokemon.CurrentHP == 0 )
            yield break;

        //--Handle Two Turn/Charge/Recharge Moves
        if( CurrentUnitDeciding.Flags[UnitFlags.Charging].IsActive && CurrentUnitDeciding.Flags[UnitFlags.Charging].Count > 0 )
        {
            var move = CurrentUnitDeciding.Flags[UnitFlags.Charging].Move;
            List<BattleUnit> targets = new() { CurrentUnitDeciding.Flags[UnitFlags.Charging].Target, };
            BattleSystem.SetMoveCommand( CurrentUnitDeciding, targets, move , true );
            yield break;
        }

        //--Recharging should simply skip the turn altogether. After ChooseCommand() completes, we increment command count in the AI turn state,
        //--So there shouldn't be any hang ups, at least not in singles. --2/12/26, pre-doubles testing lol
        if( CurrentUnitDeciding.Flags[UnitFlags.Recharging].IsActive )
            yield break;
        
        IBattleAIUnit target = null;
        ThreatIntentCandidates tic = new();
        ThreatIntentResult tir = new();
        
        if( IsDoubleBattle && Blackboard.TheirActiveBattleAIUnits.Count >= 2 )
        {
            //--Eventually we need to merge tir, cir, and sir into "UnitOrder", which gets passed down in place of any of these and contains all relevant info including the job -- 08/24/26
            var job = cir.Jobs[unit.Pokemon];
            tir.Threat = GetPokemonAs_IBattleAIUnit( job.Target );
            tir.PrimaryIntent = new(){ ActionType = job.TargetsActionResult.ActionType, IntentResult = job.TargetsActionResult, Evidence = 0 };
            tir.TotalEvidence = 0;
            tir.Confidence = 1f;
        }
        else
        {
            target = Blackboard.TheirActiveBattleAIUnits[0];
            ThreatBrain tb = ThreatIntent.ReadThreatBrain( target, CurrentUnitAdapter );
            yield return null;

            tic = ThreatIntent.GetThreatCandidates( target, CurrentUnitAdapter, tb );
            yield return null;

            tir = ThreatIntent.GetThreatIntentResult( tic, tb );
            yield return null;

            CurrentLog.Add( $"" );
            CurrentLog.Add( $"We think {target.Name} is going to: {tir.PrimaryIntent.ActionType}" );
            if( tir.PrimaryIntent.IntentResult.Type == ActionResultType.Switch )
            {
                var ir = (SwitchCandidateResult)tir.PrimaryIntent.IntentResult;
                CurrentLog.Add( $"We think they are going to switch into: {ir.Pokemon.NickName}" );
            }
            else
            {
                if( tir.PrimaryIntent.IntentResult.ActionType == ActionType.Attack )
                {
                    var ir = (MoveThreatResult)tir.PrimaryIntent.IntentResult;
                    CurrentLog.Add( $"We think they are going to use move: {ir.Move.MoveSO.Name}" );
                }

                if( tir.PrimaryIntent.IntentResult.ActionType == ActionType.Setup )
                {
                    var ir = (SetupThreatResult)tir.PrimaryIntent.IntentResult;
                    CurrentLog.Add( $"We think they are going to use move: {ir.Move.MoveSO.Name}" );
                }

                if( tir.PrimaryIntent.IntentResult.ActionType == ActionType.OffensiveStatus )
                {
                    var ir = (StatusThreatResult)tir.PrimaryIntent.IntentResult;
                    CurrentLog.Add( $"We think they are going to use move: {ir.Move.MoveSO.Name}" );
                }
            }
            
            CurrentLog.Add( $"" );
        }

        yield return null;
        
        //--Get Best Action based on high level heuristics, turn outcome simulation, flat board analysis, and simulaiton result adjustments.
        ActionEvaluation bestAction = null;
        void getBestAction( ActionEvaluation gba )
        {
            bestAction = gba;
        }

        UnitOrder orders = new( this, tir, cir );

        yield return GetBestAction( orders, getBestAction );

        if( bestAction == null )
        {
            Debug.LogError( $"The ai didn't return an action bro, breaking!" );
            yield break;
        }

        yield return null;

        CurrentLog.Add( $"===[FINAL DECISION: {CurrentUnitDeciding.Pokemon.NickName} chose the {bestAction.Type} Action! Final Score: {bestAction.Score}]===" );
        // Debug.Log( CurrentLog.ToString() );
        string path = Application.persistentDataPath + "/BattleAI_ChooseCommandLog.txt";
        System.IO.File.AppendAllText( path, CurrentLog.ToString() + "\n" + "\n" + "\n" + "\n" + "\n" );
        CurrentLog.Clear();

        bool lastWasMove = LastAction != null && ( LastAction.Type == ActionType.Attack || LastAction.Type == ActionType.OffensiveStatus || LastAction.Type == ActionType.Setup || LastAction.Type == ActionType.SupportiveStatus );
        if( CurrentUnitDeciding.Pokemon.VolatileStatuses.ContainsKey( VolatileConditionID.Encore ) && lastWasMove )
        {
            bestAction = LastAction;
            //--this will almost certainly break due to targeting/previous target having fainted and not being there. -- 07/02/26
            //--Target handling for the ai in general when it comes to actual command submission to the battle system should probably get improved again -- 07/02/26
        }

        switch( bestAction.Type )
        {
            case ActionType.Attack:
                LastAction = bestAction;
                SubmitCommand.SubmitMoveCommand( bestAction );
                break;

            case ActionType.DefensiveSwitch:
                LastAction = bestAction;
                SubmitCommand.SubmitSwitchCommand( bestAction.SwitchPayload );
                break;

            case ActionType.OffensiveSwitch:
                LastAction = bestAction;
                SubmitCommand.SubmitSwitchCommand( bestAction.SwitchPayload );
                break;

            case ActionType.Setup:
                LastAction = bestAction;
                SubmitCommand.SubmitMoveCommand( bestAction );
                IncreaseSetupAmount();
                break;

            case ActionType.OffensiveStatus:
                LastAction = bestAction;
                SubmitCommand.SubmitMoveCommand( bestAction );
                break;

            case ActionType.SupportiveStatus:
                LastAction = bestAction;
                SubmitCommand.SubmitMoveCommand( bestAction );
                break;
        }

        yield return null;
    }

    private IEnumerator GetBestAction( UnitOrder orders, Action<ActionEvaluation> getBestAction )
    {
        yield return null;

        CurrentJob job = default;
        if( orders.TryGetJob( CurrentUnitDeciding.Pokemon, out job ) )
        {
            CurrentLog.Add( $"Job Information" );
            CurrentLog.Add( $"Job Exists: {job.Exists}" );
            CurrentLog.Add( $"Action Type: {job.ActionType}" );
            CurrentLog.Add( $"Actor: {job.Actor.NickName}" );
            CurrentLog.Add( $"Move: {job.Move?.MoveSO.Name}" );
            CurrentLog.Add( $"Switch Candidate: {job.SwitchCandidate?.NickName}" );
            CurrentLog.Add( $"Target: {job.Target?.NickName}" );
            CurrentLog.Add( $"Source Capability: {job.SourceCapability}" );
            CurrentLog.Add( $"" );
        }

        var target = orders.Cir.Active ? GetPokemonAs_IBattleAIUnit( job.Target ) : orders.Tir.Threat;
        var spread = target.StatSpread.Spread;
        var realSpread = target.Pokemon.EffortValues;

        CurrentLog.Add( $"Deciding best action against {target.Name} ({target.RoleProfile.PrimaryRole})" );
        CurrentLog.Add( $"Assumed stat investments: {spread[Stat.HP]}/{spread[Stat.Attack]}/{spread[Stat.Defense]}/{spread[Stat.SpAttack]}/{spread[Stat.SpDefense]}/{spread[Stat.Speed]}" );
        CurrentLog.Add( $"Actual stat investments: {realSpread[Stat.HP]}/{realSpread[Stat.Attack]}/{realSpread[Stat.Defense]}/{realSpread[Stat.SpAttack]}/{realSpread[Stat.SpDefense]}/{realSpread[Stat.Speed]}" );
        CurrentLog.Add( $"" );

        //--Brain Layer Evaluations
        var exchangePack    = Projection.GetExchangePack( CurrentUnitAdapter, target ); //--This is a PRE EVERYTHING attack exchange. this means any status effects or battlefield effects that would get applied this turn are not in effect, being a reliable "before" source!
        var tempo           = Projection.GetTempoState( exchangePack.UsVS_Threat );
        var boardContext    = Projection.GetBoardContext( CurrentUnitAdapter, target, exchangePack.UsVS_Threat );
        var threatProfile   = GetThreatProfile( exchangePack.UsVS_Threat, boardContext, target );
        var currentPlan     = Projection.EvaluateCurrentPlan( exchangePack.UsVS_Threat, boardContext, threatProfile, Blackboard.GamePlan, CurrentPlan );
        CurrentPlan         = currentPlan;

        yield return null;

        //--Action Candidates + TOP
        var bestAttack              = CandidateSelect.GetMove_BestAttack( CurrentUnitAdapter, target, job, true, "Get Best Action" );
        yield return null;

        var defensiveSwitch         = CandidateSelect.GetSwitch_Defensive( CurrentUnitAdapter, job );
        yield return null;

        var offensiveSwitch         = CandidateSelect.GetSwitch_Offensive( CurrentUnitAdapter, job );
        yield return null;

        var bestSetup               = CandidateSelect.GetMove_Setup( CurrentUnitAdapter, target, job, true );
        yield return null;

        var bestOffensiveStatus     = CandidateSelect.GetMove_OffensiveStatus( CurrentUnitAdapter, target, job, true );
        yield return null;

        var bestSupportiveStatus    = CandidateSelect.GetMove_SupportiveStatus( CurrentUnitAdapter, target, job, true );
        yield return null;


        List<ActionEvaluation> actions = new();

        //--Attack. This is the only thing that should never actually be null. Eventually, this will return Struggle in the event there is no available attack at all due to taunt/encore/choice lock or lack of PP
        ActionEvaluation attackActionEval = default;
        if( bestAttack.Move != null )
        {
            attackActionEval = Build_AttackAction( exchangePack, bestAttack, orders );
            actions.Add( attackActionEval );
        }

        yield return null;

        //--Defensive Switch
        ActionEvaluation defSwitchActionEval = default;
        if( defensiveSwitch.Pokemon != null )
        {
            defSwitchActionEval = Build_DefensiveSwitchAction( exchangePack, defensiveSwitch, orders );
            actions.Add( defSwitchActionEval );
        }

        yield return null;

        //--Offensive Switch
        ActionEvaluation offSwitchActionEval = default;
        if( offensiveSwitch.Pokemon != null )
        {
            offSwitchActionEval = Build_OffensiveSwitchAction( exchangePack, offensiveSwitch, orders );
            actions.Add( offSwitchActionEval );
        }

        yield return null;

        //--Setup. swords dance, iron defense, dragon dance
        ActionEvaluation setupActionEval = default;
        if( bestSetup.Move != null )
        {
            setupActionEval = Build_SetupAction( exchangePack, bestSetup, orders );
            actions.Add( setupActionEval );
        }

        yield return null;

        //--Offensive Status. Thunder Wave, Toxic, Stealth Rocks, Sleep Powder, Growl
        ActionEvaluation offensiveStatusActionEval = default;
        if( bestOffensiveStatus.Move != null )
        {
            offensiveStatusActionEval = Build_OffensiveStatusAction( exchangePack, bestOffensiveStatus, orders );
            actions.Add( offensiveStatusActionEval );
        }

        yield return null;

        //--Support Status. screens, manual weather, redirection, trick room, tailwind, howl
        ActionEvaluation supportiveStatusActionEval = default;
        if( bestSupportiveStatus.Move != null )
        {
            supportiveStatusActionEval = Build_SupportiveStatusAction( exchangePack, bestSupportiveStatus, orders );
            actions.Add( supportiveStatusActionEval );
        }

        yield return null;

        bool ignoreDoom = true;
        var doomedOutcome = CheckIfDoomedTurn( actions, exchangePack );
        yield return null;

        // if( ignoreDoom )
        //     Debug.LogWarning( $"Ignoring doomed turn flag!" );

        if( doomedOutcome.DoomedTurn && !ignoreDoom )
        {
            //--Sacrifice Evaluation of all actions
            Debug.Log( $"[Doomed!] TURN {_round} is doomed! It's all doomed! beginning Sacrifice Line Evaluations." );
            CurrentLog.Add( $"[Doomed!] TURN {_round} is doomed! It's all doomed! beginning Sacrifice Line Evaluations." );
            //--Standard Evaluation of all actions
            for( int i = 0; i < actions.Count; i++ )
            {
                actions[i] = ActionEvaluation.EvaluateSacrificeLine( actions[i], doomedOutcome );
                yield return null;
            }
        }
        else
        {
            //--Standard Evaluation of all actions
            for( int i = 0; i < actions.Count; i++ )
            {
                CurrentLog.Add( $"===========================================================================" );
                CurrentLog.Add( $"=====[Beginning Scoring loop for {actions[i].ActionResult.ActionType}]=====" );
                CurrentLog.Add( $"===========================================================================" );
                CurrentLog.Add( $"" );

                int actionScore = ActionScoring.ActionScore( actions[i], tempo, exchangePack, boardContext, actions[i].Top1, orders.Tir );
                CurrentLog.Add( $"{CurrentUnitDeciding.Pokemon.NickName}'s Action Score ({actions[i].Type}): {actionScore}" );
                CurrentLog.Add( $"" );
                actions[i].Score += actionScore;
                yield return null;

                int beforeSimScore = actions[i].Score;
                actions[i] = ActionEvaluation.EvaluateSimulation( actions[i] );
                int evaluateSimScore = actions[i].Score - beforeSimScore;
                CurrentLog.Add( $"Action: {actions[i].Type} Evaluate Simulation Score: {evaluateSimScore}" );
                CurrentLog.Add( $"" );
                yield return null;

                int battlefieldScore = ActionEvaluation.EvaluateBattlefieldState( actions[i], boardContext );
                CurrentLog.Add( $"Action: {actions[i].Type} Battlefield Score: {battlefieldScore}" );
                CurrentLog.Add( $"" );
                actions[i].Score += battlefieldScore;
                yield return null;

                int threatResponse =ThreatResponse.EvaluateThreatResponse( actions[i], threatProfile, doomedOutcome, boardContext );
                CurrentLog.Add( $"Action: {actions[i].Type} Threat Response Score: {threatResponse}" );
                CurrentLog.Add( $"" );
                actions[i].Score += threatResponse;
                yield return null;
                
                //--PBS
                var pbs = Projection.BuildPBS( actions[i], boardContext );
                int pbsScore = Projection.EvaluatePBS( pbs );
                CurrentLog.Add( $"Action: {actions[i].Type}. PBS Score: {pbsScore}" );
                CurrentLog.Add( $"" );
                actions[i].PBS = pbs;
                actions[i].Score += pbsScore;
                yield return null;

                int currentPlanBias = Projection.GetCurrentPlanBias( actions[i], pbs, boardContext, CurrentPlan );
                CurrentLog.Add( $"Action: {actions[i].Type}. Current Plan is: {CurrentPlan.Type}. Bias: {currentPlanBias}" );
                CurrentLog.Add( $"" );
                actions[i].Score += currentPlanBias;
                yield return null;

                int gamePlanAlignment = GamePlanAlignment( actions[i], Blackboard.GamePlan );
                CurrentLog.Add( $"Action: {actions[i].Type}. Game Plan Alignment Score: {gamePlanAlignment}" );
                CurrentLog.Add( $"" );
                actions[i].Score += gamePlanAlignment;
                yield return null;

                int jobAlignment = 0;
                if( job.Exists )
                {
                    jobAlignment = JobAlignment( actions[i], job );
                    CurrentLog.Add( $"Action: {actions[i].Type}. Job Alignment Score: {jobAlignment}" );
                    CurrentLog.Add( $"" );

                    actions[i].Score += jobAlignment;
                }

                CurrentLog.Add( $"" );
                CurrentLog.Add( $"Action Score: {actionScore}" );
                CurrentLog.Add( $"Evaluate Sim Score: {evaluateSimScore}" );
                CurrentLog.Add( $"Battlefield Score: {battlefieldScore}" );
                CurrentLog.Add( $"Threat Response: {threatResponse}" );
                CurrentLog.Add( $"PBS Score: {pbsScore}" );
                CurrentLog.Add( $"Current Plan Bias: {currentPlanBias}" );
                CurrentLog.Add( $"Game Plan Alignment: {gamePlanAlignment}" );
                CurrentLog.Add( $"Job Alignment: {jobAlignment}" );
                CurrentLog.Add( $"" );
                CurrentLog.Add( $"{actions[i].ActionResult.ActionType}'s Final Score: {actions[i].Score}" );
                CurrentLog.Add( $"" );
                CurrentLog.Add( $"" );
                CurrentLog.Add( $"" );

                yield return null;
            }
        }

        //--Attack Action Text
        string attackActionText = bestAttack.Move != null ?
        $"Attack ({bestAttack.Move?.MoveSO.Name}): {attackActionEval.Score}" : $"Attack not found!";

        //--Defensive Switch Action Text
        string defensiveSwitchActionText = defensiveSwitch.Pokemon != null ?
        $"Defensive Switch ({defensiveSwitch.Pokemon?.NickName}): {defSwitchActionEval.Score}" : $"Defensive Switch not found!";

        //--Offensive Switch Action Text
        string offensiveSwitchActionText = offensiveSwitch.Pokemon != null ?
        $"Offensive Switch ({offensiveSwitch.Pokemon?.NickName}): {offSwitchActionEval.Score}" : $"Offensive Switch not found!";

        //--Setup Action Text
        string setupActionText = bestSetup.Move != null ?
        $"Setup Move ({bestSetup.Move?.MoveSO.Name}): {setupActionEval.Score}" : $"Setup move not found!";

        //--Offensive Status Action Text
        string offensiveStatusActionText = bestOffensiveStatus.Move != null ?
        $"Offensive Status Move ({bestOffensiveStatus.Move?.MoveSO.Name}): {offensiveStatusActionEval.Score}" : $"Offensive Status move not found!";

        //--Supportive Status Action Text
        string supportiveStatusActionText = bestSupportiveStatus.Move != null ?
        $"Supportive Status Move ({bestSupportiveStatus.Move?.MoveSO.Name}): {supportiveStatusActionEval.Score}" : $"Supportive Status move not found!";

        CurrentLog.Add( $"" );
        CurrentLog.Add( $"===[Final Option Scores]===" );
        CurrentLog.Add( attackActionText );
        CurrentLog.Add( defensiveSwitchActionText );
        CurrentLog.Add( offensiveSwitchActionText );
        CurrentLog.Add( setupActionText );
        CurrentLog.Add( offensiveStatusActionText );
        CurrentLog.Add( supportiveStatusActionText );
        CurrentLog.Add( $"" );

        actions = actions.OrderByDescending( a => a.Score ).ToList();
        ActionEvaluation bestAction;

        yield return null;

        if( !doomedOutcome.DoomedTurn )
            bestAction = FinalReasoning.ApplyFinalReasoning( actions, exchangePack.UsVS_Threat, boardContext, CurrentPlan, threatProfile );
        else
            bestAction = actions.FirstOrDefault();

        yield return null;

        //--Select highest scored ActionEvaluation
        getBestAction?.Invoke( bestAction );
    }

    private ActionEvaluation Build_AttackAction( ExchangePack exchangePack, MoveThreatResult bestAttack, UnitOrder orders )
    {
        orders.TryGetJob( CurrentUnitDeciding.Pokemon, out var job );
        var intentTOP = orders.UseTir ? BattleSim.BuildIntentTOP( ActionType.Attack, bestAttack, orders.Tir, job ) : BattleSim.BuildPairIntentTOP( bestAttack, orders );
        var lookaheadTOP = BattleSim.BuildLookAheadTOP( intentTOP );
        var attackActionEval = ActionEvaluation.BuildActionEvaluation( ActionType.Attack, bestAttack, bestAttack.Targets, bestAttack.TargetBattleUnits, bestAttack.Move, intentTOP, lookaheadTOP, exchangePack );
        CurrentLog.Add( $"" );

        return attackActionEval;
    }

    private ActionEvaluation Build_DefensiveSwitchAction( ExchangePack exchangePack, SwitchCandidateResult defensiveSwitch, UnitOrder orders )
    {
        orders.TryGetJob( CurrentUnitDeciding.Pokemon, out var job );
        var intentTOP = orders.UseTir ? BattleSim.BuildIntentTOP( ActionType.DefensiveSwitch, defensiveSwitch, orders.Tir, job ) : BattleSim.BuildPairIntentTOP( defensiveSwitch, orders );
        var lookaheadTOP = BattleSim.BuildLookAheadTOP( intentTOP );
        var defSwitchActionEval = ActionEvaluation.BuildActionEvaluation( ActionType.DefensiveSwitch, defensiveSwitch, null, null, defensiveSwitch.Pokemon, intentTOP, lookaheadTOP, exchangePack );
        CurrentLog.Add( $"" );
        
        return defSwitchActionEval;
    }

    private ActionEvaluation Build_OffensiveSwitchAction( ExchangePack exchangePack, SwitchCandidateResult offensiveSwitch, UnitOrder orders )
    {
        orders.TryGetJob( CurrentUnitDeciding.Pokemon, out var job );
        var intentTOP = orders.UseTir ? BattleSim.BuildIntentTOP( ActionType.OffensiveSwitch, offensiveSwitch, orders.Tir, job ) : BattleSim.BuildPairIntentTOP( offensiveSwitch, orders );
        var lookaheadTOP = BattleSim.BuildLookAheadTOP( intentTOP );
        var offSwitchActionEval = ActionEvaluation.BuildActionEvaluation( ActionType.OffensiveSwitch, offensiveSwitch, null, null, offensiveSwitch.Pokemon, intentTOP, lookaheadTOP, exchangePack );
        CurrentLog.Add( $"" );

        return offSwitchActionEval;
    }

    private ActionEvaluation Build_SetupAction( ExchangePack exchangePack, SetupThreatResult bestSetup, UnitOrder orders )
    {
        orders.TryGetJob( CurrentUnitDeciding.Pokemon, out var job );
        var intentTOP = orders.UseTir ? BattleSim.BuildIntentTOP( ActionType.Setup, bestSetup, orders.Tir, job ) : BattleSim.BuildPairIntentTOP( bestSetup, orders );
        var lookaheadTOP = BattleSim.BuildLookAheadTOP( intentTOP );
        var setupActionEval = ActionEvaluation.BuildActionEvaluation( ActionType.Setup, bestSetup, bestSetup.Targets, bestSetup.TargetBattleUnits, bestSetup.Move, intentTOP, lookaheadTOP, exchangePack );
        CurrentLog.Add( $"" );

        return setupActionEval;
    }

    private ActionEvaluation Build_OffensiveStatusAction( ExchangePack exchangePack, StatusThreatResult bestOffensiveStatus, UnitOrder orders )
    {
        orders.TryGetJob( CurrentUnitDeciding.Pokemon, out var job );
        var intentTOP = orders.UseTir ? BattleSim.BuildIntentTOP( ActionType.OffensiveStatus, bestOffensiveStatus, orders.Tir, job ) : BattleSim.BuildPairIntentTOP( bestOffensiveStatus, orders );
        var lookaheadTOP = BattleSim.BuildLookAheadTOP( intentTOP );
        var statusActionEval = ActionEvaluation.BuildActionEvaluation( ActionType.OffensiveStatus, bestOffensiveStatus, bestOffensiveStatus.Targets, bestOffensiveStatus.TargetBattleUnits, bestOffensiveStatus.Move, intentTOP, lookaheadTOP, exchangePack );
        CurrentLog.Add( $"" );

        return statusActionEval;
    }

    private ActionEvaluation Build_SupportiveStatusAction( ExchangePack exchangePack, StatusThreatResult bestSupportiveStatus, UnitOrder orders )
    {
        orders.TryGetJob( CurrentUnitDeciding.Pokemon, out var job );
        var intentTOP = orders.UseTir ? BattleSim.BuildIntentTOP( ActionType.SupportiveStatus, bestSupportiveStatus, orders.Tir, job ) : BattleSim.BuildPairIntentTOP( bestSupportiveStatus, orders );
        var lookaheadTOP = BattleSim.BuildLookAheadTOP( intentTOP );
        var statusActionEval = ActionEvaluation.BuildActionEvaluation( ActionType.SupportiveStatus, bestSupportiveStatus, bestSupportiveStatus.Targets, bestSupportiveStatus.TargetBattleUnits, bestSupportiveStatus.Move, intentTOP, lookaheadTOP, exchangePack );
        CurrentLog.Add( $"" );

        return statusActionEval;
    }

    private int JobAlignment( ActionEvaluation action, CurrentJob job )
    {
        int score = 0;

        var currentAction = action.ActionResult.ActionType;
        var jobAction = job.ActionType;

        CurrentLog.Add( $"=========================" );
        CurrentLog.Add( $"=====[JOB ALIGNMENT]=====" );
        CurrentLog.Add( $"=========================" );
        CurrentLog.Add( $"" );
        CurrentLog.Add( $"Current Action: {currentAction}" );
        CurrentLog.Add( $"Job's Action: {jobAction}" );
        CurrentLog.Add( $"" );

        if( jobAction == ActionType.None || jobAction == ActionType.Any )
            Debug.LogError( $"No job action type set! this is very incorrect!" );

        switch( jobAction )
        {
            case ActionType.Attack:

                if( currentAction == ActionType.Attack )
                    score += 40;

                if( action.Targets?.Count > 0 && action.Targets.Any( t => t.Pokemon == job.Target ) )
                    score += 5;

                if( action.ActionResult?.Move?.MoveSO.Name == job.Move?.MoveSO.Name )
                    score += 5;

                if( currentAction == ActionType.OffensiveStatus )
                    score += 25;

                if( currentAction == ActionType.OffensiveSwitch || currentAction == ActionType.Setup )
                    score += 5;

                if( currentAction == ActionType.DefensiveSwitch )
                    score -= 75;
            
            break;

            case ActionType.DefensiveSwitch:

                if( currentAction == ActionType.DefensiveSwitch )
                    score += 45;
                
                if( job.SwitchCandidate != null && action.ActionResult?.Candidate?.Pokemon == job.SwitchCandidate )
                    score += 5;

                if( currentAction == ActionType.Attack )
                    score -= 75;

                if( currentAction == ActionType.OffensiveSwitch )
                    score += 30;

                if( currentAction == ActionType.Setup && action.Actor?.Speed > job.Target?.Speed )
                {
                    var str = (SetupThreatResult)action.ActionResult;
                    var statChanges = str.Move.MoveEffects.StatChangeList;

                    if( statChanges?.Count > 0 )
                    {
                        foreach( var sc in statChanges )
                        {
                            if( sc.Stat == Stat.Defense && job.TargetsActionResult?.Move?.MoveSO.MoveCategory == MoveCategory.Physical )
                            {
                                score += 5;
                                break;
                            }
                            else if( sc.Stat == Stat.SpDefense && job.TargetsActionResult?.Move?.MoveSO.MoveCategory == MoveCategory.Special )
                            {
                                score += 5;
                                break;
                            }
                            else
                                score -= 75;
                        }
                    }
                }
                else if( currentAction == ActionType.Setup )
                    score -= 75;

                if( currentAction == ActionType.OffensiveStatus )
                {
                    var os = (StatusThreatResult)action.ActionResult;

                    if( os.OffensiveStatusType == OffensiveStatusType.StatusEffect )
                    {
                        if( action.Actor.Speed > job.Target.Speed || action.Actor.AbilityID == AbilityID.Prankster )
                        {
                            if( os.Move?.MoveSO.MoveEffects.SevereStatus == SevereConditionID.PAR )
                                score += 10;
                            else if( os.Move?.MoveSO.MoveEffects.SevereStatus == SevereConditionID.SLP )
                            {
                                if( os.Move?.MoveSO.Accuracy == 100 )
                                    score += 20;
                                else
                                    score += 10;
                            }
                            else
                                score -= 75;
                        }
                    }
                }

                if( currentAction == ActionType.SupportiveStatus )
                {
                    var ss = (StatusThreatResult)action.ActionResult;

                    if( ss.SupportiveStatusType == SupportiveStatusType.Recovery )
                        score += 20;

                    if( ss.SupportiveStatusType == SupportiveStatusType.ForceMultiplier || ss.SupportiveStatusType == SupportiveStatusType.BattlefieldControl )
                        score += 5;

                    if( ss.SupportiveStatusType == SupportiveStatusType.AllyProtection )
                        score -= 50;
                }

                if( currentAction == ActionType.Protect )
                    score += 20;
            
            break;

            case ActionType.OffensiveSwitch:

                if( currentAction == ActionType.OffensiveSwitch )
                    score += 45;
                
                if( job.SwitchCandidate != null && action.ActionResult?.Candidate?.Pokemon == job.SwitchCandidate )
                    score += 5;

                if( currentAction == ActionType.Attack )
                    score += 15;

                if( currentAction == ActionType.DefensiveSwitch )
                    score += 10;
                
                if( currentAction == ActionType.Setup )
                    score += 10;

                if( currentAction == ActionType.OffensiveStatus )
                    score += 15;

                if( currentAction == ActionType.SupportiveStatus )
                    score += 25;

                if( currentAction == ActionType.Protect )
                    score -= 50;
            
            break;

            case ActionType.Setup:

                if( currentAction == ActionType.Setup )
                    score += 45;

                if( action.ActionResult?.Move?.MoveSO.Name == job.Move?.MoveSO.Name )
                    score += 5;

                if( currentAction == ActionType.Attack )
                    score += 15;

                if( currentAction == ActionType.DefensiveSwitch )
                    score -= 50;

                if( currentAction == ActionType.OffensiveSwitch )
                    score -= 35;

                if( currentAction == ActionType.OffensiveStatus )
                    score += 10;

                if( currentAction == ActionType.SupportiveStatus )
                    score += 25;

                if( currentAction == ActionType.Protect )
                    score += 5;
            
            break;

            case ActionType.OffensiveStatus:

                if( currentAction == ActionType.OffensiveStatus )
                    score += 35;

                if( action.Targets?.Count > 0 && action.Targets.Any( t => t.Pokemon == job.Target ) )
                    score += 5;

                if( action.ActionResult?.Move?.MoveSO.Name == job.Move?.MoveSO.Name )
                    score += 5;
                else
                {
                    var os = (StatusThreatResult)action.ActionResult;
                    if( os.OffensiveStatusType == OffensiveStatusType.StatusEffect )
                    {
                        if( job.Move?.MoveSO.MoveEffects.SevereStatus != SevereConditionID.None )
                            score += 5;
                        else if( job.Move?.MoveSO.MoveEffects.VolatileStatus != VolatileConditionID.None )
                            score += 5;
                        else
                            score -= 5;
                    }
                    else if( os.OffensiveStatusType == OffensiveStatusType.Disruption )
                    {
                        if( job.Move?.MoveSO.MoveEffects.VolatileStatus != VolatileConditionID.None )
                            score += 5;
                        else if( job.Move?.MoveSO.MoveEffects.SevereStatus != SevereConditionID.None )
                            score += 5;
                        else
                            score -= 5;
                    }
                    else if( os.OffensiveStatusType == OffensiveStatusType.EntryHazard )
                    {
                        if( UnitSim.MoveIsEntryHazard( job.Move ) )
                            score += 5;

                        if( job.Move?.MoveSO.MoveEffects.SevereStatus != SevereConditionID.None )
                            score += 5;
                    }
                    else if( os.OffensiveStatusType == OffensiveStatusType.StatDebuff )
                    {
                        if( UnitSim.MoveIsDebuff( job.Move ) )
                            score += 5;
                        else
                            score -= 5;
                    }
                    else if( os.OffensiveStatusType == OffensiveStatusType.Binding )
                    {
                        if( job.Move?.MoveSO.MoveEffects.BindingStatus != BindingConditionID.None )
                            score += 5;
                        else
                            score -= 5;
                    }
                    else if( os.OffensiveStatusType == OffensiveStatusType.Phaze )
                    {
                        if( job.Move?.MoveSO.MoveEffects.SwitchType == SwitchEffectType.Phaze )
                            score += 5;
                        else if( job.Move?.MoveSO.MoveEffects.SevereStatus == SevereConditionID.PAR || job.Move?.MoveSO.MoveEffects.SevereStatus == SevereConditionID.SLP )
                            score += 5;
                        else
                            score -= 5;
                    }
                    else
                        score -= 5;
                }

                if( currentAction == ActionType.Attack )
                    score += 20;

                if( currentAction == ActionType.DefensiveSwitch )
                    score -= 75;

                if( currentAction == ActionType.OffensiveSwitch )
                    score -= 35;

                if( currentAction == ActionType.SupportiveStatus )
                    score += 15;

                if( currentAction == ActionType.Protect )
                    score -= 25;
            
            break;

            case ActionType.SupportiveStatus:

                if( currentAction == ActionType.SupportiveStatus )
                    score += 45;

                if( action.ActionResult?.Move?.MoveSO.Name == job.Move?.MoveSO.Name )
                    score += 5;

                if( currentAction == ActionType.Attack )
                    score -= 75;

                if( currentAction == ActionType.DefensiveSwitch )
                    score -= 50;

                if( currentAction == ActionType.Setup )
                    score += 15;

                if( currentAction == ActionType.OffensiveStatus )
                    score += 10;

                if( currentAction == ActionType.Protect )
                    score += 5;
            
            break;

            case ActionType.Protect:

                if( currentAction == ActionType.Protect )
                    score += 50;

                if( currentAction == ActionType.Attack )
                    score -= 75;

                if( currentAction == ActionType.DefensiveSwitch )
                    score += 10;

                if( currentAction == ActionType.OffensiveSwitch )
                    score += 5;

                if( currentAction == ActionType.Setup )
                    score -= 75;

                if( currentAction == ActionType.OffensiveStatus )
                    score -= 75;

                if( currentAction == ActionType.SupportiveStatus )
                    score += 5;
            
            break;
        }

        CurrentLog.Add( $"Final Job Alignment Score: {score * 2}" );
        CurrentLog.Add( $"" );
        return score * 2;
    }

    private DoomedOutcome CheckIfDoomedTurn( List<ActionEvaluation> actions, ExchangePack exchangePack )
    {
        //--Guaranteed Piece Loss
        int pieceLossCount = 0;
        for( int i = 0; i < actions.Count; i++ )
        {
            var action = actions[i];
            if( action.Top1.Attacker_EndOfTurnHP <= 0f )
                pieceLossCount++;
        }

        bool nearGuaranteedPieceLoss = pieceLossCount == actions.Count - 1;
        bool alwaysLoseAPiece = pieceLossCount == actions.Count;

        //--Attacker Cannot Act
        bool opponentThreatensKO = exchangePack.UsVS_Threat.OpponentThreatensKO;
        bool attackerMovesFirst = exchangePack.UsVS_Threat.AttackerMovesFirst;

        bool attackerCannotAct = opponentThreatensKO && !attackerMovesFirst;

        //--No Viable Switches
        int switchActionCount = 0;
        int unviableSwitches = 0;
        for( int i = 0; i < actions.Count; i++ )
        {
            var action = actions[i];
            if( action.Type == ActionType.OffensiveSwitch || action.Type == ActionType.DefensiveSwitch )
            {
                switchActionCount++;
                var switchLookAhead = CandidateSelect.GetMove_BestAttack( action.Top1.Attacker, action.Top1.Opponent, default ).Top;

                //--We use the look ahead PTKOs because those are the PTKOs that would be in effect for the following round. we use the "current" switch simulation HP Ratios because those would be the values we start the following round with.
                bool forceSwitchNextRound = UnitSim.PredictSwitchProbability( action.Top1.Opponent.Pokemon, switchLookAhead.AttackerPTKO, switchLookAhead.OpponentPTKO, switchLookAhead.AttackerMovedFirst, switchLookAhead.Attacker.BeginningHPR, switchLookAhead.Opponent.BeginningHPR, switchLookAhead.Opponent.Expendability ) > 0.7f;

                //--Does this line enable a revenge kill?
                bool canKO = switchLookAhead.AttackerPTKO >= PotentialToKO.Dangerous;
                bool enablesRevenge = canKO && ( switchLookAhead.OpponentPTKO <= PotentialToKO.Risky || switchLookAhead.AttackerMovedFirst );

                bool diesNextTurn = switchLookAhead.Attacker_DiesBeforeActing || switchLookAhead.Attacker_EndOfTurnHP <= 0f;

                bool unstablePosition = diesNextTurn;
                bool badFollowUp = switchLookAhead.AttackerPTKO <= PotentialToKO.Safe && !switchLookAhead.AttackerMovedFirst;

                if( enablesRevenge )
                    continue;

                //--This checks to see if the incoming damage when we switch in was the TwoHKO damage range (0.55f damage on incoming) or more, and then checks the look ahead attack round for how threatening we are the following turn.
                if( unstablePosition || ( badFollowUp && forceSwitchNextRound ) )
                    unviableSwitches++;
            }
            else
                continue;
        }

        int viableSwitches = switchActionCount - unviableSwitches;
        bool allSwitchesDoomed = viableSwitches == 0;

        //--Opponent Sweep Check
        List<Pokemon> ourTeamToBeSwept = null;
        int fasterThan = 0;
        int threatCount = 0;
        bool theyKO;
        bool sweepBeginning;
        bool sweepIncoming;

        for( int i = 0; i < actions.Count; i++ )
        {
            var action = actions[i];
            BattleAI_PokemonAdapter revengeCandidate = null;
            float switchProb = UnitSim.PredictSwitchProbability( action.Top1.Attacker.Pokemon, action.Top1.OpponentPTKO, action.Top1.AttackerPTKO, action.Top1.AttackerMovedFirst, action.Top1.Opponent.EndHPR, action.Top1.Attacker.EndHPR, action.Top1.Attacker.Expendability );
            bool readSwitch = UnityEngine.Random.value <= switchProb;

            if( action.Top1.Attacker_DiesBeforeActing || action.Top1.Attacker_EndOfTurnHP <= 0 )
            {
                var switchCandidate = CandidateSelect.GetSwitch_Revenge( Blackboard.TheirActiveBattleAIUnits ).Pokemon;
                if( switchCandidate != null )
                    revengeCandidate = GetPokemonAs_Adapter( switchCandidate );
            }
            else if( readSwitch )
            {
                var switchCandidate = CandidateSelect.GetSwitch_Defensive( CurrentUnitAdapter ).Pokemon;
                if( switchCandidate != null )
                    revengeCandidate = GetPokemonAs_Adapter( switchCandidate );
            }

            IBattleAIUnit nextPokemon;
            if( revengeCandidate != null )
                nextPokemon = revengeCandidate;
            else
                nextPokemon = action.Top1.Attacker;

            //--Keep in mind, this simulation is from the perspective of the opponent attacking us. Therefore, inside this TOP, WE are the opponent.
            var opponentSweepTOP = CandidateSelect.GetMove_BestAttack( action.Top1.Opponent, nextPokemon ).Top;
            
            ourTeamToBeSwept = GetRemainingAllyPokemon( nextPokemon.Pokemon );
            bool movesFirst = opponentSweepTOP.Attacker.Speed > opponentSweepTOP.Opponent.Speed;
            bool theyForceSwitch = UnitSim.PredictSwitchProbability( opponentSweepTOP.Opponent.Pokemon, opponentSweepTOP.AttackerPTKO, opponentSweepTOP.OpponentPTKO, movesFirst, opponentSweepTOP.Attacker.EndHPR, opponentSweepTOP.Opponent.EndHPR, opponentSweepTOP.Opponent.Expendability ) > 0.7f;

            theyKO = opponentSweepTOP.Opponent_DiesBeforeActing || opponentSweepTOP.Opponent_EndOfTurnHP <= 0f;
            sweepBeginning = theyKO || theyForceSwitch;

            if( sweepBeginning )
            {
                foreach( var ally in ourTeamToBeSwept )
                {
                    int allySpeed = GetUnitContextualSpeed( ally );

                    if( opponentSweepTOP.Attacker.Speed > allySpeed )
                        fasterThan++;

                    BattleAI_PokemonAdapter us = GetPokemonAs_Adapter( ally );
                    var ptko = Projection.Get_NeutralPTKO( opponentSweepTOP.Attacker, us );
                    if( ptko >= PotentialToKO.TwoHKO && opponentSweepTOP.Attacker.Speed > allySpeed || ptko >= PotentialToKO.Risky )
                        threatCount++;
                }
            }
        }

        if( fasterThan >= ourTeamToBeSwept.Count - 1 && ( threatCount > 3 || threatCount >= ourTeamToBeSwept.Count - 1 ) )
            sweepIncoming = true;
        else
            sweepIncoming = false;

        //--No Tempo Recovery Line Exists
        int tempoRecoveryScore = 0;
        TurnOutcomeProjection tempoCreatedTOP = default;
        for( int i = 0; i < actions.Count; i++ )
        {
            var action = actions[i];
            BattleAI_PokemonAdapter revengeCandidate = null;
            float switchProb = UnitSim.PredictSwitchProbability( action.Top1.Opponent.Pokemon, action.Top1.AttackerPTKO, action.Top1.OpponentPTKO, action.Top1.AttackerMovedFirst, action.Top1.Attacker.EndHPR, action.Top1.Opponent.EndHPR, action.Top1.Attacker.Expendability );
            bool readSwitch = UnityEngine.Random.value <= switchProb;

            if( action.Top1.Attacker_DiesBeforeActing || action.Top1.Attacker_EndOfTurnHP <= 0 )
            {
                var switchCandidate = CandidateSelect.GetSwitch_Revenge( Blackboard.TheirActiveBattleAIUnits ).Pokemon;
                if( switchCandidate != null )
                    revengeCandidate = GetPokemonAs_Adapter( switchCandidate );
            }
            else if( readSwitch )
            {
                var switchCandidate = CandidateSelect.GetSwitch_Revenge( Blackboard.TheirActiveBattleAIUnits ).Pokemon;
                if( switchCandidate != null )
                    revengeCandidate = GetPokemonAs_Adapter( switchCandidate );
            }

            IBattleAIUnit nextPokemon;
            if( revengeCandidate != null )
                nextPokemon = revengeCandidate;
            else
                nextPokemon = action.Top1.Attacker;

            var followUp = CandidateSelect.GetMove_BestAttack( nextPokemon, action.Top1.Opponent ).Top;

            bool revengeKill = followUp.Opponent_DiesBeforeActing || followUp.Opponent_EndOfTurnHP <= 0 || ( followUp.OpponentPTKO >= PotentialToKO.TwoHKO && followUp.AttackerMovedFirst );

            float switchNextProb = UnitSim.PredictSwitchProbability( followUp.Opponent.Pokemon, followUp.AttackerPTKO, followUp.OpponentPTKO, followUp.AttackerMovedFirst, followUp.Attacker.BeginningHPR, action.Top1.Opponent.EndHPR, action.Top1.Opponent.Expendability );
            bool forcesSwitch = switchNextProb >= 0.7f;

            bool favorableTrade = action.Top1.Opponent_EndOfTurnHP <= 0f || action.Top1.MutualKO;

            bool stabilizesNextTurn = followUp.Attacker_EndOfTurnHP > 0f && followUp.Attacker_EndOfTurnHP > 0.35f && followUp.OpponentPTKO <= PotentialToKO.TwoHKO;

            if( revengeKill )           tempoRecoveryScore += 2;
            if( forcesSwitch )          tempoRecoveryScore += 2;
            if( favorableTrade )        tempoRecoveryScore += 1;
            if( stabilizesNextTurn )    tempoRecoveryScore += 1;
        }

        bool noTempoRecoveryLine = tempoRecoveryScore == 0;
        bool weakTempoRecovery   = tempoRecoveryScore <= 2;

        //--Final Safe Line Check
        bool safeLineExists = false;
        for( int i = 0; i < actions.Count; i++ )
        {
            var action = actions[i];

            bool survives = action.Top1.Attacker_EndOfTurnHP > 0f && !action.Top1.Attacker_DiesBeforeActing;
            bool stabilizes = action.Top1.OpponentPTKO <= PotentialToKO.TwoHKO || action.Top1.Attacker_EndOfTurnHP >= 0.4f;

            if( survives && stabilizes )
            {
                safeLineExists = true;
                break;
            }
            else
                continue;
        }

        //--Overall Pressure check
        float pressure = 0;
        
        if( nearGuaranteedPieceLoss )       pressure += 1.0f;
        if( alwaysLoseAPiece )              pressure += 2.0f;

        if( allSwitchesDoomed )             pressure += 2.0f;
        else if( viableSwitches == 1 )      pressure += 1.0f;

        if( sweepIncoming )                 pressure += 2.5f;

        if( noTempoRecoveryLine )           pressure += 2.5f;
        else if( weakTempoRecovery )        pressure += 1.0f;

        if( attackerCannotAct )             pressure += 1.5f;

        if( safeLineExists )                pressure -= 2.5f;

        bool doomedTurn = pressure >= 5f;

        if( doomedTurn && safeLineExists && !sweepIncoming )
            doomedTurn = false;

        return new()
        {
            NearGuaranteedPieceLoss = nearGuaranteedPieceLoss,
            AlwaysLoseAPiece = alwaysLoseAPiece,
            OpponentThreatensKO = opponentThreatensKO,
            AttackerMovesFirst = attackerMovesFirst,
            AttackerCannotAct = attackerCannotAct,
            ViableSwitches = viableSwitches,
            AllSwitchesDoomed = allSwitchesDoomed,
            SweepIncoming = sweepIncoming,
            NoTempoRecoveryLine = noTempoRecoveryLine,
            TempoRecoveredTOP = tempoCreatedTOP,

            PressureScore = pressure,
            DoomedTurn = doomedTurn,
        };
    }

    public ThreatProfile GetThreatProfile( ExchangeEvaluation exchangeEval, BoardContext boardContext, IBattleAIUnit opponent, bool threatBrain = false, bool log = true )
    {
        ThreatProfile profile = new()
        {
            ThreatUnit = opponent,
            ThreatensImmediateKO = exchangeEval.OpponentThreatensKO,
            OutspeedsCurrent = exchangeEval.OpponentMovesFirst,
            ThreatPTKO = exchangeEval.OpponentPTKOR.PTKO,
        };

        if( !threatBrain )
        {
            if( log ) CurrentLog.Add( $"" );
            if( log ) CurrentLog.Add( $"===================================" );
            if( log ) CurrentLog.Add( $"=====[Building Threat Profile]=====" );
            if( log ) CurrentLog.Add( $"===================================" );
            if( log ) CurrentLog.Add( $"" );
        }
        else
        {
            if( log ) CurrentLog.Add( $"" );
            if( log ) CurrentLog.Add( $"====================================================" );
            if( log ) CurrentLog.Add( $"=====[Building Opponent's Threat Profile on Us]=====" );
            if( log ) CurrentLog.Add( $"====================================================" );
            if( log ) CurrentLog.Add( $"" );
        }

        //--Check opponent current sweep potential
        int threatened = 0;
        int faster = 0;

        var allies = boardContext.MyTeamAlive;

        foreach( var ally in allies )
        {
            int allySpeed = GetUnitContextualSpeed( ally );

            if( opponent.Speed > allySpeed )
                faster++;

            var ptko = Projection.Get_NeutralPTKO( opponent, ally );
            if( ( ptko >= PotentialToKO.TwoHKO && opponent.Speed > allySpeed ) || ptko > PotentialToKO.Risky )
                threatened++;
        }

        profile.ThreatenedAlliesCount = threatened;
        profile.OutspeedsAlliesCount = faster;

        profile.SweepPotential = faster >= allies.Count - 1 && ( threatened >= allies.Count - 1 || threatened > 3 );
        if( log ) CurrentLog.Add( $"Threatened Allies: {threatened}. Outsped Allies: {faster}. Sweep Potential: {profile.SweepPotential}" );

        //--Are we forced to switch
        profile.ForcesSwitch = exchangeEval.AttackerSwitches;
        if( log ) CurrentLog.Add( $"Exchange Evaluation predicted the opponent might force us to switch this turn: {profile.ForcesSwitch}" );

        //--Constraint Pressure. How many of our mons struggle against the opponent?
        float constraintPressure = 0f;
        int unSafeCount = 0;
        int stalledCount = 0;
        int safeResponses = 0;

        foreach( var ally in allies )
        {
            var ex = Projection.EvaluateExchange( ally, opponent );

            bool weFailToPressure = ex.AttackerPTKOR.PTKO < PotentialToKO.Risky;
            bool theyThreatenUs = ex.OpponentPTKOR.PTKO >= PotentialToKO.Risky;
            bool theyOutsustain = opponent.RoleProfile.Traits.Contains( RoleTrait.RecoveryMove ) && ex.AttackerPTKOR.PTKO < PotentialToKO.Dangerous;

            bool weSurvive = ex.OpponentPTKOR.PTKO < PotentialToKO.Dangerous;
            bool wePressure = ex.AttackerPTKOR.PTKO >= PotentialToKO.Risky;
            bool notCrippled = ex.OpponentPTKOR.PTKO <= PotentialToKO.TwoHKO;

            if( weFailToPressure )
                stalledCount++;

            if( weFailToPressure && theyThreatenUs )
                unSafeCount++;

            if( theyOutsustain )
                stalledCount++;

            if( weSurvive && wePressure )
                safeResponses++;

            if( notCrippled )
                safeResponses++;
        }

        constraintPressure += unSafeCount * 0.5f;
        constraintPressure += stalledCount * 0.35f;
        constraintPressure += Mathf.Max( 0, allies.Count - safeResponses );

        if( profile.ForcesSwitch )
            constraintPressure += 1.5f;

        if( profile.ThreatenedAlliesCount >= allies.Count - 1 )
            constraintPressure += 2f;

        if( opponent.RoleProfile.Traits.Contains( RoleTrait.TrappingMove ) )
            constraintPressure += 2f;

        if( opponent.RoleProfile.Traits.Contains( RoleTrait.TrappingAbility ) )
            constraintPressure += 3f;

        if( opponent.RoleProfile.Traits.Contains( RoleTrait.WideMoveCoverage ) )
            constraintPressure += 1f;

        profile.ConstrainingPressure = constraintPressure;

        //--Offensive Pressure
        float immediatePressure = 0f;

        if( profile.ThreatPTKO >= PotentialToKO.Dangerous )
            immediatePressure += 2f;

        if( profile.ThreatensImmediateKO )
            immediatePressure += 2f;

        if( profile.OutspeedsCurrent )
            immediatePressure += 2f;

        if( opponent.RoleProfile.PrimaryRole == RoleClass.RevengeKiller || opponent.RoleProfile.PrimaryRole == RoleClass.Sweeper )
            immediatePressure += 1f;

        profile.ImmediatePressure = immediatePressure;

        //--Escalating Pressure
        float escalatingPressure = 0f;
        bool escalating = opponent.RoleProfile.PrimaryRole == RoleClass.SetupSweeper ||
        opponent.RoleProfile.SecondaryRoles.Contains( RoleClass.SetupSweeper ) ||
        opponent.RoleProfile.Traits.Contains( RoleTrait.PhysicallyOffensiveSetup ) ||
        opponent.RoleProfile.Traits.Contains( RoleTrait.SpeciallyOffensiveSetup );

        if( escalating )
            escalatingPressure += 2f;

        escalatingPressure += profile.ImmediatePressure * 0.5f;
        profile.EscalatingPressure = escalatingPressure;

        //--Persistant Pressure
        float persistentPressure = 0f;

        if( opponent.RoleProfile.PrimaryRole == RoleClass.Wall )
            persistentPressure += 2f;

        if( opponent.RoleProfile.Biases.Contains( RoleBias.AttritionFocused ) )
            persistentPressure += 1f;

        if( opponent.RoleProfile.Traits.Contains( RoleTrait.RecoveryMove ) )
            persistentPressure += 1.5f;

        if( opponent.RoleProfile.Traits.Contains( RoleTrait.Phazes ) )
            persistentPressure += 1f;

        profile.PersistentPressure = persistentPressure;

        //--Disruptive Pressure
        float disruptivePressure = 0f;

        if( opponent.RoleProfile.Traits.Contains( RoleTrait.StatusSpreader ) )
            disruptivePressure += 1f;

        if( opponent.RoleProfile.Traits.Contains( RoleTrait.HazardSetter ) )
            disruptivePressure += 1f;

        if( opponent.RoleProfile.Traits.Contains( RoleTrait.Taunt ) )
            disruptivePressure += 1f;

        if( opponent.RoleProfile.Traits.Contains( RoleTrait.Encore ) )
            disruptivePressure += 1f;

        if( opponent.RoleProfile.Traits.Contains( RoleTrait.SpeedControl ) )
            disruptivePressure += 1f;

        profile.DisruptivePressure = disruptivePressure;

        //--Classify Threat Type
        Dictionary<ThreatType, float> threatScores = new()
        {
            { ThreatType.Constraining, profile.ConstrainingPressure },
            { ThreatType.Immediate, profile.ImmediatePressure },
            { ThreatType.Escalating, profile.EscalatingPressure },
            { ThreatType.Persistent, profile.PersistentPressure },
            { ThreatType.Disruptive, profile.DisruptivePressure },
        };

        profile.Type = threatScores.OrderByDescending( ts => ts.Value ).First().Key;

        //--Decay
        float decayScore = 0f;

        //--Self Debuffs
        bool oppHasSelfDebuffMove = UnitSim.CheckHasSelfDebuffMove( opponent.ActiveMoves );
        bool oppHasRecoilMove = UnitSim.CheckHasRecoilMove( opponent.ActiveMoves );

        if( oppHasSelfDebuffMove )
            decayScore += 2f;

        if( opponent.Item == ItemBattleEffectID.LifeOrb || oppHasRecoilMove )
        {
            decayScore += 1f;

            if( opponent.EndHPR <= 0.55f )
                decayScore += 1f;
        }

        if( exchangeEval.AttackerSurvives && exchangeEval.AttackerThreatensKO )
            decayScore += 1f;

        if( opponent.EndHPR <= 0.35f )
            decayScore += 1f;

        profile.DecayScore = decayScore;
        profile.IsDecaying = decayScore >= 2f;

        //--Pressure
        float basePressure = CalculateThreatPressure( profile );

        //--Decay reduces the persistence of a threat
        float decayMultiplier = 1f - Mathf.Clamp( profile.DecayScore * 0.15f, 0f, 0.5f );

        profile.PressureScore = basePressure * decayMultiplier;

        //--Urgency
        profile.Urgency = GetThreatUrgency( profile.PressureScore );

        if( log ) CurrentLog.Add( $"Constraining Pressure: {profile.ConstrainingPressure}" );
        if( log ) CurrentLog.Add( $"Immediate Pressure: {profile.ImmediatePressure}" );
        if( log ) CurrentLog.Add( $"Escalating Pressure: {profile.EscalatingPressure}" );
        if( log ) CurrentLog.Add( $"Persistent Pressure: {profile.PersistentPressure}" );
        if( log ) CurrentLog.Add( $"Disruptive Pressure: {profile.DisruptivePressure}" );
        if( log ) CurrentLog.Add( $"Base Pressure: {basePressure}, Decay Multiplier: {decayMultiplier}" );
        if( log ) CurrentLog.Add( $"" );
        if( log ) CurrentLog.Add( $"Final Results: Pressure Score: {profile.PressureScore}. Urgency: {profile.Urgency}. Threat Type: {profile.Type}" );
        if( log ) CurrentLog.Add( $"===================================" );
        if( log ) CurrentLog.Add( $"" );

        if( threatBrain )
        {
            if( log ) CurrentLog.Add( $"" );
            if( log ) CurrentLog.Add( $"" );
            if( log ) CurrentLog.Add( $"" );
        }

        return profile;
    }

    private float CalculateThreatPressure( ThreatProfile profile )
    {
        float pressure = 0;

        pressure += profile.ConstrainingPressure * 0.8f;
        pressure += profile.ImmediatePressure * 0.5f;
        pressure += profile.EscalatingPressure * 0.8f;
        pressure += profile.PersistentPressure * 0.7f;
        pressure += profile.DisruptivePressure * 0.6f;

        if( profile.ThreatensImmediateKO )      pressure += 1.5f;
        if( profile.OutspeedsCurrent )          pressure += 1.0f;
        if( profile.SweepPotential )            pressure += 2.0f;
        if( profile.ForcesSwitch )              pressure += 1.0f;

        return pressure;
    }

    private ThreatUrgency GetThreatUrgency( float pressure )
    {
        ThreatUrgency urgency;

        if( pressure >= 18f )            urgency = ThreatUrgency.Critical;
        else if( pressure >= 12f )       urgency = ThreatUrgency.High;
        else if( pressure >= 6f )       urgency = ThreatUrgency.Medium;
        else if( pressure > 0f )        urgency = ThreatUrgency.Low;
        else                            urgency = ThreatUrgency.None;

        return urgency;
    }

    public struct GPAData
    {
        public int WinConValue;
        public int BlockerValue;
        public int EnablerValue;

        public GamePlan GamePlan;
        public ActionEvaluation Action;

        public TurnOutcomeProjection TOP1;
        public TurnOutcomeProjection TOP2;
        public SimulatedUnit Attacker1;
        public SimulatedUnit Attacker2;
        public SimulatedUnit Opponent1;
        public SimulatedUnit Opponent2;

        public float DamageDoneNow;
        public float DamageDoneNext;
        public float DamageTakenNow;
        public float DamageTakenNext;

        public GPHealthBand Attacker1_StartBand;
        public GPHealthBand Attacker1_EndBand;
        public GPHealthBand Attacker2_StartBand;
        public GPHealthBand Attacker2_EndBand;
        public GPHealthBand Opponent1_StartBand;
        public GPHealthBand Opponent1_EndBand;
        public GPHealthBand Opponent2_StartBand;
        public GPHealthBand Opponent2_EndBand;

        public bool WeAreDifferentMonNext;
        public bool TheyAreDifferentMonNext;
        public bool WeSwitchedThisTurn;

        public bool WeFaintNow;
        public bool WeFaintNext;
        public bool WeAreDelayKOd;
        public bool TheyFaintNow;
        public bool TheyFaintNext;
        public bool TheyAreDelayKOd;

        public bool WeAreWinCon;
        public bool WeAreBlocker;
        public bool WeAreEnabler;

        public bool TheyAreWinCon;
        public bool TheyAreBlocker;
        public bool TheyAreEnabler;
    }

    public enum GPHealthBand { Healthy, Pressured, Critical, NearlyDead, Dead }
    private GPHealthBand Get_GamePlanHealthBand( float hpr )
    {
        if( hpr >= 0.7f )               return GPHealthBand.Healthy;
        else if( hpr >= 0.4f )          return GPHealthBand.Pressured;
        else if( hpr >= 0.2f )          return GPHealthBand.Critical;
        else if( hpr > 0f )             return GPHealthBand.NearlyDead;
        else                            return GPHealthBand.Dead;
    }

    private int EvaluateHPStateChange( GPHealthBand start, GPHealthBand end, int roleValue, bool penalties = false )
    {
        int shift = (int)start - (int)end;
        int score = 0;

        if( shift > 0 )
        {
            if( shift == 1 )            score = roleValue;
            else if( shift == 2 )       score = roleValue + 5;
            else if( shift == 3 )       score = roleValue + 15;
            else if( shift == 4 )       score = roleValue + 25;

            return score;
        }

        if( shift < 0 )
        {
            if( shift == -1 )            score = roleValue;
            else if( shift == -2 )       score = roleValue + 5;
            else if( shift == -3 )       score = roleValue + 15;
            else if( shift == -4 )       score = roleValue + 25;

            if( penalties )
                score += roleValue / 2;

            return -score;
        }

        return score;
    }

    private int GamePlanAlignment( ActionEvaluation action, GamePlan gp )
    {
        //--Unit Values
        const int wincon_value = 20;
        const int blocker_value = 15;
        const int enabler_value = 10;

        int score = 0;

        var top1 = action.Top1;
        var top2 = action.Top2;

        var attacker1 = action.Top1.Attacker;
        var attacker2 = action.Top2.Attacker;
        var opponent1 = action.Top1.Opponent;
        var opponent2 = action.Top2.Opponent;

        GPAData gpd = new()
        {
            WinConValue = wincon_value,
            BlockerValue = blocker_value,
            EnablerValue = enabler_value,

            GamePlan = gp,
            Action = action,

            TOP1 = action.Top1,
            TOP2 = action.Top2,
            Attacker1 = action.Top1.Attacker,
            Attacker2 = action.Top2.Attacker,
            Opponent1 = action.Top1.Opponent,
            Opponent2 = action.Top2.Opponent,

            DamageDoneNow = Mathf.Floor( ( opponent1.BeginningHPR - top1.Opponent_EndOfTurnHP ) * 1000f ) / 1000f,
            DamageDoneNext = Mathf.Floor( ( opponent2.BeginningHPR - top2.Opponent_EndOfTurnHP ) * 1000f ) / 1000f,
            DamageTakenNow = Mathf.Floor( ( attacker1.BeginningHPR - top1.Attacker_EndOfTurnHP ) * 1000f ) / 1000f,
            DamageTakenNext = Mathf.Floor( ( attacker2.BeginningHPR - top2.Attacker_EndOfTurnHP ) * 1000f ) / 1000f,

            Attacker1_StartBand = Get_GamePlanHealthBand( top1.Attacker.BeginningHPR ),
            Attacker1_EndBand = Get_GamePlanHealthBand( top1.Attacker_EndOfTurnHP ),

            Attacker2_StartBand = Get_GamePlanHealthBand( top2.Attacker.BeginningHPR ),
            Attacker2_EndBand = Get_GamePlanHealthBand( top2.Attacker_EndOfTurnHP ),

            Opponent1_StartBand = Get_GamePlanHealthBand( top1.Opponent.BeginningHPR ),
            Opponent1_EndBand = Get_GamePlanHealthBand( top1.Opponent_EndOfTurnHP ),

            Opponent2_StartBand = Get_GamePlanHealthBand( top2.Opponent.BeginningHPR ),
            Opponent2_EndBand = Get_GamePlanHealthBand( top2.Opponent_EndOfTurnHP ),
            
            WeAreDifferentMonNext = attacker1.Pokemon != attacker2.Pokemon,
            TheyAreDifferentMonNext = opponent1.Pokemon != opponent2.Pokemon,

            WeSwitchedThisTurn = action.Type == ActionType.OffensiveSwitch || action.Type == ActionType.DefensiveSwitch,

            WeFaintNow = top1.Attacker_EndOfTurnHP <= 0f,
            WeFaintNext = top2.Attacker_EndOfTurnHP <= 0f,
            WeAreDelayKOd = top1.Attacker_EndOfTurnHP <= 0f && attacker1.Pokemon == attacker2.Pokemon,

            TheyFaintNow = top1.Opponent_EndOfTurnHP <= 0f,
            TheyFaintNext = top2.Opponent_EndOfTurnHP <= 0f,
            TheyAreDelayKOd = top1.Opponent_EndOfTurnHP <= 0f && opponent1.Pokemon == opponent2.Pokemon,

            WeAreWinCon = attacker1.Pokemon == gp.OurPrimaryWinCon,
            WeAreBlocker = gp.OurBlockers.Contains( attacker1.Pokemon ),
            WeAreEnabler = gp.OurEnablers.Contains( attacker1.Pokemon ),

            TheyAreWinCon = opponent1.Pokemon == gp.TheirPrimaryWinCon,
            TheyAreBlocker = gp.TheirBlockers.Contains( opponent1.Pokemon ),
            TheyAreEnabler = gp.TheirEnablers.Contains( opponent1.Pokemon ),
        };

        CurrentLog.Add( $"" );
        CurrentLog.Add( $"===============================================" );
        CurrentLog.Add( $"=====[Game Plan Alignment ({action.Type})]=====" );
        CurrentLog.Add( $"===============================================" );
        CurrentLog.Add( $"" );

        score += GPScore_OffensiveProgress( gpd );
        score += GPScore_PreservationProgress( gpd );
        score += GPScore_SevereStatusProgress( gpd );
        score += GPScore_StatChangeProgress( gpd );
        score += GPScore_DisruptionProgress( gpd );
        score += GPScore_PositionProgress( gpd );
        score += GPScore_BattlefieldProgress( gpd );

        //-----------------------------------------------------------------------------------
        //--Preserving Our Critical Units----------------------------------------------------
        //-----------------------------------------------------------------------------------

        CurrentLog.Add( $"Final Game Plan Alignment score for {attacker1.Name}'s {action.Type}: {score}" );
        CurrentLog.Add( $"===============================================" );
        CurrentLog.Add( $"" );

        return score;
    }

    private int GPScore_OffensiveProgress( GPAData gpd )
    {
        int score = 0;
        
        //-----------------------------------------------------------------------------------
        //--Offensive Progress Against Opponent----------------------------------------------
        //-----------------------------------------------------------------------------------
        if( !gpd.WeSwitchedThisTurn )
        {
            //--Win Con--------------------------------------------------------------------------
            if( gpd.TheyAreWinCon )
            {
                CurrentLog.Add( $"[Offensive Progress][Win Con] Target is their Win Condition" );

                score -= EvaluateHPStateChange( gpd.Opponent1_StartBand, gpd.Opponent1_EndBand, gpd.WinConValue );
                CurrentLog.Add( $"[Offensive Progress][Win Con] This Turn HP Band: {gpd.Opponent1_StartBand} -> {gpd.Opponent1_EndBand}. Bands Crossed: {(int)gpd.Opponent1_StartBand - (int)gpd.Opponent1_EndBand}. Score: {score}" );
                
                if( gpd.TheyFaintNow )
                {
                    score += gpd.WinConValue + 5;
                    CurrentLog.Add( $"[Offensive Progress][Win Con] They faint this turn. Score: {score}" );
                }
                else if( gpd.TheyAreDelayKOd )
                {
                    score += gpd.WinConValue;
                    CurrentLog.Add( $"[Offensive Progress][Win Con] They faint next turn. Score: {score}" );
                }
            }
            //--Blocker------------------------------------------------------------------------------
            else if( gpd.TheyAreBlocker )
            {
                CurrentLog.Add( $"[Offensive Progress][Blocker] Target is one of their Blockers" );

                score -= EvaluateHPStateChange( gpd.Opponent1_StartBand, gpd.Opponent1_EndBand, gpd.BlockerValue );
                CurrentLog.Add( $"[Offensive Progress][Blocker] This Turn HP Band: {gpd.Opponent1_StartBand} -> {gpd.Opponent1_EndBand}. Bands Crossed: {(int)gpd.Opponent1_StartBand - (int)gpd.Opponent1_EndBand}. Score: {score}" );
                
                if( gpd.TheyFaintNow )
                {
                    score += gpd.BlockerValue + 10;
                    CurrentLog.Add( $"[Offensive Progress][Blocker] They faint this turn. Score: {score}" );
                }
                else if( gpd.TheyAreDelayKOd )
                {
                    score += gpd.BlockerValue + 5;
                    CurrentLog.Add( $"[Offensive Progress][Blocker] They faint next turn. Score: {score}" );
                }
            }
            //--Enabler-------------------------------------------------------------------------------
            else if( gpd.TheyAreEnabler )
            {
                CurrentLog.Add( $"[Offensive Progress][Enabler] Target is one of their Enablers." );

                score -= EvaluateHPStateChange( gpd.Opponent1_StartBand, gpd.Opponent1_EndBand, gpd.EnablerValue );
                CurrentLog.Add( $"[Offensive Progress][Enabler] This Turn HP Band: {gpd.Opponent1_StartBand} -> {gpd.Opponent1_EndBand}. Bands Crossed: {(int)gpd.Opponent1_StartBand - (int)gpd.Opponent1_EndBand}. Score: {score}" );
                
                if( gpd.TheyFaintNow )
                {
                    score += gpd.EnablerValue + 5;
                    CurrentLog.Add( $"[Offensive Progress][Enabler] They faint this turn. Score: {score}" );
                }
                else if( gpd.TheyAreDelayKOd )
                {
                    score += gpd.EnablerValue;
                    CurrentLog.Add( $"[Offensive Progress][Enabler] They faint next turn. Score: {score}" );
                }
            }
        }

        return score;
    }

    private int GPScore_PreservationProgress( GPAData gpd )
    {
        int score = 0;

        //--Win Con--------------------------------------------------------------------------
        if( gpd.WeAreWinCon && !gpd.WeSwitchedThisTurn )
        {
            CurrentLog.Add( $"[Preservation][Win Con] This is our WinCon" );

            score += EvaluateHPStateChange( gpd.Attacker1_StartBand, gpd.Attacker1_EndBand, gpd.WinConValue );
            CurrentLog.Add( $"[Offensive Progress][Win Con] This Turn HP Band: {gpd.Attacker1_StartBand} -> {gpd.Attacker1_EndBand}. Bands Crossed: {(int)gpd.Attacker1_StartBand - (int)gpd.Attacker1_EndBand}. Score: {score}" );   
        }
        else if( gpd.WeAreWinCon && gpd.WeSwitchedThisTurn )
        {
            if( gpd.DamageTakenNow >= 0.4f )
            {
                score -= gpd.WinConValue + 10;
                CurrentLog.Add( $"[Preservation][Win Con] We switch in our win condition this turn and take significant incoming damage. Score: {score}" );
            }
        }
        //--Blocker------------------------------------------------------------------------------
        else if( gpd.WeAreBlocker && !gpd.WeSwitchedThisTurn )
        {
            CurrentLog.Add( $"[Preservation][Blocker] This is one of our Blockers" );

            score += EvaluateHPStateChange( gpd.Attacker1_StartBand, gpd.Attacker1_EndBand, gpd.BlockerValue );
            CurrentLog.Add( $"[Offensive Progress][Blocker] This Turn HP Band: {gpd.Attacker1_StartBand} -> {gpd.Attacker1_EndBand}. Bands Crossed: {(int)gpd.Attacker1_StartBand - (int)gpd.Attacker1_EndBand}. Score: {score}" );                
        }
        else if( gpd.WeAreBlocker && gpd.WeSwitchedThisTurn )
        {
            if( gpd.DamageTakenNow >= 0.4f )
            {
                score -= gpd.BlockerValue + 5;
                CurrentLog.Add( $"[Preservation][Blocker] We switch in one of our blockers this turn and take significant incoming damage. Score: {score}" );
            }
        }
        //--Enabler------------------------------------------------------------------------------
        else if( gpd.WeAreEnabler && !gpd.WeSwitchedThisTurn )
        {
            CurrentLog.Add( $"[Preservation][Enabler] This is one of our Enablers" );

            score += EvaluateHPStateChange( gpd.Attacker1_StartBand, gpd.Attacker1_EndBand, gpd.EnablerValue );
            CurrentLog.Add( $"[Offensive Progress][Enabler] This Turn HP Band: {gpd.Attacker1_StartBand} -> {gpd.Attacker1_EndBand}. Bands Crossed: {(int)gpd.Attacker1_StartBand - (int)gpd.Attacker1_EndBand}. Score: {score}" );                
        }
        else if( gpd.WeAreEnabler && gpd.WeSwitchedThisTurn )
        {
            if( gpd.DamageTakenNow >= 0.4f )
            {
                score -= gpd.EnablerValue;
                CurrentLog.Add( $"[Preservation][Enabler] We switch in one of our enablers this turn and take significant incoming damage. Score: {score}" );
            }
        }

        CurrentLog.Add( $"[Preservation] Final Preservation Progress Score: {score}" );

        return score;
    }

    private int GPScore_SevereStatusProgress( GPAData gpd )
    {
        int score = 0;
        
        //--Data!
        var ourTraits = gpd.Attacker1.RoleProfile.Traits;
        var theirTraits = gpd.Opponent1.RoleProfile.Traits;

        //--Severe Status Application
        //--We Apply
        bool weBurn = !gpd.TheyAreDifferentMonNext && gpd.Opponent1.SevereStatus == SevereConditionID.None && gpd.Opponent2.SevereStatus == SevereConditionID.BRN;
        bool weFrost = !gpd.TheyAreDifferentMonNext && gpd.Opponent1.SevereStatus == SevereConditionID.None && gpd.Opponent2.SevereStatus == SevereConditionID.FBT;
        bool wePoison = !gpd.TheyAreDifferentMonNext && gpd.Opponent1.SevereStatus == SevereConditionID.None && gpd.Opponent2.SevereStatus == SevereConditionID.PSN;
        bool weToxic = !gpd.TheyAreDifferentMonNext && gpd.Opponent1.SevereStatus == SevereConditionID.None && gpd.Opponent2.SevereStatus == SevereConditionID.TOX;
        bool weParalyze = !gpd.TheyAreDifferentMonNext && gpd.Opponent1.SevereStatus == SevereConditionID.None && gpd.Opponent2.SevereStatus == SevereConditionID.PAR;
        bool weSleep = !gpd.TheyAreDifferentMonNext && gpd.Opponent1.SevereStatus == SevereConditionID.None && gpd.Opponent2.SevereStatus == SevereConditionID.SLP;

        bool weStatus = weBurn || weFrost || wePoison || weToxic || weParalyze || weSleep;

        //--They Apply
        bool theyBurn = !gpd.TheyAreDifferentMonNext && gpd.Attacker1.SevereStatus == SevereConditionID.None && gpd.Attacker2.SevereStatus == SevereConditionID.BRN;
        bool theyFrost = !gpd.TheyAreDifferentMonNext && gpd.Attacker1.SevereStatus == SevereConditionID.None && gpd.Attacker2.SevereStatus == SevereConditionID.FBT;
        bool theyPoison = !gpd.TheyAreDifferentMonNext && gpd.Attacker1.SevereStatus == SevereConditionID.None && gpd.Attacker2.SevereStatus == SevereConditionID.PSN;
        bool theyToxic = !gpd.TheyAreDifferentMonNext && gpd.Attacker1.SevereStatus == SevereConditionID.None && gpd.Attacker2.SevereStatus == SevereConditionID.TOX;
        bool theyParalyze = !gpd.TheyAreDifferentMonNext && gpd.Attacker1.SevereStatus == SevereConditionID.None && gpd.Attacker2.SevereStatus == SevereConditionID.PAR;
        bool theySleep = !gpd.TheyAreDifferentMonNext && gpd.Attacker1.SevereStatus == SevereConditionID.None && gpd.Attacker2.SevereStatus == SevereConditionID.SLP;

        bool theyStatus = theyBurn || theyFrost || theyPoison || theyToxic || theyParalyze || theySleep;

        //--Value of Status Application Checks (did we burn a physical attacker? did they toxic our wall?)
        bool theyAreBurnWeak = theirTraits.Contains( RoleTrait.BurnWeak );
        bool theyAreFrostWeak = theirTraits.Contains( RoleTrait.FrostWeak );
        bool theyAreToxicWeak = theirTraits.Contains( RoleTrait.ToxicWeak );
        bool theyAreParalysisWeak = theirTraits.Contains( RoleTrait.ParalysisWeak  );

        bool weAreBurnWeak = ourTraits.Contains( RoleTrait.BurnWeak );
        bool weAreFrostWeak = ourTraits.Contains( RoleTrait.FrostWeak );
        bool weAreToxicWeak = ourTraits.Contains( RoleTrait.ToxicWeak );
        bool weAreParalysisWeak = ourTraits.Contains( RoleTrait.ParalysisWeak  );

        bool wePassiveRecover = ourTraits.Contains( RoleTrait.RecoveryItem ) || ourTraits.Contains( RoleTrait.RecoveryAbility );
        bool theyPassiveRecover = theirTraits.Contains( RoleTrait.RecoveryItem ) || theirTraits.Contains( RoleTrait.RecoveryAbility );

        int paralysisValue = gpd.TheyAreWinCon ? 15 : gpd.TheyAreBlocker ? 10 : gpd.TheyAreEnabler ? 5 : 0;
        int sleepValue = gpd.TheyAreWinCon ? 20 : gpd.TheyAreBlocker ? 15 : gpd.TheyAreEnabler ? 10 : 0;

        bool weAreGamePlanTarget = gpd.WeAreWinCon || gpd.WeAreBlocker || gpd.WeAreEnabler;
        bool theyAreGamePlanTarget = gpd.TheyAreWinCon || gpd.TheyAreBlocker || gpd.TheyAreEnabler;

        if( weStatus && theyAreGamePlanTarget )
        {
            score += 5;
            CurrentLog.Add( $"[Severe Status] We status them and they are a game plan target." );

            if( gpd.TheyAreWinCon )
            {
                score += gpd.WinConValue;
                CurrentLog.Add( $"[Severe Status] They are the opponent's Win Condition." );
            }
            else if( gpd.TheyAreBlocker )
            {
                score += gpd.BlockerValue;
                CurrentLog.Add( $"[Severe Status] They are one of the opponent's Blockers." );
            }
            else if( gpd.TheyAreEnabler )
            {
                score += gpd.EnablerValue;
                CurrentLog.Add( $"[Severe Status] They are one of the opponent's Enablers." );
            }

            if( weBurn && theyAreBurnWeak )
            {
                score += 10;
                CurrentLog.Add( $"[Severe Status] We burn them and they are burn weak." );
            }

            if( weFrost && theyAreFrostWeak )
            {
                score += 10;
                CurrentLog.Add( $"[Severe Status] We frostbite them and they are frostbite weak." );
            }

            if( wePoison && theyPassiveRecover )
            {
                score += 5;
                CurrentLog.Add( $"[Severe Status] We poison them and they have passive recovery, effectively neutralizing it." );
            }

            if( weToxic && theyAreToxicWeak )
            {
                score += 15;
                CurrentLog.Add( $"[Severe Status] We toxic them and they are toxic weak (probably a wall)." );
            }

            if( weParalyze && theyAreParalysisWeak )
            {
                score += paralysisValue;
                CurrentLog.Add( $"[Severe Status] We paralyze them and they are paralysis weak." );
            }

            if( weSleep )
            {
                score += sleepValue;
                CurrentLog.Add( $"[Severe Status] We sleep them." );
            }
        }

        if( theyStatus && weAreGamePlanTarget )
        {
            score -= 10;
            CurrentLog.Add( $"[Severe Status] They status us and we are essential to our game plan. Score: {score}" );

            if( gpd.WeAreWinCon )
            {
                score -= gpd.WinConValue + 10;
                CurrentLog.Add( $"[Severe Status] We are our Win Condition. Score: {score}" );
            }
            else if( gpd.WeAreBlocker )
            {
                score -= gpd.BlockerValue + 7;
                CurrentLog.Add( $"[Severe Status] We are one of our Blockers. Score: {score}" );
            }
            else if( gpd.WeAreEnabler )
            {
                score -= gpd.EnablerValue + 5;
                CurrentLog.Add( $"[Severe Status] We are one of our Enablers. Score: {score}" );
            }

            if( theyBurn && weAreBurnWeak )
            {
                score -= 10;
                CurrentLog.Add( $"[Severe Status] They burn us and we are burn weak. Score: {score}" );
            }

            if( theyFrost && weAreFrostWeak )
            {
                score -= 10;
                CurrentLog.Add( $"[Severe Status] They frostbite us and we are frostbite weak. Score: {score}" );
            }

            if( theyPoison && wePassiveRecover )
            {
                score -= 5;
                CurrentLog.Add( $"[Severe Status] They poison us and we have passive recovery, effectively neutralizing it. Score: {score}" );
            }

            if( theyToxic && weAreToxicWeak )
            {
                score -= 15;
                CurrentLog.Add( $"[Severe Status] They toxic us and we are toxic weak (probably a wall). Score: {score}" );
            }

            if( theyParalyze && weAreParalysisWeak )
            {
                score -= paralysisValue;
                CurrentLog.Add( $"[Severe Status] They paralyze us and we are paralysis weak. Score: {score}" );
            }

            if( theySleep )
            {
                score -= sleepValue;
                CurrentLog.Add( $"[Severe Status] They sleep us. Score: {score}" );
            }
        }

        CurrentLog.Add( $"[Severe Status] Final Severe Status Progress Score: {score}" );

        return score;
    }

    private int GPScore_StatChangeProgress( GPAData gpd )
    {
        int score = 0;

        if( gpd.WeAreDifferentMonNext )
            return 0;

        var ourRP = gpd.TOP1.Attacker.RoleProfile;
        var ourStatStages1 = gpd.TOP1.Attacker.StatStages;
        var ourStatStages2 = gpd.TOP2.Attacker.StatStages;

        bool statsChanged = false;

        bool weAreGamePlanUnit = gpd.WeAreWinCon || gpd.WeAreBlocker || gpd.WeAreEnabler;

        foreach( var kvp in ourStatStages2 )
        {
            if( ourStatStages1.TryGetValue( kvp.Key, out var stage ) && stage != ourStatStages2[kvp.Key] && !gpd.WeSwitchedThisTurn )
            {
                statsChanged = true;
                break;
            }
        }

        if( statsChanged )
        {
            var gp = gpd.GamePlan;
            var oppTeam = GetAllyTeamAs_Adapter( gpd.TOP1.Opponent.Pokemon ).Where( p => p.EndHPR > 0f ).ToList();
            Dictionary<Pokemon, ( TurnOutcomeProjection before, TurnOutcomeProjection after )> ourTOPs = new();
            Dictionary<Pokemon, ( TurnOutcomeProjection before, TurnOutcomeProjection after )> theirTOPs = new();

            foreach( var opp in oppTeam )
            {
                var ourBefore = CandidateSelect.GetMove_BestAttack( gpd.Attacker1, opp ).Top;
                var ourAfter = CandidateSelect.GetMove_BestAttack( gpd.Attacker2, opp ).Top;

                ourTOPs.Add( opp.Pokemon, ( ourBefore, ourAfter ) );

                var theirBefore = CandidateSelect.GetMove_BestAttack( opp, gpd.Attacker1 ).Top;
                var theirAfter = CandidateSelect.GetMove_BestAttack( opp, gpd.Attacker2 ).Top;

                theirTOPs.Add( opp.Pokemon, ( theirBefore, theirAfter ) );
            }

            int carryPotential = 0;

            int offensiveStagesGained = 0;
            int defensiveStagesGained = 0;
            int speedStagesGained = 0;

            int offensiveStagesLost = 0;
            int defensiveStagesLost = 0;
            int speedStagesLost = 0;

            int kosBefore = 0;
            int kosAfter = 0;

            int gpKOsBefore = 0;
            int gpKOsAfter = 0;

            int outSpeedsBefore = 0;
            int outSpeedsAfter = 0;

            int gpOutSpeedsBefore = 0;
            int gpOutSpeedsAfter = 0;

            int survivabilityGained = 0;
            int survivabilityLost = 0;

            int gpSurvivedBefore = 0;
            int gpSurvivedAfter = 0;

            bool gainedSpeedControl;
            bool lostSpeedControl;

            if( weAreGamePlanUnit )
            {
                //--General Stat Improvement check
                foreach( var sc in ourStatStages2 )
                {
                    var stat = sc.Key;
                    int delta = ourStatStages2[stat] - ourStatStages1[stat];

                    if( delta > 0 )
                    {
                        if( sc.Key == Stat.Attack || sc.Key == Stat.SpAttack )
                            offensiveStagesGained += delta;

                        if( sc.Key == Stat.Defense || sc.Key == Stat.SpDefense )
                            defensiveStagesGained += delta;

                        if( sc.Key == Stat.Speed )
                            speedStagesGained += delta;
                    }

                    if( delta < 0 )
                    {
                        if( sc.Key == Stat.Attack || sc.Key == Stat.SpAttack )
                            offensiveStagesLost -= delta;

                        if( sc.Key == Stat.Defense || sc.Key == Stat.SpDefense )
                            defensiveStagesLost -= delta;

                        if( sc.Key == Stat.Speed )
                            speedStagesLost -= delta;
                    }
                }
            }

            //--Sweep improvement check
            bool atkChanged = ourStatStages1[Stat.Attack] != ourStatStages2[Stat.Attack];
            bool spAtkChanged = ourStatStages1[Stat.SpAttack] != ourStatStages2[Stat.SpAttack];
            bool speedChanged = ourStatStages1[Stat.Speed] != ourStatStages2[Stat.Speed];

            if( atkChanged || spAtkChanged || speedChanged )
            {
                foreach( var kvp in ourTOPs )
                {       
                    var opp = kvp.Key;
                    ( TurnOutcomeProjection ourBefore, TurnOutcomeProjection ourAfter ) = kvp.Value;
                    ( TurnOutcomeProjection theirBefore, TurnOutcomeProjection theirAfter ) = theirTOPs[opp];

                    var ourBeforePTKO = ourBefore.AttackerPTKO;
                    var ourAfterPTKO = ourAfter.AttackerPTKO;

                    var theirBeforePTKO = theirBefore.AttackerPTKO;
                    var theirAfterPTKO = theirAfter.AttackerPTKO;

                    bool weOutSpeedNow = ourBefore.AttackerMovedFirst;
                    bool weOutSpeedNext = ourAfter.AttackerMovedFirst;
                    
                    bool theyAreWinCon = gp.TheirPrimaryWinCon == opp;
                    bool theyAreBlocker = gp.TheirBlockers.Contains( opp );
                    bool theyAreEnabler = gp.TheirEnablers.Contains( opp );
                    bool theyAreGamePlanUnit = theyAreWinCon || theyAreBlocker || theyAreEnabler;

                    if( ourBeforePTKO >= PotentialToKO.Dangerous && ( weOutSpeedNow || theirBeforePTKO <= PotentialToKO.TwoHKO ) )
                    {
                        kosBefore++;

                        if( theyAreGamePlanUnit )
                            gpKOsBefore++;
                    }

                    if( ourAfterPTKO >= PotentialToKO.Dangerous && ( weOutSpeedNext || theirAfterPTKO <= PotentialToKO.TwoHKO ) )
                    {
                        kosAfter++;

                        if( theyAreGamePlanUnit )
                            gpKOsAfter++;
                    }

                    if( weOutSpeedNow )
                    {
                        outSpeedsBefore++;

                        if( theyAreGamePlanUnit )
                            gpOutSpeedsBefore++;
                    }
                    
                    if( weOutSpeedNext )
                    {
                        outSpeedsAfter++;

                        if( theyAreGamePlanUnit )
                            gpOutSpeedsAfter++;
                    }
                }
            }

            //--Walling/Survivability improvement check
            bool defChanged = ourStatStages1[Stat.Defense] != ourStatStages2[Stat.Defense];
            bool spDefChanged = ourStatStages1[Stat.SpDefense] != ourStatStages2[Stat.SpDefense];

            if( defChanged || spDefChanged )
            {
                foreach( var kvp in theirTOPs )
                {
                    var opp = kvp.Key;
                    ( TurnOutcomeProjection theirBefore, TurnOutcomeProjection theirAfter ) = kvp.Value;

                    bool theyAreWinCon = gp.TheirPrimaryWinCon == opp;
                    bool theyAreBlocker = gp.TheirBlockers.Contains( opp );
                    bool theyAreEnabler = gp.TheirEnablers.Contains( opp );
                    bool theyAreGamePlanUnit = theyAreWinCon || theyAreBlocker || theyAreEnabler;

                    var theirBeforePTKO = theirBefore.AttackerPTKO;
                    var theirAfterPTKO = theirAfter.AttackerPTKO;

                    int ptkoDelta = theirBeforePTKO - theirAfterPTKO;

                    if( ptkoDelta > 0 )
                        survivabilityGained += ptkoDelta;

                    if( ptkoDelta < 0 )
                        survivabilityLost += Mathf.Abs( ptkoDelta );

                    if( theyAreGamePlanUnit && ( theirBeforePTKO <= PotentialToKO.TwoHKO && !theirBefore.AttackerMovedFirst || theirBeforePTKO <= PotentialToKO.Safe ) )
                        gpSurvivedBefore++;

                    if( theyAreGamePlanUnit && ( theirAfterPTKO <= PotentialToKO.TwoHKO && !theirBefore.AttackerMovedFirst || theirAfterPTKO <= PotentialToKO.Safe ) )
                        gpSurvivedAfter++;
                }
            }

            int kosGained = kosAfter - kosBefore;
            int gpKOsGained = gpKOsAfter - gpKOsBefore;
            int speedGained = outSpeedsAfter - outSpeedsBefore;
            int gpSpeedGained = gpOutSpeedsAfter - gpOutSpeedsBefore;
            int gpSurvivesGained = gpSurvivedAfter - gpSurvivedBefore;

            gainedSpeedControl = outSpeedsAfter > outSpeedsBefore + 1 || outSpeedsAfter > 3 || ( speedGained > 2 && outSpeedsBefore > 2 );
            lostSpeedControl = outSpeedsAfter < outSpeedsBefore - 1 || outSpeedsBefore >= 3 && outSpeedsAfter < 3 || ( speedGained < 2 && outSpeedsBefore > 3 );

            CurrentLog.Add( $"[Stat Changes] Our stat stages change this turn." );

            if( kosAfter > 3 && kosGained > 0 )
                carryPotential += 5;

            CurrentLog.Add( $"[Stat Changes] KOs After: {kosAfter}. Sweep Value: {carryPotential}" );

            if( kosGained > 2 )
                carryPotential += 5;

            CurrentLog.Add( $"[Stat Changes] KOs Gained: {kosGained}. Sweep Value: {carryPotential}" );

            if( gpKOsGained > 1 )
                carryPotential += 5;

            CurrentLog.Add( $"[Stat Changes] Gameplan KOs Gained: {gpKOsGained}. Sweep Value: {carryPotential}" );

            if( outSpeedsAfter > 3 && speedGained > 0 )
                carryPotential += 5;

            CurrentLog.Add( $"[Stat Changes] Outspeeds After: {outSpeedsAfter}. Sweep Value: {carryPotential}" );

            if( speedGained > 2 )
                carryPotential += 5;

            CurrentLog.Add( $"[Stat Changes] Outspeeds gained Gained: {speedGained}. Sweep Value: {carryPotential}" );

            if( gpSpeedGained > 1 )
                carryPotential += 5;

            if( gpSurvivesGained > 1 )
                carryPotential += 5;

            CurrentLog.Add( $"[Stat Changes] Gameplan Outspeeds Gained: {gpSpeedGained}. Sweep Value: {carryPotential}" );

            score += carryPotential;
            
            score += kosGained * 3;
            score += speedGained * 3;
            score += survivabilityGained * 3;

            CurrentLog.Add( $"[Stat Changes] KOs Gained ({kosGained}) * 3: {kosGained * 3}. Score: {score}" );
            CurrentLog.Add( $"[Stat Changes] Speed Gained ({speedGained}) * 3: {speedGained * 3}. Score: {score}" );
            CurrentLog.Add( $"[Stat Changes] Survivability Gained ({survivabilityGained}) * 3: {survivabilityGained * 3}. Score: {score}" );

            score += gpKOsGained * 5;
            score += gpSpeedGained * 5;
            score += gpSurvivesGained * 5;
            
            CurrentLog.Add( $"[Stat Changes] Gameplan KOs Gained ({gpKOsGained}) * 5: {gpKOsGained * 5}. Score: {score}" );
            CurrentLog.Add( $"[Stat Changes] Gameplan Outspeeds Gained ({gpSpeedGained}) * 5: {gpSpeedGained * 5}. Score: {score}" );
            CurrentLog.Add( $"[Stat Changes] Gameplan Survives Gained ({gpSurvivesGained}) * 5: {gpSurvivesGained * 5}. Score: {score}" );

            score += offensiveStagesGained * 3;
            score += defensiveStagesGained * 3;
            score += speedStagesGained * 5;

            CurrentLog.Add( $"[Stat Changes] Offensive Stages Gained ({offensiveStagesGained}) * 2: {offensiveStagesGained * 2}. Score: {score}" );
            CurrentLog.Add( $"[Stat Changes] Offensive Stages Gained ({defensiveStagesGained}) * 2: {defensiveStagesGained * 2}. Score: {score}" );
            CurrentLog.Add( $"[Stat Changes] Offensive Stages Gained ({speedStagesGained}) * 3: {speedStagesGained * 3}. Score: {score}" );

            score -= offensiveStagesLost * 2;
            score -= defensiveStagesLost * 2;
            score -= speedStagesLost * 3;

            CurrentLog.Add( $"[Stat Changes] Offensive Stages Lost ({offensiveStagesLost}) * 2: {offensiveStagesLost * 2}. Score: {score}" );
            CurrentLog.Add( $"[Stat Changes] Offensive Stages Lost ({defensiveStagesLost}) * 2: {defensiveStagesLost * 2}. Score: {score}" );
            CurrentLog.Add( $"[Stat Changes] Offensive Stages Lost ({speedStagesLost}) * 3: {speedStagesLost * 3}. Score: {score}" );

            score -= survivabilityLost * 3;

            CurrentLog.Add( $"[Stat Changes] Survivability Lost ({survivabilityLost}) * 3: {survivabilityLost * 3}. Score: {score}" );

            if( gainedSpeedControl )
                score += 10;

            if( lostSpeedControl )
                score -= 15;
        }

        return score;
    }

    private int GPScore_DisruptionProgress( GPAData gpd )
    {
        int score = 0;

        //--This entire scoring module will need to be revisited once Threat Intent and doubles coordination exists.

        var ourTraits = gpd.Attacker1.RoleProfile.Traits;
        var theirTraits = gpd.Opponent1.RoleProfile.Traits;

        bool weTaunt = !gpd.TheyAreDifferentMonNext && !gpd.Opponent1.VolatileStatuses.Contains( VolatileConditionID.Taunt ) && gpd.Opponent2.VolatileStatuses.Contains( VolatileConditionID.Taunt );
        bool weEncore = !gpd.TheyAreDifferentMonNext && !gpd.Opponent1.VolatileStatuses.Contains( VolatileConditionID.Encore ) && gpd.Opponent2.VolatileStatuses.Contains( VolatileConditionID.Encore );
        bool weTroatChop = !gpd.TheyAreDifferentMonNext && !gpd.Opponent1.VolatileStatuses.Contains( VolatileConditionID.ThroatChop ) && gpd.Opponent2.VolatileStatuses.Contains( VolatileConditionID.ThroatChop );
        bool weHealBlock = !gpd.TheyAreDifferentMonNext && !gpd.Opponent1.VolatileStatuses.Contains( VolatileConditionID.HealBlocked ) && gpd.Opponent2.VolatileStatuses.Contains( VolatileConditionID.HealBlocked );
        bool weDisable = !gpd.TheyAreDifferentMonNext && !gpd.Opponent1.VolatileStatuses.Contains( VolatileConditionID.Disabled ) && gpd.Opponent2.VolatileStatuses.Contains( VolatileConditionID.Disabled );
        bool weFakeOut = gpd.Attacker1.MTR?.Move?.MoveSO.Name == "Fake Out";
        bool weFollowMe = gpd.Attacker1.MTR?.Move?.MoveSO.Name == "Follow Me";
        bool weRagePowder = gpd.Attacker1.MTR?.Move?.MoveSO.Name == "Rage Powder";
        bool weRedirect = weFollowMe || weRagePowder;

        bool weDisrupt = weTaunt || weEncore || weTroatChop || weHealBlock || weDisable || weFakeOut || weRedirect;

        bool weUsedSoundMove = gpd.Attacker1.MTR.Move != null ? gpd.Attacker1.MTR.Move.MoveSO.Flags.Contains( MoveFlags.Sound ) : false;
        bool weUsedHealingMove = gpd.Attacker1.MTR.Move != null ? gpd.Attacker1.MTR.Move.MoveSO.Flags.Contains( MoveFlags.Heal ) : false;
        MoveTarget ourMoveTarget = gpd.Attacker1.MTR.Move != null ? gpd.Attacker1.MTR.Move.MoveSO.MoveTarget : MoveTarget.Enemy;
        bool weUsedSpreadMove = ourMoveTarget == MoveTarget.OpposingSide || ourMoveTarget == MoveTarget.AllAdjacent;

        bool theyTaunt = !gpd.WeAreDifferentMonNext && !gpd.Attacker1.VolatileStatuses.Contains( VolatileConditionID.Taunt ) && gpd.Attacker2.VolatileStatuses.Contains( VolatileConditionID.Taunt );
        bool theyEncore = !gpd.WeAreDifferentMonNext && !gpd.Attacker1.VolatileStatuses.Contains( VolatileConditionID.Encore ) && gpd.Attacker2.VolatileStatuses.Contains( VolatileConditionID.Encore );
        bool theyTroatChop = !gpd.WeAreDifferentMonNext && !gpd.Attacker1.VolatileStatuses.Contains( VolatileConditionID.ThroatChop ) && gpd.Attacker2.VolatileStatuses.Contains( VolatileConditionID.ThroatChop );
        bool theyHealBlock = !gpd.WeAreDifferentMonNext && !gpd.Attacker1.VolatileStatuses.Contains( VolatileConditionID.HealBlocked ) && gpd.Attacker2.VolatileStatuses.Contains( VolatileConditionID.HealBlocked );
        bool theyDisable = !gpd.WeAreDifferentMonNext && !gpd.Attacker1.VolatileStatuses.Contains( VolatileConditionID.Disabled ) && gpd.Attacker2.VolatileStatuses.Contains( VolatileConditionID.Disabled );
        bool theyFakeOut = gpd.Opponent1.MTR?.Move?.MoveSO.Name == "Fake Out";
        bool theyFollowMe = gpd.Opponent1.MTR?.Move?.MoveSO.Name == "Follow Me";
        bool theyRagePowder = gpd.Opponent1.MTR?.Move?.MoveSO.Name == "Rage Powder";
        bool theyRedirect = theyFollowMe || theyRagePowder;

        bool theyDisrupt = theyTaunt || theyEncore || theyTroatChop || theyHealBlock || theyDisable || theyFakeOut || theyRedirect;

        bool theyUsedSoundMove = gpd.Opponent1.MTR?.Move != null ? gpd.Opponent1.MTR.Move.MoveSO.Flags.Contains( MoveFlags.Sound ) : false;
        bool theyUsedHealingMove = gpd.Opponent1.MTR?.Move != null ? gpd.Opponent1.MTR.Move.MoveSO.Flags.Contains( MoveFlags.Heal ) : false;
        MoveTarget theirMoveTarget = gpd.Opponent1.MTR?.Move != null ? gpd.Opponent1.MTR.Move.MoveSO.MoveTarget : MoveTarget.Enemy;
        bool theyUsedSpreadMove = theirMoveTarget == MoveTarget.OpposingSide || theirMoveTarget == MoveTarget.AllAdjacent;

        bool weAreTauntWeak = ourTraits.Contains( RoleTrait.TauntWeak );
        bool weAreEncoreWeak = ourTraits.Contains( RoleTrait.EncoreWeak );
        bool weAreDisableWeak = gpd.Attacker1.VolatileStatuses.Contains( VolatileConditionID.ChoiceLocked );
        bool weAreSilenceWeak = ourTraits.Contains( RoleTrait.SoundMoves ) || ( weUsedSoundMove && !gpd.TOP1.AttackerMovedFirst );

        bool theyAreTauntWeak = theirTraits.Contains( RoleTrait.TauntWeak );
        bool theyAreEncoreWeak = theirTraits.Contains( RoleTrait.EncoreWeak );
        bool theyAreDisableWeak = gpd.Opponent1.VolatileStatuses.Contains( VolatileConditionID.ChoiceLocked );
        bool theyAreSilenceWeak = theirTraits.Contains( RoleTrait.SoundMoves ) || ( theyUsedSoundMove && gpd.TOP1.AttackerMovedFirst );

        bool weHaveRecoveryMove = ourTraits.Contains( RoleTrait.RecoveryMove );
        bool theyHaveRecoveryMove = theirTraits.Contains( RoleTrait.RecoveryMove );

        bool weAreGamePlanTarget = gpd.WeAreWinCon || gpd.WeAreBlocker || gpd.WeAreEnabler;
        bool theyAreGamePlanTarget = gpd.TheyAreWinCon || gpd.TheyAreBlocker || gpd.TheyAreEnabler;

        if( weDisrupt && ( weAreGamePlanTarget || theyAreGamePlanTarget ) )
        {
            score += 5;
            CurrentLog.Add( $"[Disruption] We disrupt and we are part of our game plan: {weAreGamePlanTarget} or they are a game plan target: {theyAreGamePlanTarget}" );

            if( gpd.TheyAreWinCon || gpd.WeAreWinCon )
            {
                score += gpd.WinConValue;
                CurrentLog.Add( $"[Disruption] They are the opponent's Win Condition. Score: {score}" );
            }
            else if( gpd.TheyAreBlocker || gpd.WeAreBlocker )
            {
                score += gpd.BlockerValue;
                CurrentLog.Add( $"[Disruption] They are one of the opponent's Blockers. Score: {score}" );
            }
            else if( gpd.TheyAreEnabler || gpd.WeAreEnabler )
            {
                score += gpd.EnablerValue;
                CurrentLog.Add( $"[Disruption] They are one of the opponent's Enablers. Score: {score}" );
            }

            if( weTaunt && theyAreTauntWeak )
            {
                score += 10;
                CurrentLog.Add( $"[Disruption] We taunt and they are taunt weak. Score: {score}" );

                if( theyHaveRecoveryMove )
                    score += 5;
            }

            if( weEncore && theyAreEncoreWeak )
            {
                score += 10;
                CurrentLog.Add( $"[Disruption] We encore and they are encore weak. Score: {score}" );

                if( theyHaveRecoveryMove )
                    score += 5;
            }

            if( weTroatChop && theyAreSilenceWeak )
            {
                score += 10;
                CurrentLog.Add( $"[Disruption] We silence and they are silence weak. Score: {score}" );
            }

            if( weHealBlock && theyHaveRecoveryMove )
            {
                score += 15;
                CurrentLog.Add( $"[Disruption] We heal block and they have healing moves weak. Score: {score}" );
            }

            if( weDisable )
            {
                score += 5;
                CurrentLog.Add( $"[Disruption] We disable. Score: {score}" );

                if( theyAreDisableWeak )
                {
                    score += 20;
                    CurrentLog.Add( $"[Disruption] And they are choice locked. Score: {score}" );
                }
            }

            if( weFakeOut && !theirTraits.Contains( RoleTrait.FakeOutImmune ) )
            {
                score += 15;

                if( IsDoubleBattle )
                {
                    score += 5;
                }
            }

            if( IsDoubleBattle && weRedirect && !theyUsedSpreadMove )
            {
                if( weRagePowder && !theirTraits.Contains( RoleTrait.PowderImmune ) )
                {
                    score += 15;
                }
                else if( weFollowMe )
                {
                    score += 15;
                }
            }
        }

        if( theyDisrupt && weAreGamePlanTarget )
        {
            score -= 10;
            CurrentLog.Add( $"[Disruption] They disrupt and we are part of our game plan." );

            if( gpd.WeAreWinCon )
            {
                score -= gpd.WinConValue + 10;
                CurrentLog.Add( $"[Disruption] They are the opponent's Win Condition. Score: {score}" );
            }
            else if( gpd.WeAreBlocker )
            {
                score -= gpd.BlockerValue + 7;
                CurrentLog.Add( $"[Disruption] They are one of the opponent's Blockers. Score: {score}" );
            }
            else if( gpd.WeAreEnabler )
            {
                score -= gpd.EnablerValue + 5;
                CurrentLog.Add( $"[Disruption] They are one of the opponent's Enablers. Score: {score}" );
            }

            if( theyTaunt && weAreTauntWeak )
            {
                score -= 10;
                CurrentLog.Add( $"[Disruption] They taunt and we are taunt weak. Score: {score}" );

                if( weHaveRecoveryMove )
                    score -= 5;
            }

            if( theyEncore && weAreEncoreWeak )
            {
                score -= 10;
                CurrentLog.Add( $"[Disruption] They encore and we are encore weak. Score: {score}" );

                if( weHaveRecoveryMove )
                    score -= 5;
            }

            if( theyTroatChop && weAreSilenceWeak )
            {
                score -= 10;
                CurrentLog.Add( $"[Disruption] They silence and we are silence weak. Score: {score}" );
            }

            if( theyHealBlock && weHaveRecoveryMove )
            {
                score -= 15;
                CurrentLog.Add( $"[Disruption] They heal block and we have on healing moves weak. Score: {score}" );
            }

            if( theyDisable )
            {
                score -= 5;
                CurrentLog.Add( $"[Disruption] They disable. Score: {score}" );

                if( weAreDisableWeak )
                {
                    score -= 10;
                    CurrentLog.Add( $"[Disruption] They disable and we are choice locked. Score: {score}" );
                }
            }

            if( theyFakeOut && !ourTraits.Contains( RoleTrait.FakeOutImmune ) )
            {
                score -= 15;
                CurrentLog.Add( $"[Disruption] They used fake out. Score: {score}" );

                if( IsDoubleBattle )
                {
                    score -= 5;
                    CurrentLog.Add( $"[Disruption] And it's a double battle. Score: {score}" );
                }
            }

            if( IsDoubleBattle && theyRedirect && !weUsedSpreadMove )
            {
                if( theyRagePowder && !ourTraits.Contains( RoleTrait.PowderImmune ) )
                {
                    score -= 15;
                    CurrentLog.Add( $"[Disruption] They used rage powder. Score: {score}" );
                }
                else if( theyFollowMe )
                {
                    score -= 15;
                    CurrentLog.Add( $"[Disruption] They used follow me. Score: {score}" );
                }
            }
        }

        return score;
    }

    private int GPScore_PositionProgress( GPAData gpd )
    {
        int score = 0;
        bool weAreGamePlanUnit = gpd.WeAreWinCon || gpd.WeAreBlocker || gpd.WeAreEnabler;

        //--Current match up
        if( !gpd.WeSwitchedThisTurn && weAreGamePlanUnit )
        {
            CurrentLog.Add( $"[Position Progress] We didn't switch this turn and we are a game plan unit." );

            bool weHaveFavorableMU = gpd.TOP1.AttackerPTKO >= PotentialToKO.Risky && ( gpd.TOP1.AttackerMovedFirst || ( gpd.TOP2.AttackerMovedFirst && gpd.TOP1.OpponentPTKO <= PotentialToKO.TwoHKO ) );
            bool weHaveUnfavorableMU = gpd.TOP1.OpponentPTKO >= PotentialToKO.Risky && ( !gpd.TOP1.AttackerMovedFirst || ( !gpd.TOP2.AttackerMovedFirst && gpd.TOP1.AttackerPTKO <= PotentialToKO.TwoHKO ) ) && !weHaveFavorableMU;

            bool winConInPosition = gpd.WeAreWinCon && ( !gpd.TheyAreBlocker || weHaveFavorableMU );
            bool blockerInPosition = gpd.WeAreBlocker && gpd.TheyAreWinCon;
            bool enablerInPosition = gpd.WeAreEnabler && ( gpd.TheyAreBlocker || gpd.TheyAreWinCon || weHaveFavorableMU );
            
            bool favorablePosition = !weHaveUnfavorableMU && ( winConInPosition || blockerInPosition || enablerInPosition );

            bool winConOutOfPosition = gpd.WeAreWinCon && ( gpd.TheyAreBlocker || weHaveUnfavorableMU );
            bool blockerOutOfPosition = gpd.WeAreBlocker && ( gpd.TheyAreEnabler || weHaveUnfavorableMU );
            bool enablerOutOfPosition = gpd.WeAreEnabler && weHaveUnfavorableMU;

            if( favorablePosition )
            {
                score -= 5; //--Flat reduction to not overly reward simply staying in

                if( winConInPosition )
                {
                    score += gpd.WinConValue;
                    CurrentLog.Add( $"[Position Progress] We are a win con and we are in position. Score: {score}" );
                }
                else if( blockerInPosition )
                {
                    score += gpd.BlockerValue;
                    CurrentLog.Add( $"[Position Progress] We are a blocker and we are in position. Score: {score}" );
                }
                else if( enablerInPosition )
                {
                    score += gpd.EnablerValue;
                    CurrentLog.Add( $"[Position Progress] We are an enabler and we are in position. Score: {score}" );
                }
            }
        }
        //--Switch-in match up
        else if( gpd.WeSwitchedThisTurn && weAreGamePlanUnit )
        {
            bool weEnterSafely = gpd.DamageTakenNow <= 0.2f;

            bool weHaveFavorableMUNext = gpd.TOP2.AttackerPTKO >= PotentialToKO.Risky && ( gpd.TOP2.AttackerMovedFirst || gpd.TOP2.OpponentPTKO <= PotentialToKO.TwoHKO );
            bool weHaveUnfavorableMUNext = gpd.TOP2.OpponentPTKO >= PotentialToKO.Risky && ( !gpd.TOP2.AttackerMovedFirst || gpd.TOP2.OpponentPTKO >= PotentialToKO.Risky && gpd.TOP2.AttackerPTKO <= PotentialToKO.TwoHKO );
            
            CurrentLog.Add( $"[Position Progress] This action is a potential switch in." );

            //--We get switch in safely
            if( weEnterSafely )
            {
                if( gpd.WeAreWinCon )
                {
                    score += 15;
                    CurrentLog.Add( $"[Position Progress] We are a win con and we switched in safely. Score: {score}" );
                }
                else if( gpd.WeAreBlocker )
                {
                    score += 10;
                    CurrentLog.Add( $"[Position Progress] We are a blocker and we switched in safely. Score: {score}" );
                }
                else if( gpd.WeAreEnabler )
                {
                    score += 5;
                    CurrentLog.Add( $"[Position Progress] We are an enabler and we switched in safely. Score: {score}" );
                }
            }

            //--switch is game plan unit and has better current spread across opposing team
            var currentUnit = CurrentUnitAdapter;
            int switchFavorableMUs = 0;
            int currentFavorableMUs = 0;

            var theirRemaining = Blackboard.TheirActiveBattleAIUnits.Where( p => p.EndHPR > 0f );

            foreach( var mon in theirRemaining )
            {
                var ee = Projection.EvaluateExchange( CurrentUnitAdapter, mon );
                bool favorable = ee.AttackerPTKOR.PTKO >= PotentialToKO.Risky && ( ee.AttackerMovesFirst || ee.OpponentPTKOR.PTKO <= PotentialToKO.TwoHKO );

                if( favorable )
                    currentFavorableMUs++;
            }

            foreach( var mon in theirRemaining )
            {
                var ee = Projection.EvaluateExchange( gpd.Attacker1, mon );
                bool favorable = ee.AttackerPTKOR.PTKO >= PotentialToKO.Risky && ( ee.AttackerMovesFirst || ee.OpponentPTKOR.PTKO <= PotentialToKO.TwoHKO );

                if( favorable )
                    switchFavorableMUs++;
            }

                score += ( switchFavorableMUs - currentFavorableMUs ) * 5;
                CurrentLog.Add( $"[Position Progress] Game plan switch ({switchFavorableMUs}) favorable MUs - Current game plan unit favorable MUs ({currentFavorableMUs}). Score: {score}" );
            
            //--Position Checks
            bool winConInPosition = gpd.WeAreWinCon && ( !gpd.TheyAreBlocker || weHaveFavorableMUNext );
            bool blockerInPosition = gpd.WeAreBlocker && gpd.TheyAreWinCon;
            bool enablerInPosition = gpd.WeAreEnabler && ( gpd.TheyAreBlocker || gpd.TheyAreWinCon || weHaveFavorableMUNext );
            
            bool favorablePosition = !weHaveUnfavorableMUNext && ( winConInPosition || blockerInPosition || enablerInPosition );

            bool winConOutOfPosition = gpd.WeAreWinCon && ( gpd.TheyAreBlocker || weHaveUnfavorableMUNext );
            bool blockerOutOfPosition = gpd.WeAreBlocker && ( gpd.TheyAreEnabler || weHaveUnfavorableMUNext );
            bool enablerOutOfPosition = gpd.WeAreEnabler && weHaveUnfavorableMUNext;

            if( favorablePosition )
            {
                if( winConInPosition )
                {
                    score += gpd.WinConValue;
                    CurrentLog.Add( $"[Position Progress] We are switching in a win con and we are in position. Score: {score}" );
                }
                else if( blockerInPosition )
                {
                    score += gpd.BlockerValue;
                    CurrentLog.Add( $"[Position Progress] We are switching in a blocker and we are in position. Score: {score}" );
                }
                else if( enablerInPosition )
                {
                    score += gpd.EnablerValue;
                    CurrentLog.Add( $"[Position Progress] We are switching in an enabler and we are in position. Score: {score}" );
                }
            }
            else if( weHaveUnfavorableMUNext )
            {
                score -= 5;
                if( winConOutOfPosition )
                {
                    score -= gpd.WinConValue;
                    CurrentLog.Add( $"[Position Progress] We are switching in a win con and we are out of position. Score: {score}" );
                }
                else if( blockerOutOfPosition )
                {
                    score -= gpd.BlockerValue;
                    CurrentLog.Add( $"[Position Progress] We are switching in a blocker and we are out of position. Score: {score}" );
                }
                else if( enablerOutOfPosition )
                {
                    score -= gpd.EnablerValue;
                    CurrentLog.Add( $"[Position Progress] We are switching in an enabler and we are out of position. Score: {score}" );
                }
            }
        }

        return score;
    }

    private int GPScore_BattlefieldProgress( GPAData gpd )
    {
        int score = 0;

        var weather1 = Blackboard.CurrentFieldSnapshot.Weather;
        var weather2 = gpd.TOP2.Field.Weather;

        var terrain1 = Blackboard.CurrentFieldSnapshot.Terrain;
        var terrain2 = gpd.TOP2.Field.Terrain;

        var fieldConditions1 = Blackboard.CurrentFieldSnapshot.FieldConditions;
        var fieldConditions2 = gpd.TOP2.Field.FieldConditions;

        var ourCourtNow = gpd.Attacker1.CourtLocation == CourtLocation.TopCourt ? Blackboard.CurrentFieldSnapshot.TopCourtConditions : Blackboard.CurrentFieldSnapshot.BottomCourtConditions;
        var theirCourtNow = gpd.Opponent1.CourtLocation == CourtLocation.TopCourt ? Blackboard.CurrentFieldSnapshot.TopCourtConditions : Blackboard.CurrentFieldSnapshot.BottomCourtConditions;

        var ourCourtNext = gpd.Attacker1.CourtLocation == CourtLocation.TopCourt ? gpd.TOP2.Field.TopCourtConditions : gpd.TOP2.Field.BottomCourtConditions;
        var theirCourtNext = gpd.Opponent1.CourtLocation == CourtLocation.TopCourt ? gpd.TOP2.Field.TopCourtConditions : gpd.TOP2.Field.BottomCourtConditions;

        var winconAdapter = GetPokemonAs_Adapter( gpd.GamePlan.OurPrimaryWinCon );

        var ourRemaining = Blackboard.OurTeamAdapters.Values.Where( p => p.EndHPR > 0 ).ToList();
        var theirRemaining = Blackboard.TheirTeamAdapters.Values.Where( p => p.EndHPR > 0 ).ToList();

        //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------
        //--Field Creation Checks---------------------------------------------------------------------------------------------------------------------------------------------------------------------
        //--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------

        //--Tailwind & Trick Room
        bool weSetTailwind = !ourCourtNow.ContainsKey( CourtConditionID.Tailwind ) && ourCourtNext.ContainsKey( CourtConditionID.Tailwind );
        bool weUseTrickRoom = gpd.Action.Type == ActionType.SupportiveStatus && gpd.Action.MovePayload.MoveSO.Name == "Trick Room";
        bool weSetTrickRoom = weUseTrickRoom && !fieldConditions1.ContainsKey( FieldConditionID.TrickRoom ) && fieldConditions2.ContainsKey( FieldConditionID.TrickRoom );
        bool weReverseTrickRoom = weUseTrickRoom && fieldConditions1.ContainsKey( FieldConditionID.TrickRoom ) && !fieldConditions2.ContainsKey( FieldConditionID.TrickRoom );

        //--Weather
        bool weUseSun = ( gpd.Action.Type == ActionType.SupportiveStatus && gpd.Action.MovePayload.MoveSO.Name == "Sunny Day" ) || gpd.Attacker1.Ability == AbilityID.Drought || gpd.Attacker2.Ability == AbilityID.Drought;
        bool weUseRain = ( gpd.Action.Type == ActionType.SupportiveStatus && gpd.Action.MovePayload.MoveSO.Name == "Rain Dance" ) || gpd.Attacker1.Ability == AbilityID.Drizzle || gpd.Attacker2.Ability == AbilityID.Drizzle;
        bool weUseSand = ( gpd.Action.Type == ActionType.SupportiveStatus && gpd.Action.MovePayload.MoveSO.Name == "Sandstorm" ) || gpd.Attacker1.Ability == AbilityID.Sandstream || gpd.Attacker2.Ability == AbilityID.Sandstream;
        bool weUseSnow = ( gpd.Action.Type == ActionType.SupportiveStatus && gpd.Action.MovePayload.MoveSO.Name == "Snowscape" ) || gpd.Attacker1.Ability == AbilityID.SnowWarning || gpd.Attacker2.Ability == AbilityID.SnowWarning;

        bool weSetSun = weUseSun && weather1 != WeatherConditionID.Sun && weather2 == WeatherConditionID.Sun;
        bool weSetRain = weUseRain && weather1 != WeatherConditionID.Rain && weather2 == WeatherConditionID.Rain;
        bool weSetSand = weUseSand && weather1 != WeatherConditionID.Sand && weather2 == WeatherConditionID.Sand;
        bool weSetSnow = weUseSnow && weather1 != WeatherConditionID.Snow && weather2 == WeatherConditionID.Snow;
        bool weSetWeather = weSetSun || weSetRain || weSetSand || weSetSnow;

        //--Terrain
        bool weSetGrassy = terrain1 != TerrainID.Grassy && terrain2 == TerrainID.Grassy;
        bool weSetBlight = terrain1 != TerrainID.Blighted && terrain2 == TerrainID.Blighted;
        bool weSetPsychic = terrain1 != TerrainID.Psychic && terrain2 == TerrainID.Psychic;
        bool weSetElectric = terrain1 != TerrainID.Electric && terrain2 == TerrainID.Electric;
        bool weSetMisty = terrain1 != TerrainID.Misty && terrain2 == TerrainID.Misty;
        bool weSetTerrain = weSetGrassy || weSetBlight || weSetPsychic || weSetElectric || weSetMisty;

        //--Screens
        bool weSetReflect = !ourCourtNow.ContainsKey( CourtConditionID.Reflect ) && ourCourtNext.ContainsKey( CourtConditionID.Reflect );
        bool weSetLightScreen = !ourCourtNow.ContainsKey( CourtConditionID.LightScreen ) && ourCourtNext.ContainsKey( CourtConditionID.LightScreen );
        bool weSetAuroraVeil = !ourCourtNow.ContainsKey( CourtConditionID.AuroraVeil ) && ourCourtNext.ContainsKey( CourtConditionID.AuroraVeil );
        bool weSetScreens = weSetReflect || weSetLightScreen || weSetAuroraVeil;

        //--Entry Hazards
        bool weSpikes = !theirCourtNow.ContainsKey( CourtConditionID.Spikes ) && theirCourtNext.ContainsKey( CourtConditionID.Spikes );
        bool weStealthRock = !theirCourtNow.ContainsKey( CourtConditionID.StealthRock ) && theirCourtNext.ContainsKey( CourtConditionID.StealthRock );
        bool weLeechSeed = !theirCourtNow.ContainsKey( CourtConditionID.LeechSeed ) && theirCourtNext.ContainsKey( CourtConditionID.LeechSeed );
        bool weToxicSpikes = !theirCourtNow.ContainsKey( CourtConditionID.ToxicSpikes ) && theirCourtNext.ContainsKey( CourtConditionID.ToxicSpikes );
        bool weStickyWeb = !theirCourtNow.ContainsKey( CourtConditionID.StickyWeb ) && theirCourtNext.ContainsKey( CourtConditionID.StickyWeb );
        bool weSetHazards = weSpikes || weStealthRock || weLeechSeed || weToxicSpikes || weStickyWeb;

        //--Friend Guard & Helping Hand
        bool weProvideFriendGuard = gpd.Attacker1.Ability == AbilityID.FriendGuard || gpd.Attacker2.Ability == AbilityID.FriendGuard;
        bool weProvideHelpingHand = gpd.Action.Type == ActionType.SupportiveStatus && gpd.Action.MovePayload.MoveSO.Name == "Helping Hand";

        bool winconBenefitsTrickRoom = winconAdapter.EndHPR > 0f && winconAdapter.RoleProfile.PrimaryRole == RoleClass.TrickRoomAbuser || winconAdapter.RoleProfile.SecondaryRoles.Contains( RoleClass.TrickRoomAbuser ) ||
                ( winconAdapter.RoleProfile.PrimaryRole == RoleClass.BulkyAttacker && ( winconAdapter.RoleProfile.Biases.Contains( RoleBias.SlowSpeed ) ||
                winconAdapter.RoleProfile.Biases.Contains( RoleBias.TrickRoomSpeed ) ) );

        bool theyHaveScreensNow = theirCourtNow.ContainsKey( CourtConditionID.Reflect ) || theirCourtNow.ContainsKey( CourtConditionID.LightScreen ) || theirCourtNow.ContainsKey( CourtConditionID.AuroraVeil );
        bool theyHaveScreensNext = theirCourtNext.ContainsKey( CourtConditionID.Reflect ) || theirCourtNext.ContainsKey( CourtConditionID.LightScreen ) || theirCourtNext.ContainsKey( CourtConditionID.AuroraVeil );

        bool theySpiked = ourCourtNow.ContainsKey( CourtConditionID.Spikes );
        bool theyRocks = ourCourtNow.ContainsKey( CourtConditionID.StealthRock );
        bool theySeeded = ourCourtNow.ContainsKey( CourtConditionID.LeechSeed );
        bool theyToxicSpiked = ourCourtNow.ContainsKey( CourtConditionID.ToxicSpikes );
        bool theyStickeyWebbed = ourCourtNow.ContainsKey( CourtConditionID.StickyWeb );
        bool theySetHazardsNow = theySpiked || theyRocks || theySeeded || theyToxicSpiked || theyStickeyWebbed;

        //--Field Creation

        //--Tailwind
        if( weSetTailwind )
        {
            score += 5;

            if( gpd.WeAreEnabler )
                score += gpd.EnablerValue;

            if( Blackboard.OurTeamComposition.Strategies.Contains( TeamStrategy.SpeedControl ) )
                score += 5;

            if( winconAdapter.RoleProfile.Biases.Contains( RoleBias.MiddlingSpeed ) || winconAdapter.RoleProfile.Biases.Contains( RoleBias.AwkwardSpeed ) )
                score += 10;

            // if( IsDoubleBattle && OurAlly == gpd.GamePlan.OurPrimaryWinCon )
                // score += 10;
        }

        //--Trick Room
        if( weSetTrickRoom )
        {
            score += 5;

            if( gpd.WeAreEnabler )
                score += gpd.EnablerValue;

            if( Blackboard.OurTeamComposition.Strategies.Contains( TeamStrategy.TrickRoom ) )
                score += 5;

            if( winconBenefitsTrickRoom )
            {
                score += 10;
            }

            //--if IsDoubleBattle && ( OurAlly == gpd.GamePlan.OurPrimaryWinCon && winconBenefitsTrickRoom || allyBenefitsTrickRoom ) score += 10
        }

        //--Weather
        if( weSetWeather )
        {
            int benefitsSun = 0;
            int benefitsRain = 0;
            int benefitsSand = 0;
            int benefitsSnow = 0;
            
            int teamBeforeWeatherScore = 0;
            int teamAfterWeatherScore = 0;

            bool weatherIsGood = false;

            foreach( var mon in ourRemaining )
            {
                int sunScore = UnitSim.Get_WeatherContextScore( mon.Pokemon, WeatherConditionID.Sun );
                int rainScore = UnitSim.Get_WeatherContextScore( mon.Pokemon, WeatherConditionID.Rain );
                int sandScore = UnitSim.Get_WeatherContextScore( mon.Pokemon, WeatherConditionID.Sand );
                int snowScore = UnitSim.Get_WeatherContextScore( mon.Pokemon, WeatherConditionID.Snow );

                teamBeforeWeatherScore += UnitSim.Get_WeatherContextScore( mon.Pokemon, weather1 );
                teamAfterWeatherScore += UnitSim.Get_WeatherContextScore( mon.Pokemon, weather2 );

                if( sunScore > 0 )
                    benefitsSun++;

                if( rainScore > 0 )
                    benefitsRain++;

                if( sandScore > 0 )
                    benefitsSand++;

                if( snowScore > 0 )
                    benefitsSnow++;
            }

            if( weSetSun && benefitsSun > 0 )
            {
                score += benefitsSun * 3;

                if( Blackboard.OurTeamComposition.Strategies.Contains( TeamStrategy.Sun ) )
                {
                    score += 5;
                }

                weatherIsGood = true;
            }

            if( weSetRain && benefitsRain > 0 )
            {
                score += benefitsRain * 3;

                if( Blackboard.OurTeamComposition.Strategies.Contains( TeamStrategy.Rain ) )
                {
                    score += 5;
                }

                weatherIsGood = true;
            }

            if( weSetSand && benefitsSand > 0 )
            {
                score += benefitsSand * 3;

                if( Blackboard.OurTeamComposition.Strategies.Contains( TeamStrategy.Sand ) )
                {
                    score += 5;
                }

                weatherIsGood = true;
            }

            if( weSetSnow && benefitsSnow > 0 )
            {
                score += benefitsSnow * 3;

                if( Blackboard.OurTeamComposition.Strategies.Contains( TeamStrategy.Snow ) )
                {
                    score += 5;
                }

                weatherIsGood = true;
            }

            if( weatherIsGood )
            {
                if( gpd.WeAreEnabler )
                {
                    score += gpd.EnablerValue;
                }
            }

            int weatherImprovement = teamAfterWeatherScore - teamBeforeWeatherScore;
            if( weatherImprovement > 0 )
            {
                score += weatherImprovement;
            }
        }

        //--Terrain
        if( weSetTerrain )
        {
            int benefitsGrassy = 0;
            int benefitsBlight = 0;
            int benefitsPsychic = 0;
            int benefitsElectric = 0;
            int benefitsMisty = 0;

            int teamBeforeTerrainScore = 0;
            int teamAfterTerrainScore = 0;

            bool terrainIsGood = false;

            foreach( var mon in ourRemaining )
            {
                if( UnitSim.Get_TerrainContextScore( mon.Pokemon, TerrainID.Grassy ) > 0 )
                    benefitsGrassy++;

                if( UnitSim.Get_TerrainContextScore( mon.Pokemon, TerrainID.Blighted ) > 0 )
                    benefitsBlight++;

                if( UnitSim.Get_TerrainContextScore( mon.Pokemon, TerrainID.Psychic ) > 0 )
                    benefitsPsychic++;

                if( UnitSim.Get_TerrainContextScore( mon.Pokemon, TerrainID.Electric ) > 0 )
                    benefitsElectric++;

                if( UnitSim.Get_TerrainContextScore( mon.Pokemon, TerrainID.Misty ) > 0 )
                    benefitsMisty++;

                teamBeforeTerrainScore += UnitSim.Get_TerrainContextScore( mon.Pokemon, terrain1 );
                teamAfterTerrainScore += UnitSim.Get_TerrainContextScore( mon.Pokemon, terrain2 );
            }

            if( weSetGrassy && benefitsGrassy > 0 )
            {
                score += 10;
                terrainIsGood = true;
            }

            if( weSetBlight && benefitsBlight > 0 )
            {
                score += 10;
                terrainIsGood = true;
            }

            if( weSetPsychic && benefitsPsychic > 0 )
            {
                score += 10;
                terrainIsGood = true;
            }

            if( weSetElectric && benefitsElectric > 0 )
            {
                score += 10;
                terrainIsGood = true;
            }

            if( weSetMisty && benefitsMisty > 0 )
            {
                score += 10;
                terrainIsGood = true;
            }

            if( terrainIsGood )
            {
                if( gpd.WeAreEnabler )
                {
                    score += gpd.EnablerValue;
                }

                if( Blackboard.OurTeamComposition.Strategies.Contains( TeamStrategy.TerrainControl ) )
                {
                    score += 5;
                }
            }

            int terrainImprovement = teamAfterTerrainScore - teamBeforeTerrainScore;
            if( terrainImprovement > 0 )
            {
                score += terrainImprovement;
            }
        }

        //--Screens
        if( weSetScreens )
        {
            score += 10;

            if( gpd.WeAreEnabler )
                score += gpd.EnablerValue;

            if( Blackboard.OurTeamComposition.Strategies.Contains( TeamStrategy.ScreenSupport ) )
                score += 5;
        }

        if( weSetHazards )
        {
            score += 5;

            if( gpd.WeAreBlocker )
            {
                score += gpd.BlockerValue;
            }
            else if( gpd.WeAreEnabler )
            {
                score += gpd.EnablerValue;
            }

            if( Blackboard.OurTeamComposition.Strategies.Contains( TeamStrategy.HazardPressure ) )
            {
                score += 5;
            }
        }

        //--Friend Guard
        if( weProvideFriendGuard && IsDoubleBattle )
        {
            score += 10;

            if( gpd.WeAreEnabler )
                score += gpd.EnablerValue;
        }

        //--Helping Hand
        if( weProvideHelpingHand && IsDoubleBattle )
        {
            // if ourally is using an attack score += 15

            if( gpd.WeAreEnabler )
                score += gpd.EnablerValue;
        }

        //--Field Denial
        //--Match Tailwind
        if( weSetTailwind && ( theirCourtNow.ContainsKey( CourtConditionID.Tailwind ) || theirCourtNext.ContainsKey( CourtConditionID.Tailwind ) ) )
        {
            score += 10;

            if( theirCourtNow.ContainsKey( CourtConditionID.Tailwind ) && !theirCourtNext.ContainsKey( CourtConditionID.Tailwind ) )
                score += 10;
        }

        //--Reverse Trick Room
        if( weReverseTrickRoom && !winconBenefitsTrickRoom ) //--This is a simple temporary block, we will later rebuild Get_TrickRoomContext() to use role profile information and make this operate similar to weather and terrain
        {
            score += 10;
        }

        //--Remove Weather
        if( weSetWeather )
        {
            int theirSun = 0;
            int theirRain = 0;
            int theirSand = 0;
            int theirSnow = 0;

            int theirTeamBeforeWeatherScore = 0;
            int theirTeamAfterWeatherScore = 0;

            bool isSun = weather1 == WeatherConditionID.Sun;
            bool isRain = weather1 == WeatherConditionID.Rain;
            bool isSand = weather1 == WeatherConditionID.Sand;
            bool isSnow = weather1 == WeatherConditionID.Snow;

            foreach( var theirMon in theirRemaining )
            {
                int sunScore = UnitSim.Get_WeatherContextScore( theirMon.Pokemon, WeatherConditionID.Sun );
                int rainScore = UnitSim.Get_WeatherContextScore( theirMon.Pokemon, WeatherConditionID.Rain );
                int sandScore = UnitSim.Get_WeatherContextScore( theirMon.Pokemon, WeatherConditionID.Sand );
                int snowScore = UnitSim.Get_WeatherContextScore( theirMon.Pokemon, WeatherConditionID.Snow );

                theirTeamBeforeWeatherScore += UnitSim.Get_WeatherContextScore( theirMon.Pokemon, weather1 );
                theirTeamAfterWeatherScore += UnitSim.Get_WeatherContextScore( theirMon.Pokemon, weather2 );

                if( sunScore > 0 )
                    theirSun++;

                if( rainScore > 0 )
                    theirRain++;

                if( sandScore > 0 )
                    theirSand++;

                if( snowScore > 0 )
                    theirSnow++;
            }

            //--We set a weather they don't benefit from
            if( weSetSun && theirSun == 0 )
            {
                score += 5;
            }

            if( weSetRain && theirRain == 0 )
            {
                score += 5;
            }

            if( weSetSand && theirSand == 0 )
            {
                score += 5;
            }

            if( weSetSnow && theirSnow == 0 )
            {
                score += 5;
            }

            //--We change a weather they do benefit from
            if( !weSetSun && weSetWeather && isSun && theirSun > 0 )
            {
                score += 10;
            }

            if( !weSetRain && weSetWeather && isRain && theirRain > 0 )
            {
                score += 10;
            }

            if( !weSetSand && weSetWeather && isSand && theirSand > 0 )
            {
                score += 10;
            }

            if( !weSetSnow && weSetWeather && isSnow && theirSnow > 0 )
            {
                score += 10;
            }

            int weatherDifference = theirTeamBeforeWeatherScore - theirTeamAfterWeatherScore;
            score += weatherDifference;
        }

        //--Replace Terrain
        if( weSetTerrain )
        {
            int theirGrassy = 0;
            int theirBlight = 0;
            int theirPsychic = 0;
            int theirElectric = 0;
            int theirMisty = 0;

            int theirTeamBeforeTerrainScore = 0;
            int theirTeamAfterTerrainScore = 0;

            bool isGrassy = terrain1 == TerrainID.Grassy;
            bool isBlight = terrain1 == TerrainID.Blighted;
            bool isPsychic = terrain1 == TerrainID.Psychic;
            bool isElectric = terrain1 == TerrainID.Electric;
            bool isMisty = terrain1 == TerrainID.Misty;

            foreach( var theirMon in theirRemaining )
            {
                int grassyScore = UnitSim.Get_TerrainContextScore( theirMon.Pokemon, TerrainID.Grassy );
                int blightScore = UnitSim.Get_TerrainContextScore( theirMon.Pokemon, TerrainID.Blighted );
                int psychicScore = UnitSim.Get_TerrainContextScore( theirMon.Pokemon, TerrainID.Psychic );
                int electricScore = UnitSim.Get_TerrainContextScore( theirMon.Pokemon, TerrainID.Electric );
                int mistyScore = UnitSim.Get_TerrainContextScore( theirMon.Pokemon, TerrainID.Misty );

                theirTeamBeforeTerrainScore += UnitSim.Get_TerrainContextScore( theirMon.Pokemon, terrain1 );
                theirTeamAfterTerrainScore += UnitSim.Get_TerrainContextScore( theirMon.Pokemon, terrain2 );

                if( grassyScore > 0 )
                    theirGrassy++;

                if( blightScore > 0 )
                    theirBlight++;

                if( psychicScore > 0 )
                    theirPsychic++;

                if( electricScore > 0 )
                    theirElectric++;

                if( mistyScore > 0 )
                    theirMisty++;
            }

            //--We set a terrain they don't benefit from
            if( weSetGrassy && theirGrassy == 0 )
            {
                score += 5;
            }

            if( weSetBlight && theirBlight == 0 )
            {
                score += 5;
            }

            if( weSetPsychic && theirPsychic == 0 )
            {
                score += 5;
            }

            if( weSetElectric && theirElectric == 0 )
            {
                score += 5;
            }

            if( weSetMisty && theirMisty == 0 )
            {
                score += 5;
            }

            //--We change a terrain they were benefitting from
            bool weChange = false;
            if( !weSetGrassy && weSetTerrain && isGrassy && theirGrassy > 0 )
            {
                score += 10;
                weChange = true;
            }

            if( !weSetBlight && weSetTerrain && isBlight && theirBlight > 0 )
            {
                score += 10;
                weChange = true;
            }

            if( !weSetPsychic && weSetTerrain && isPsychic && theirPsychic > 0 )
            {
                score += 10;
                weChange = true;
            }

            if( !weSetElectric && weSetTerrain && isElectric && theirElectric > 0 )
            {
                score += 10;
                weChange = true;
            }

            if( !weSetMisty && weSetTerrain && isMisty && theirMisty > 0 )
            {
                score += 10;
                weChange = true;
            }

            if( weChange && Blackboard.TheirTeamComposition.Strategies.Contains( TeamStrategy.TerrainControl ) )
            {
                score += 5;
            }

            int terrainDifference = theirTeamBeforeTerrainScore - theirTeamAfterTerrainScore;
            score += terrainDifference;
        }

        //--Remove Screens
        if( theyHaveScreensNow )
        {
            if( weSetScreens ) //--Small reward for matching them
            {
                score += 5;
            }

            if( !theyHaveScreensNext )
            {
                score += 15;
            }
        }

        //--Clear Hazards
        if( theySetHazardsNow )
        {
            bool theySpikedNext = ourCourtNext.ContainsKey( CourtConditionID.Spikes );
            bool theyRocksNext = ourCourtNext.ContainsKey( CourtConditionID.StealthRock );
            bool theySeededNext = ourCourtNext.ContainsKey( CourtConditionID.LeechSeed );
            bool theyToxicSpikedNext = ourCourtNext.ContainsKey( CourtConditionID.ToxicSpikes );
            bool theyStickeyWebbedNext = ourCourtNext.ContainsKey( CourtConditionID.StickyWeb );
            bool theySetHazardsNext = theySpikedNext || theyRocksNext || theySeededNext || theyToxicSpikedNext || theyStickeyWebbedNext;

            if( !theySetHazardsNext )
            {
                score += 10;

                if( gpd.WeAreBlocker )
                {
                    score += gpd.BlockerValue;
                }
                else if( gpd.WeAreEnabler )
                {
                    score += gpd.EnablerValue;
                }

                if( Blackboard.OurTeamComposition.Strategies.Contains( TeamStrategy.HazardPressure ) )
                {
                    score += 5;
                }
            }
        }

        //--Strategic Pressure
        var theirWinConAdapter = GetPokemonAs_Adapter( gpd.GamePlan.TheirPrimaryWinCon );
        
        //--Trick Room against WinCon
        if( weSetTrickRoom )
        {
            if( theirWinConAdapter.RoleProfile.Biases.Contains( RoleBias.MiddlingSpeed ) || theirWinConAdapter.RoleProfile.Biases.Contains( RoleBias.FastSpeed ) )
            {
                score += 10;

                if( winconBenefitsTrickRoom )
                {
                    score += 5;
                }
            }
        }

        //--Weather against WinCon
        if( weSetWeather )
        {
            int theirWinConWeatherBenefitScore = UnitSim.Get_WeatherContextScore( theirWinConAdapter.Pokemon, weather2 );
            score -= theirWinConWeatherBenefitScore;
        }

        //--Terrain against WinCon
        if( weSetTerrain )
        {
            int theirWinConTerrainBenefitScore = UnitSim.Get_TerrainContextScore( theirWinConAdapter.Pokemon, terrain2 );
            score -= theirWinConTerrainBenefitScore;
        }

        //--Hazards against WinCon
        if( weSetHazards )
        {
            int rocksEffectiveness = (int)TypeChart.GetEffectiveness( PokemonType.Rock, theirWinConAdapter.Type.One ) * (int)TypeChart.GetEffectiveness( PokemonType.Rock, theirWinConAdapter.Type.Two );
            bool theyAreRocksWeak = rocksEffectiveness > 1f;
            if( weStealthRock && theyAreRocksWeak )
            {
                score += rocksEffectiveness * 3;
            }

            if( weToxicSpikes && theirWinConAdapter.RoleProfile.Traits.Contains( RoleTrait.ToxicWeak ) )
            {
                score += 15;
            }

            if( weStickyWeb && theirWinConAdapter.RoleProfile.Traits.Contains( RoleTrait.ParalysisWeak ) ) //--this simply means they don't want to be slowed down
            {
                score += 10;
            }
        }

        //--Ally Synergy
        //--Enabler -> WinCon support
        //--Blocker -> WinCon support
        //--Teamwide battlefield support

        return score;
    }

    public int GetUnitStatValue( IBattleAIUnit pokemon, Stat stat )
    {
        return stat switch
        {
            Stat.HP => pokemon.HP,
            Stat.Attack => pokemon.Attack,
            Stat.Defense => pokemon.Defense,
            Stat.SpAttack => pokemon.SpAttack,
            Stat.SpDefense => pokemon.SpDefense,
            Stat.Speed => pokemon.Speed,
            _ => 100
        };
    }

    public int GetUnitInferredStat( Pokemon pokemon, Stat stat )
    {
        // Debug.Log( $"[AI Scoring][Get Walling Score] Getting {pokemon.NickName}'s inferred {stat}" );
        float statValue = GetCalculatedStat( pokemon, stat );
        // Debug.Log( $"[AI Scoring][Get Walling Score] {pokemon.NickName}'s base {stat} value is: {statValue}" );

        int stage = pokemon.StatStages[stat];
        var stageModifier = new float[] { 1f, 1.5f, 2f, 2.5f, 3f, 3.5f, 4f };
        float directModifier = pokemon.DirectStatModifiers[stat].Values.Aggregate( 1.0f, ( acc, dsm ) => acc * dsm );

        if( stage >= 0 )
            statValue *= stageModifier[stage];
        else
            statValue /= stageModifier[-stage];

        //--Apply Direct Stat Change (Burn, Paralysis, Ruin Ability, Weather stat change, etc.)
        statValue *= directModifier;

        int final = Mathf.FloorToInt( statValue );

        // Debug.Log( $"[AI Scoring][Get Walling Score] {pokemon.NickName}'s Final Inferred {stat} value is: {final}" );

        return final;
    }

    //--This function does stat stage and direct modifier calcluation on stats. this is the same as the GetStat() function in the Pokemon class.
    //--Stat property calls from Pokemon return GetStat(). We should do essentially the same here by creating a snapshot of all active pokemon via the now static Adapter dictionaries.
    //--This means that each turn, all pokemon will get their stats changed to "inferred stats" with stat stage and direct modifiers calculated. luckily, neither of these things are available
    //--for benched pokemon, which means they should, theoretically, never have oddly calculated stats. the only time a benched pokemon's stats should be different is when we want to speed-check
    //--a benched pokemon for candidate selection - we should know its effective speed if it were on the field, not what its speed is on the bench. for that, we will use GetContextualSpeed().
    //--Great plan, let's see how much we break. --05/06/26
    public int GetUnitInferredStat( IBattleAIUnit pokemon, Stat stat )
    {
        // Debug.Log( $"[AI Scoring][Get Walling Score] Getting {pokemon.Name}'s inferred {stat}" );
        float statValue = GetCalculatedStat( pokemon, stat );

        int stage = pokemon.StatStages[stat];
        var stageModifier = new float[] { 1f, 1.5f, 2f, 2.5f, 3f, 3.5f, 4f };
        float directModifier = pokemon.DirectStatModifiers[stat].Values.Aggregate( 1.0f, ( acc, dsm ) => acc * dsm );

        stage = Mathf.Clamp( stage, -6, 6 );

        if( stage >= 0 )
            statValue *= stageModifier[stage];
        else
            statValue /= stageModifier[-stage];

        //--Apply Direct Stat Change (Burn, Paralysis, Ruin Ability, Weather stat change, etc.)
        statValue *= directModifier;

        int final = Mathf.FloorToInt( statValue );

        // Debug.Log( $"[AI Scoring][Get Walling Score] {pokemon.Name}'s base {stat} value is: {statValue} with a stage of {stage} and a direct modifier total of {directModifier}" );
        // Debug.Log( $"[AI Scoring][Get Walling Score] {pokemon.Name}'s Final Inferred {stat} value is: {final}" );

        return final;
    }

    public int GetUnitContextualSpeed( Pokemon pokemon )
    {
        int speed = GetUnitInferredStat( pokemon, Stat.Speed );
        var weather = BattleSystem.Field.Weather;

        if( weather != null )
        {
            if( weather.ID == WeatherConditionID.Rain && pokemon.AbilityID == AbilityID.SwiftSwim && !pokemon.DirectStatModifiers[Stat.Speed].ContainsKey( DirectModifierCause.WeatherSPE ) )
                speed *= 2;

            if( weather.ID == WeatherConditionID.Sun && pokemon.AbilityID == AbilityID.Chlorophyll && !pokemon.DirectStatModifiers[Stat.Speed].ContainsKey( DirectModifierCause.WeatherSPE ) )
                speed *= 2;

            if( weather.ID == WeatherConditionID.Sand && pokemon.AbilityID == AbilityID.SandRush && !pokemon.DirectStatModifiers[Stat.Speed].ContainsKey( DirectModifierCause.WeatherSPE ) )
                speed *= 2;

            if( weather.ID == WeatherConditionID.Snow && pokemon.AbilityID == AbilityID.SlushRush && !pokemon.DirectStatModifiers[Stat.Speed].ContainsKey( DirectModifierCause.WeatherSPE ) )
                speed *= 2;
        }

        return speed;
    }

    public int GetUnitContextualSpeed( IBattleAIUnit pokemon )
    {
        int speed = pokemon.Speed;
        var weather = BattleSystem.Field.Weather;
        var courtConditions = BattleSystem.Field.ActiveCourts[pokemon.CourtLocation].Conditions;

        //--This function no longer serves active pokemon. Active pokemon receive direct modifiers to their speed when they have a weather speed ability.
        //--This function is now used to contextually check incoming switch candidates.
        var activeAllies = GetActiveAllyUnits_AsBattleAIUnits( pokemon.Pokemon );
        for( int i = 0; i < activeAllies.Count; i++ )
        {
            var ally = activeAllies[i];
            if( ally.Pokemon == pokemon.Pokemon )
                return speed;
        }

        if( weather != null )
        {
            if( weather.ID == WeatherConditionID.Rain && pokemon.Ability == AbilityID.SwiftSwim && !pokemon.DirectStatModifiers[Stat.Speed].ContainsKey( DirectModifierCause.WeatherSPE ) )
                speed *= 2;

            if( weather.ID == WeatherConditionID.Sun && pokemon.Ability == AbilityID.Chlorophyll && !pokemon.DirectStatModifiers[Stat.Speed].ContainsKey( DirectModifierCause.WeatherSPE ) )
                speed *= 2;

            if( weather.ID == WeatherConditionID.Sand && pokemon.Ability == AbilityID.SandRush && !pokemon.DirectStatModifiers[Stat.Speed].ContainsKey( DirectModifierCause.WeatherSPE ) )
                speed *= 2;

            if( weather.ID == WeatherConditionID.Snow && pokemon.Ability == AbilityID.SlushRush && !pokemon.DirectStatModifiers[Stat.Speed].ContainsKey( DirectModifierCause.WeatherSPE ) )
                speed *= 2;
        }
        
        if( courtConditions.ContainsKey( CourtConditionID.Tailwind ) )
        {
            speed *= 2;
        }

        return speed;
    }

    public int GetBaseStat( Pokemon pokemon, Stat stat )
    {
        return stat switch
        {
            Stat.HP         => pokemon.PokeSO.MaxHP,
            Stat.Attack     => pokemon.PokeSO.Attack,
            Stat.Defense    => pokemon.PokeSO.Defense,
            Stat.SpAttack   => pokemon.PokeSO.SpAttack,
            Stat.SpDefense  => pokemon.PokeSO.SpDefense,
            Stat.Speed      => pokemon.PokeSO.Speed,
            _ => 0
        };
    }

    public int GetBaseStat( IBattleAIUnit unit, Stat stat )
    {
        var pokemon = unit.Pokemon.PokeSO;

        return stat switch
        {
            Stat.HP         => pokemon.MaxHP,
            Stat.Attack     => pokemon.Attack,
            Stat.Defense    => pokemon.Defense,
            Stat.SpAttack   => pokemon.SpAttack,
            Stat.SpDefense  => pokemon.SpDefense,
            Stat.Speed      => pokemon.Speed,
            _ => 0
        };
    }

    public int GetCalculatedStat( IBattleAIUnit pokemon, Stat stat, bool useStatSpread = true )
    {
        int baseStat = GetBaseStat( pokemon, stat );
        int level = pokemon.Level;
        int iv = 31;
        int ev = 0;
        int calculatedStat;
        var mon = pokemon.Pokemon;
        NatureID nature = NatureID.Neutral;

        if( useStatSpread )
        {
            if( pokemon.StatSpread.Spread.TryGetValue( stat, out var value ) )
                ev = CalcEVs( value );

            nature = pokemon.StatSpread.Nature;
        }

        if( stat == Stat.Accuracy || stat == Stat.CritRatio || stat == Stat.Evasion ) //--These should probably be moved to their own enum tbh. It's just much safer.
        {
            Debug.LogError( $"Passed non stat-stat somehow!" );
            return 100;
        }

        if( stat == Stat.HP )
        {
            calculatedStat = Mathf.FloorToInt( ( ( 2 * baseStat + iv + ev  ) * level / 100f + level ) + 10 );
        }
        else
        {
            calculatedStat = Mathf.FloorToInt( ( ( ( 2 * baseStat + iv + ev ) * level / 100f ) + 5 ) * GetNatureModifier( mon, nature, stat ) );
        }

        return calculatedStat;
    }

    public int GetCalculatedStat( Pokemon pokemon, Stat stat, bool useStatSpread = true )
    {
        int baseStat = GetBaseStat( pokemon, stat );
        int level = pokemon.Level;
        int iv = 31;
        int ev = 0;
        int calculatedStat;
        var mon = pokemon;

        NatureID nature = NatureID.Neutral;

        if( useStatSpread )
        {
            var adapter = GetPokemonAs_Adapter( pokemon );
            
            if( adapter.StatSpread.Spread.TryGetValue( stat, out var value ) )
                ev = CalcEVs( value );

            nature = adapter.StatSpread.Nature;
        }

        if( stat == Stat.Accuracy || stat == Stat.CritRatio || stat == Stat.Evasion ) //--These should probably be moved to their own enum tbh. It's just much safer.
        {
            Debug.LogError( $"Passed non stat-stat {stat} somehow!" );
            return 100;
        }

        if( stat == Stat.HP )
        {
            calculatedStat = Mathf.FloorToInt( ( ( 2 * baseStat + iv + ev  ) * level / 100f + level ) + 10 );
        }
        else
        {
            calculatedStat = Mathf.FloorToInt( ( ( ( 2 * baseStat + iv + ev ) * level / 100f ) + 5 ) * GetNatureModifier( mon, nature, stat ) );
        }

        return calculatedStat;
    }

    private int CalcEVs( int statEVs )
    {
        int ev = statEVs / 4;
        return Mathf.Max( 0, ev );
    }

    private float GetNatureModifier( Pokemon pokemon, NatureID natureID, Stat stat )
    {
        var nature = pokemon.Natures[natureID];

        if( stat == nature.PositiveStat )
            return 1.1f;
        else if( stat == nature.NegativeStat )
            return 0.9f;
        else
            return 1f;
    }

    public int Attack_TempoModifier( TempoStateResult tempo )
    {
        return tempo.TempoState switch
        {
            TempoState.WinningHard  => +45,
            TempoState.Winning      => +25,
            TempoState.Neutral      => 0,
            TempoState.Losing       => -20,
            TempoState.LosingHard   => -40,
            _ => 0
        };
    }

    public int DefensiveSwitch_TempoModifier( TempoStateResult tempo )
    {
        return tempo.TempoState switch
        {
            TempoState.WinningHard  => -45,
            TempoState.Winning      => -25,
            TempoState.Neutral      => 0,
            TempoState.Losing       => +10,
            TempoState.LosingHard   => +25,
            _ => 0
        };
    }

    public int OffensiveSwitch_TempoModifier( TempoStateResult tempo )
    {
        return tempo.TempoState switch
        {
            TempoState.WinningHard  => -30,
            TempoState.Winning      => -15,
            TempoState.Neutral      => +0,
            TempoState.Losing       => -15,
            TempoState.LosingHard   => -35,
            _ => 0
        };
    }

    public int Setup_TempoModifier( TempoStateResult tempo )
    {
        return tempo.TempoState switch
        {
            TempoState.WinningHard  => -35,
            TempoState.Winning      => -15,
            TempoState.Neutral      => +0,
            TempoState.Losing       => +20,
            TempoState.LosingHard   => +10,
            _ => 0
        };
    }

    public ThreatResult GetThreat_ImmediateDamage( List<IBattleAIUnit> opponents, IBattleAIUnit ourPokemon )
    {
        int highestThreat = int.MinValue;
        IBattleAIUnit highestUnit = null;

        foreach( var threat in opponents )
        {
            int threatScore = 100;
            float moveThreat = float.MinValue;

            // Debug.Log( $"[AI Scoring][Incoming Immediate Damage Check] Starting threat check on {threat.Pokemon.NickName}. Starting Score: {threatScore}" );

            //--Offensive Pressure
            int atk = threat.Attack;
            int spatk = threat.SpAttack;

            float offensivePressure;

            if( atk > spatk )
                offensivePressure = atk;
            else
                offensivePressure = spatk;

            // Debug.Log( $"[AI Scoring][Incoming Immediate Damage Check] {threat.Pokemon.NickName}'s Offensive Pressure is: {offensivePressure}" );
            
            if( offensivePressure >= 150f )             threatScore += 40;
            else if( offensivePressure >= 125f )        threatScore += 25;
            else if( offensivePressure >= 100f )        threatScore += 10;
            else if( offensivePressure >= 80f )         threatScore += 0;
            else if( offensivePressure >= 65f )         threatScore -= 10;
            else if( offensivePressure >= 50f )         threatScore -= 25;
            else if( offensivePressure < 50f )          threatScore -= 40;

            // Debug.Log( $"[AI Scoring][Incoming Immediate Damage Check] {threat.Pokemon.NickName}'s Offensive Pressure checked. Score: {threatScore}" );

            //--Move Threat
            foreach( var move in threat.ActiveMoves )
            {
                if( move.MoveSO.Power <= 0 || move.MoveSO.MoveCategory == MoveCategory.Status )
                    continue;

                if( threat.VolatileStatuses.Contains( VolatileConditionID.ChoiceLocked ) )
                {
                    var unit = GetBattleUnit( threat.Pokemon );
                    if( unit != null && move != unit.LastUsedMove )
                        continue;
                }

                var field = BattleSystem.Field;

                float effectiveness     = TypeChart.GetEffectiveness( move.MoveType, ourPokemon.Type.One ) * TypeChart.GetEffectiveness( move.MoveType, ourPokemon.Type.Two );
                float stab              = UnitSim.CheckTypes( move.MoveType, threat ) ? 1.5f : 1f;
                float weather           = 1f;
                float terrain           = 1f;
                float item              = 1f;

                if( field.Weather != null )
                {
                    if( UnitSim.WeatherDMGModifiers.TryGetValue( field.Weather.ID, out var mod ) )
                        weather = mod( move );
                }

                if( field.Terrain != null )
                {
                    if( UnitSim.TerrainDMGModifiers.TryGetValue( field.Terrain.ID, out var mod ) )
                        terrain = mod( move );
                }

                if( ourPokemon.Item != ItemBattleEffectID.None )
                {
                    if( UnitSim.ItemDMGModifiers.TryGetValue( ourPokemon.Item, out var mod ) )
                        item = mod( ourPokemon, threat, move );
                }

                // Debug.Log( $"[AI Scoring][Incoming Immediate Damage Check] Score-ing {threat.Pokemon.NickName}'s move {move.MoveSO.Name}. Effectiveness Modifier: {effectiveness}, STAB Modifier: {stab}, Weather Modifier: {weather}" );

                float currentMoveThreat = effectiveness * stab * weather * terrain * item;
                moveThreat = Mathf.Max( moveThreat, currentMoveThreat );

                // Debug.Log( $"[AI Scoring][Incoming Immediate Damage Check] {threat.Pokemon.NickName}'s move {move.MoveSO.Name} checked. Move's Score: {moveThreat}" );
            }

                 if( moveThreat >= 9f )             threatScore += 90; //--Upper bounds, this move is 4x effective, has STAB, and benefits from weather.
            else if( moveThreat >= 6f )             threatScore += 60; //--This move is 4x effective, and either has STAB OR benefits from weather.
            else if( moveThreat >= 4f )             threatScore += 40; //--This move is 4x effective, or has some combination of 2x effective, stab, and weather.
            else if( moveThreat >= 3 )              threatScore += 30; //--This move is 3x effective. It is likely a 2x effective move with stab.
            else if( moveThreat >= 2f )             threatScore += 20;
            else if( moveThreat >= 1.5f )           threatScore += 15;
            else if( moveThreat >= 1f )             threatScore += 0;
            else if( moveThreat >= 0.5f )           threatScore -= 15;
            else if( moveThreat >= 0.25f )          threatScore -= 25;
            else if( moveThreat == 0f )             threatScore = 0;

            // Debug.Log( $"[AI Scoring][Incoming Immediate Damage Check] {threat.Pokemon.NickName}'s Moves have all been checked. Score: {threatScore}" );
            var ourSpeed = GetUnitContextualSpeed( ourPokemon );
            var threatSpeed = GetUnitContextualSpeed( threat );
            //--Higher speed means the target is more threatening
            if( threatSpeed > ourSpeed )
                threatScore += 20;
            else if( threatSpeed < ourSpeed )
                threatScore -= 20;

            // Debug.Log( $"[AI Scoring][Incoming Immediate Damage Check] {threat.Pokemon.NickName}'s Speed comparison checked. Score: {threatScore}" );

            //--Current HP Ratio. Lower HP means we're more threatened
            float hpRatio = ourPokemon.BeginningHPR; //Get_HPRatio( ourPokemon );

            // Debug.Log( $"[AI Scoring][Incoming Immediate Damage Check] {threat.Pokemon.NickName}'s Current HP Ratio is: {hpRatio}" );

            if( hpRatio < 0.25f )           threatScore += 30;
            else if( hpRatio < 0.5f )       threatScore += 15;
            else if( hpRatio < 0.75f )      threatScore += 5;

            // Debug.Log( $"[AI Scoring][Incoming Immediate Damage Check] {threat.Pokemon.NickName}'s Current HP Ratio checked. Score: {threatScore}" );

            threatScore = Mathf.Clamp( threatScore, 0, 300 );

            if( threatScore > highestThreat )
            {
                highestThreat = threatScore;
                highestUnit = threat;
            }

            // Debug.Log( $"[AI Scoring][Incoming Immediate Damage Check] The current most threatening Pokemon is: {highestUnit.Pokemon.NickName}, with a Score of: {highestThreat}" );

        }

        // Debug.Log( $"[AI Scoring][Incoming Immediate Damage Check] The most threatening Pokemon is: {highestUnit.Pokemon.NickName}, with a Score of: {highestThreat}" );

        return new(){ Score = highestThreat, Unit = highestUnit };
    }

    public MoveThreatResult GetMove_StrongestAttack( IBattleAIUnit attacker, IBattleAIUnit target, SimulatedField field = null )
    {
        MoveThreatResult bestMTR = new();
        EstimatedDamageResult bestEDR = new();
        PotentialToKO bestPTKO = default;

        field ??= Blackboard.CurrentFieldSnapshot;

        float bestDamage = float.MinValue;

        foreach( var move in attacker.ActiveMoves )
        {
            // float damage = Projection.Get_EstimatedDamageResult( attacker, target, );

            //--Move type effectiveness
            float effectiveness = UnitSim.Get_MoveEffectiveness( target, move );

            //--If there a type immunity, skip this move
            if( effectiveness == 0f )
                continue;

            var ally = GetActiveAllyAs_Adapter( attacker.Pokemon );
            var targetAlly = GetActiveAllyAs_Adapter( target.Pokemon );

            List<IBattleAIUnit> targets = new();

            int targetCount = 1;
            if( move.MoveSO.MoveTarget == MoveTarget.OpposingSide && targetAlly != null )
            {
                targetCount = 2;
                targets.Add( targetAlly );
            }

            if( move.MoveSO.MoveTarget == MoveTarget.AllAdjacent )
            {
                if( ally != null )
                {
                    targetCount++;
                    targets.Add( ally );
                }

                if( targetAlly != null )
                {
                    targetCount++;
                    targets.Add( targetAlly );
                }
            }

            float modifier                  = effectiveness * UnitSim.Get_MoveModifier( attacker, target, move );
            MoveThreatResult mtr            = new(){ ActionType = ActionType.Attack, Score = 0, Modifier = modifier, Move = move, TargetCount = targetCount, Targets = targets.ToList(), CurrentActor = attacker, Type = ActionResultType.Move };
            var edr                         = Projection.Get_EstimatedDamageResult( attacker, target, mtr );

            float damage = edr.DamageEstimate;
            if( damage > bestDamage )
            {
                bestDamage = damage;
                bestMTR = mtr;
                bestEDR = edr;
                bestPTKO = Projection.GetPTKO_FromDamageEstimate( edr, target );
            }
        }

        bestMTR.EstimatedDamage = bestDamage;
        bestMTR.EDR = bestEDR;
        bestMTR.PTKO = bestPTKO;
        
        return bestMTR;
    }

    public IBattleAIUnit GetSwitch_CurrentPressure( List<IBattleAIUnit> opponents, List<IBattleAIUnit> bench = null, SimulatedField field = null )
    {
        IBattleAIUnit bestRevenge = null;
        field ??= Blackboard.CurrentFieldSnapshot;
        float bestDamage = float.MinValue;
        bool thresholdActive = false;

        var activeUnits = GetActiveOpposingUnits_AsBattleAIUnits( opponents[0].Pokemon );
        var ourUnits = GetOpposingTeamAs_IBattleAIUnit( opponents[0].Pokemon );
        bench ??= ourUnits.Where( p => !activeUnits.Any( u => u.Pokemon == p.Pokemon ) && p.Pokemon.CurrentHP > 0 ).ToList();

        foreach( var mon in bench )
        {
            float threshold = thresholdActive ? bestDamage * 0.05f : 0f;

            var mtr1 = GetMove_StrongestAttack( mon, opponents[0] );
            var mtr2 = opponents.Count > 1 ? GetMove_StrongestAttack( mon, opponents[1] ) : null;

            float ed1 = mtr1.EstimatedDamage;
            float ed2 = mtr2 != null ? mtr2.EstimatedDamage : 0f;

            float damage = ( ed1 + ed2 ) / opponents.Count;

            bool ko1 = opponents[0].BeginningHPR - ed1 <= 0f;
            bool ko2 = opponents.Count > 1 && opponents[1].BeginningHPR - ed2 <= 0f;
            bool ko1Priority = ko1 && mtr1.Move.Priority > MovePriority.Zero;
            bool ko2Priority = ko2 && mtr2 != null && mtr2.Move.Priority > MovePriority.Zero;

            if( thresholdActive )
            {
                if( damage < threshold && mon.Speed < bestRevenge.Speed )
                    continue;
                else if( damage <= threshold && mon.Speed < bestRevenge.Speed && ( !ko1Priority || !ko2Priority ) )
                    continue;
                else if( damage >= threshold && mon.Speed < bestRevenge.Speed && ( !ko1Priority || !ko2Priority || !ko1 || !ko2 ) )
                    continue;
            }

            if( damage > bestDamage )
            {
                bestDamage = damage;
                bestRevenge = mon;
            }
        }

        return bestRevenge;
    }

    public bool Check_UnitHasPriority( IBattleAIUnit attacker, IBattleAIUnit target )
    {
        for( int i = 0; i < attacker.ActiveMoves.Count; i++ )
        {
            if( BattleSystem.Field.Terrain != null && BattleSystem.Field.Terrain.ID == TerrainID.Psychic )
                return false;
            else
            {
                if( attacker.ActiveMoves[i].Priority > MovePriority.Zero && attacker.ActiveMoves[i].MoveSO.MoveCategory != MoveCategory.Status )
                {
                    if( attacker.ActiveMoves[i].MoveSO.Name == "Fake Out" )
                        return CanUseFakeOut( attacker, target );
                    else
                        return true;
                }
            }
        }

        return false;
    }

    public bool CanUseFakeOut( BattleUnit attacker, BattleUnit target )
    {
        if( !attacker.Pokemon.CheckHasMove( "Fake Out" ) )
            return false;

        if( attacker.Flags[UnitFlags.TurnsTaken].Count > 0 )
            return false;

        if( target.Pokemon.CheckTypes( PokemonType.Ghost ) )
            return false;

        return true;
    }

    public bool CanUseFakeOut( IBattleAIUnit attacker, IBattleAIUnit target )
    {
        var attackerUnit = GetBattleUnit( attacker.Pokemon );

        if( attackerUnit == null )
            return false;

        if( !attackerUnit.Pokemon.CheckHasActiveMove( "Fake Out" ) )
            return false;

        if( attackerUnit.Flags[UnitFlags.TurnsTaken].Count > 0 )
            return false;

        if( UnitSim.CheckTypes( PokemonType.Ghost, target ) )
            return false;

        return true;
    }

    public bool CanUseFakeOut( IBattleAIUnit attacker )
    {
        var opponents = GetActiveOpposingUnits_AsBattleAIUnits( attacker.Pokemon );

        int fakeouts = 0;
        foreach( var opp in opponents )
            fakeouts += CanUseFakeOut( attacker, opp ) ? 1 : 0;

        if( fakeouts > 0 )
            return true;
        else
            return false;
    }

    public bool CanUseMatBlock( IBattleAIUnit unit )
    {
        var battleUnit = GetBattleUnit( unit.Pokemon );

        if( battleUnit == null )
            return false;

        if( !unit.Pokemon.CheckHasActiveMove( "Mat Block" ) )
            return false;

        if( battleUnit.Flags[UnitFlags.TurnsTaken].Count > 0 )
            return false;

        return true;
    }

    public bool CanUseProtect( Pokemon pokemon )
    {
        bool hasProtect = pokemon.CheckHasActiveMove( "Protect" );
        bool isActiveBattleUnit = GetBattleUnit( CurrentUnitAdapter.Pokemon ) is var unit && unit != null && unit.Pokemon == pokemon;
        bool hasNotUsedProtect = isActiveBattleUnit && unit.Flags[UnitFlags.SuccessiveProtectUses].Count <= 0;
        
        return hasProtect && isActiveBattleUnit && hasNotUsedProtect;
    }

    public bool Check_IsLastPokemon( Pokemon pokemon )
    {
        if( BattleSystem.BattleType == BattleType.WildBattle_1v1 )
            return true;

        var activeAllyPokemon = GetActiveAllyUnits_AsBattleAIUnits( pokemon );
        var remainingPokemon = activeAllyPokemon.Where( p => p != pokemon ).ToList();

        return remainingPokemon == null && activeAllyPokemon.Count > 0;
    }

    public MoveThreatResult Get_MostThreateningMove( IBattleAIUnit attacker, IBattleAIUnit target, bool preview = false )
    {
        int bestScore = int.MinValue;
        float bestModifier = float.MinValue;
        Move bestMove = null;

        // if( preview )
            // Debug.Log( $"[Setup Action Evaluation Stat Stage Check] preview is true" );

        //--Move Threat
        foreach( var move in attacker.ActiveMoves )
        {
            if( move.MoveSO.Power <= 0 || move.MoveSO.MoveCategory == MoveCategory.Status )
                continue;

            int score = 0;

            float effectiveness     = TypeChart.GetEffectiveness( move.MoveType, target.Type.One ) * TypeChart.GetEffectiveness( move.MoveType, target.Type.Two );

            if( effectiveness == 0 )
                continue;

            // Debug.Log( $"[AI Scoring][Most Threatening Move][{attacker.NickName}][{move.MoveSO.Name}] Effectiveness: {effectiveness}, STAB: {stab}, Weather: {weather}, Terrain: {terrain}, Item: {item}" );

            float modifier = effectiveness * UnitSim.Get_MoveModifier( attacker, target, move );
            // float modifier = effectiveness * stab * weather * terrain * item;

            int movePower = move.MovePower;

            //--Multi hit move power projection
            if( move.MoveSO.HitRange.x >= 2 && move.MoveSO.HitRange.y != 0 )
            {
                int minHits = move.MoveSO.HitRange.x;
                int maxHits = move.MoveSO.HitRange.y;

                int expectedHits = Mathf.FloorToInt( ( minHits + maxHits ) * 0.5f );

                movePower *= expectedHits;
            }
            else if( move.MoveSO.HitRange.x >= 2 && move.MoveSO.HitRange.y == 0 )
            {
                movePower *= move.MoveSO.HitRange.x;
            }

            if( movePower >= 90 )                       score += 30;
            else if( movePower >= 60 )                  score += 20;
            else if( movePower >= 45 )                  score += 15;
            else if( movePower >= 30 )                  score += 10;
            else if( movePower >= 15 )                  score += 5;

            if( modifier >= 9f )                 score += 90; //--Upper bounds, this move is 4x effective, has STAB, and benefits from weather.
            else if( modifier >= 6f )            score += 60; //--This move is 4x effective, and either has STAB OR benefits from weather.
            else if( modifier >= 4f )            score += 40; //--This move is 4x effective, or has some combination of 2x effective, stab, and weather.
            else if( modifier >= 3f )            score += 30; //--This move is 3x effective. It likely has 2x type effectiveness + stab.
            else if( modifier >= 2f )            score += 20;
            else if( modifier >= 1.5f )          score += 15;
            else if( modifier >= 1f )            score += 0;
            else if( modifier >= 0.5f )          score -= 20;
            else if( modifier >= 0.25f )         score -= 40;
            else if( modifier == 0f )            score = 0;

            int accuracy = move.MoveSO.Accuracy;
            if( accuracy < 70 )                         score -= 35;
            else if( accuracy < 80 )                    score -= 20;
            else if( accuracy < 90 )                    score -= 10;
            else if( accuracy < 100 )                   score -= 5;

            float tarHPR                    = target.BeginningHPR; //Get_HPRatio( target );
            MoveThreatResult mtr            = new(){ Score = 0, Modifier = modifier, Move = move };
            var attEDR                      = Projection.Get_EstimatedDamageResult( attacker, target, mtr );
            PotentialToKOResult attPTKOR    = Projection.Get_PotentialToKOResult( attEDR, mtr, target );

            score += Mathf.FloorToInt( attEDR.DamageEstimate * 150 );

            int targetSpeed = GetUnitContextualSpeed( target );
            int attackerSpeed = GetUnitContextualSpeed( attacker );

            if( attPTKOR.PTKO > PotentialToKO.Risky )
                score += 20;

            if( targetSpeed > attackerSpeed && move.Priority > MovePriority.Zero && attPTKOR.PTKO > PotentialToKO.Risky )
                score += 50;
            else if( targetSpeed > attackerSpeed && move.Priority > MovePriority.Zero )
                score += 20;

            if( score > bestScore )
            {
                bestModifier = modifier;
                bestMove = move;
                bestScore = score;
            }

            //--If the attacker is choice-locked, when we get to the move we're locked into we log all of the scores and force-break from the loop
            //--because we cannot use any other move, and should always return this move as the "most threatening" because it is the ONLY threatening move.
            var attUnit = GetBattleUnit( attacker.Pokemon );
            if( attUnit != null )
            {
                if( attUnit.Flags[UnitFlags.ChoiceItem].IsActive )
                {
                    if( attUnit.LastUsedMove != null && attUnit.LastUsedMove == move )
                    {
                        bestModifier = modifier;
                        bestMove = move;
                        bestScore = score;
                        break;
                    }
                }
            }

            // Debug.Log( $"[AI Scoring][Most Threatening Move][{attacker.NickName}][{move.MoveSO.Name}] Modifier: {currentModifier}" );
        }

        bestMove ??= UnitSim.GetRandomMove( attacker );

        return new(){ Score = bestScore, Modifier = bestModifier, Move = bestMove };
    }

    public List<(int PTKO, Pokemon Mon )> GetTopThreats( List<Pokemon> team, Pokemon me )
    {
        List<( int ptko, Pokemon mon )> threats = new();
        BattleAI_PokemonAdapter ourMon = GetPokemonAs_Adapter( me );

        for( int i = 0; i < team.Count; i ++ )
        {
            BattleAI_PokemonAdapter theirMon = GetPokemonAs_Adapter( team[i] );

            //--MTRs
            var ourMTR = CandidateSelect.GetMove_BestAttack( ourMon, theirMon );
            var theirMTR = CandidateSelect.GetMove_BestAttack( theirMon, ourMon );

            //--EDRs
            var ourEDR = Projection.Get_EstimatedDamageResult( ourMon, theirMon, ourMTR );
            var theirEDR = Projection.Get_EstimatedDamageResult( theirMon, ourMon, theirMTR );

            //--PTKOs
            var ourPTKO = Projection.Get_PotentialToKOResult( ourEDR, ourMTR, theirMon ).PTKO;
            var theirPTKO = Projection.Get_PotentialToKOResult( theirEDR, theirMTR, ourMon ).PTKO;

            if( theirPTKO - 1 > ourPTKO || theirPTKO > PotentialToKO.Risky && theirMTR.Top.AttackerMovedFirst )
                threats.Add( ( (int)theirPTKO, team[i] ) );
        }

        threats.Sort( ( a, b ) => a.CompareTo( ( a.ptko, a.mon ) ) );

        return threats;
    }

    public float Get_HPRatio( Pokemon pokemon )
    {
        float currentHP = pokemon.CurrentHP;
        float maxHP = pokemon.MaxHP;

        // Debug.Log( $"[AI Scoring][Getting HP Ratio] {pokemon.NickName}'s HP Ratio is: {currentHP/maxHP}" );
        return currentHP / maxHP;
    }

    // public float Get_HPRatio( IBattleAIUnit pokemon )
    // {
    //     return pokemon.EndHPR;
    // }

    public float Get_HPRatio_AfterEntryHazards( Pokemon pokemon )
    {
        // Debug.Log( $"[AI Scoring][HP Ratio][Hazard Damage] Getting HP Ratio for {pokemon.NickName} after taking entry hazard damage!" );
        float hpR = Get_HPRatio( pokemon );
        float damage = Get_EntryHazardDamage( pokemon );

        float finalHPR = Mathf.Max( 0f, hpR - damage );
        // Debug.Log( $"[AI Scoring][HP Ratio][Hazard Damage] {pokemon.NickName}'s Raw HPR: {hpR}, HPR after Hazards: {finalHPR}" );

        return finalHPR;
    }

    public float Get_HPRatio_AfterEntryHazards( IBattleAIUnit pokemon, SimulatedField field = null )
    {
        // Debug.Log( $"[AI Scoring][HP Ratio][Hazard Damage] Getting HP Ratio for {pokemon.NickName} after taking entry hazard damage!" );
        float hpR = pokemon.BeginningHPR;
        float damage = Get_EntryHazardDamage( pokemon, field );

        float finalHPR = Mathf.Max( 0f, hpR - damage );
        // Debug.Log( $"[AI Scoring][HP Ratio][Hazard Damage] {pokemon.NickName}'s Raw HPR: {hpR}, HPR after Hazards: {finalHPR}" );

        return finalHPR;
    }

    public float Get_EntryHazardDamage( Pokemon pokemon )
    {
        float damage = 0;
        var myCourtLoc = BattleSystem.Field.GetPokemonCourtLocationFromTrainer( pokemon );

        // Debug.Log( $"[AI Scoring][HP Ratio][Hazard Damage] {pokemon.NickName} was found in the {myCourtLoc}!" );

        //--Heavy duty boots prevents hazard damage.
        if( pokemon.HeldItem != null && pokemon.BattleItemEffect?.ID == ItemBattleEffectID.HeavyDutyBoots )
        {
            // Debug.Log( $"[AI Scoring][HP Ratio][Hazard Damage] {pokemon.NickName} is holding Heavy Duty Boots! No hazard damage should be taken! Damage: {damage}" );
            return damage;
        }

        var court = BattleSystem.Field.ActiveCourts[myCourtLoc];
        if( court.Conditions.ContainsKey( CourtConditionID.StealthRock ) )
        {
            float effectiveness = TypeChart.GetEffectiveness( PokemonType.Rock, pokemon.PokeSO.Type1 ) * TypeChart.GetEffectiveness( PokemonType.Rock, pokemon.PokeSO.Type2 );
            damage += ( 1f / 8f ) * effectiveness;
            // Debug.Log( $"[AI Scoring][HP Ratio][Hazard Damage] Stealth Rock was found in the {myCourtLoc}! Damage: {damage}" );
        }

        if( court.Conditions.ContainsKey( CourtConditionID.Spikes ) )
        {
            var spikes = court.Conditions[CourtConditionID.Spikes];
            int layers = spikes.Layers;

            if( layers == 1 )
                damage += 1f / 8f;
            else if( layers == 2 )
                damage += 1f / 6f;
            else if( layers >= 3 )
                damage += 1f / 4f;

            // Debug.Log( $"[AI Scoring][HP Ratio][Hazard Damage] Spikes ({layers}) were found in the {myCourtLoc}! Damage: {damage}" );
        }

        return damage;
    }

    public float Get_EntryHazardDamage( IBattleAIUnit pokemon, SimulatedField field = null )
    {
        float damage = 0;
        Dictionary<CourtConditionID, int> myCourt;

        if( field != null )
        {
            myCourt = pokemon.CourtLocation == CourtLocation.TopCourt ? field.TopCourtConditions : field.BottomCourtConditions;
        }
        else
        {
            myCourt = pokemon.CourtLocation == CourtLocation.TopCourt ? Blackboard.CurrentFieldSnapshot.TopCourtConditions : Blackboard.CurrentFieldSnapshot.BottomCourtConditions;
        }

        // Debug.Log( $"[AI Scoring][HP Ratio][Hazard Damage] {pokemon.NickName} was found in the {myCourtLoc}!" );

        //--Heavy duty boots prevents hazard damage.
        if( pokemon.Item == ItemBattleEffectID.HeavyDutyBoots )
        {
            // Debug.Log( $"[AI Scoring][HP Ratio][Hazard Damage] {pokemon.NickName} is holding Heavy Duty Boots! No hazard damage should be taken! Damage: {damage}" );
            return damage;
        }

        if( myCourt.ContainsKey( CourtConditionID.StealthRock ) )
        {
            float effectiveness = TypeChart.GetEffectiveness( PokemonType.Rock, pokemon.Type.One ) * TypeChart.GetEffectiveness( PokemonType.Rock, pokemon.Type.Two );
            damage += ( 1f / 8f ) * effectiveness;
            // Debug.Log( $"[AI Scoring][HP Ratio][Hazard Damage] Stealth Rock was found in the {myCourtLoc}! Damage: {damage}" );
        }

        if( myCourt.ContainsKey( CourtConditionID.Spikes ) )
        {
            int layers = pokemon.CourtLocation == CourtLocation.TopCourt ? field.TopSpikesLayers : field.BottomSpikesLayers;

            if( layers == 1 )
                damage += 1f / 8f;
            else if( layers == 2 )
                damage += 1f / 6f;
            else if( layers >= 3 )
                damage += 1f / 4f;

            // Debug.Log( $"[AI Scoring][HP Ratio][Hazard Damage] Spikes ({layers}) were found in the {myCourtLoc}! Damage: {damage}" );
        }

        return damage;
    }

    public float Get_EntryHazardDamage( IBattleAIUnit pokemon, CourtConditionID hazard, int layers = 1 )
    {
        float damage = 0;

        //--Heavy duty boots prevents hazard damage.
        if( pokemon.Item == ItemBattleEffectID.HeavyDutyBoots )
            return damage;

        if( hazard == CourtConditionID.StealthRock )
        {
            float effectiveness = TypeChart.GetEffectiveness( PokemonType.Rock, pokemon.Type.One ) * TypeChart.GetEffectiveness( PokemonType.Rock, pokemon.Type.Two );
            damage += ( 1f / 8f ) * effectiveness;
        }

        if( hazard == CourtConditionID.Spikes )
        {
            if( layers == 1 )
                damage += 1f / 8f;
            else if( layers == 2 )
                damage += 1f / 6f;
            else if( layers >= 3 )
                damage += 1f / 4f;
        }

        return damage;
    }

    public Dictionary<Pokemon, SwitchCandidateResult> GetLikely_DefensiveSwitches( IBattleAIUnit theirActiveMon, int thresholdValue = 40, bool ignoreThreshold = false )
    {
        Dictionary<Pokemon, SwitchCandidateResult> likelySwitches = new();
        List<SwitchCandidateResult> likelySRCs = new();

        var scr = CandidateSelect.GetSwitch_Defensive( theirActiveMon, default, true );
        Dictionary<Pokemon, SwitchCandidateResult> allCandidates = new();

        // CustomLogSession likelyLog = new();

        // likelyLog.Add( $"" );
        // likelyLog.Add( $"=[Getting Likely Defensive Switches]=" );

        if( scr.ReturnAllList == null || scr.ReturnAllList.Count <= 0 )
        {
            // Debug.LogError( "GetSwitch_Defensive() returned an empty Return All List, which likely means there are no viable defensive candidates." );
            return likelySwitches;
        }
        else
            allCandidates = scr.ReturnAllList.ToDictionary( kvp => kvp.Key, kvp => kvp.Value );

        // likelyLog.Add( $"All Candidates Count: {allCandidates.Count}." );
        foreach( var cand in allCandidates )
            // likelyLog.Add( $"{cand.Key.NickName}, {cand.Value.Score}" );
            
        allCandidates = allCandidates.OrderByDescending( c => c.Value.Score ).ToDictionary( kvp => kvp.Key, kvp => kvp.Value );

        var bestCandidateKVP = allCandidates.First();
        int bestCandidateScore = bestCandidateKVP.Value.Score;
        // likelyLog.Add( $"Best Candidate Score: {bestCandidateScore}." );

        int count = 0;
        foreach( var kvp in allCandidates )
        {
            count++;
            var mon = kvp.Key;
            var s = kvp.Value.Score;
            int threshold = ignoreThreshold ? 0 : bestCandidateScore - thresholdValue;
            // likelyLog.Add( $"Threshold: {threshold}." );
            // likelyLog.Add( $"Checking Key {mon.NickName}, Value: {kvp.Value.Pokemon.NickName}, Score: {s}." );

            if( !ignoreThreshold )
            {
                if( s >= threshold )
                    likelySwitches.Add( kvp.Key, kvp.Value );

                if( count > 3 ) //--Caps at top 4 candidates
                    break;
            }
            else
                likelySwitches.Add( kvp.Key, kvp.Value );
        }

        // likelyLog.Add( $"Likely Switches Count: {likelySwitches.Count}." );
        // likelyLog.Add( $"" );

        // Debug.Log( likelyLog.ToString() );
        // likelyLog.Clear();

        return likelySwitches;
    }

    public Dictionary<Pokemon, SwitchCandidateResult> GetLikely_OffensiveSwitches( IBattleAIUnit theirActiveMon, int thresholdValue = 40, bool ignoreThreshold = false )
    {
        Dictionary<Pokemon, SwitchCandidateResult> likelySwitches = new();
        List<SwitchCandidateResult> likelySRCs = new();

        var scr = CandidateSelect.GetSwitch_Offensive( theirActiveMon, default, true );
        Dictionary<Pokemon, SwitchCandidateResult> allCandidates = new();

        // CustomLogSession likelyLog = new();

        // likelyLog.Add( $"" );
        // likelyLog.Add( $"=[Getting Likely Offensive Switches]=" );

        if( scr.ReturnAllList == null || scr.ReturnAllList.Count <= 0 )
        {
            // Debug.LogError( "GetSwitch_Offensive() returned an empty Return All List, which likely means there are no viable offensive candidates." );
            return likelySwitches;
        }
        else
            allCandidates = scr.ReturnAllList.ToDictionary( kvp => kvp.Key, kvp => kvp.Value );

        // likelyLog.Add( $"All Candidates Count: {allCandidates.Count}." );
        // foreach( var cand in allCandidates )
            // likelyLog.Add( $"{cand.Key.NickName}, {cand.Value.Score}" );
        
        var sorted = allCandidates.OrderByDescending( c => c.Value.Score ).ToDictionary( kvp => kvp.Key, kvp => kvp.Value );

        var bestCandidateKVP = sorted.First();
        int bestCandidateScore = bestCandidateKVP.Value.Score;
        // likelyLog.Add( $"Best Candidate Score: {bestCandidateScore}." );

        int count = 0;
        foreach( var kvp in sorted )
        {
            count++;
            var mon = kvp.Key;
            var s = kvp.Value.Score;
            int threshold = ignoreThreshold ? 0 : bestCandidateScore - thresholdValue;
            // likelyLog.Add( $"Threshold: {threshold}." );
            // likelyLog.Add( $"Checking Key {mon.NickName}, Value: {kvp.Value.Pokemon.NickName}, Score: {s}." );

            if( !ignoreThreshold )
            {
                if( s >= threshold )
                    likelySwitches.Add( kvp.Key, kvp.Value );

                if( count > 3 ) //--Caps at top 4 candidates
                    break;
            }
            else
                likelySwitches.Add( kvp.Key, kvp.Value );
        }

        // likelyLog.Add( $"Likely Switches Count: {likelySwitches.Count}." );
        // likelyLog.Add( $"" );

        // Debug.Log( likelyLog.ToString() );
        // likelyLog.Clear();

        return likelySwitches;
    }
    
}

public struct ThreatResult
{
    public int Score { get; set; }
    public IBattleAIUnit Unit { get; set; }
}

public class MoveThreatResult : IActionResult
{
    public float Score { get; set; }
    public float Modifier { get; set; }
    public int TargetCount { get; set; }
    public IBattleAIUnit CurrentActor { get; set; }
    public List<IBattleAIUnit> Targets { get; set; }
    public List<BattleUnit> TargetBattleUnits { get; set; }
    public Move Move { get; set; }
    public EstimatedDamageResult EDR { get; set; }
    public float EstimatedDamage { get; set; }
    public TurnOutcomeProjection Top { get; set; }
    public PotentialToKO PTKO { get; set; }

    public ActionResultType Type { get; set; }
    public ActionType ActionType { get; set; }
    public IBattleAIUnit Candidate { get; set; }
}

public struct SetupThreatResult : IActionResult
{
    public Move Move { get; set; }
    public IBattleAIUnit CurrentActor { get; set; }
    public List<IBattleAIUnit> Targets { get; set; }
    public List<BattleUnit> TargetBattleUnits;
    public TurnOutcomeProjection Top { get; set; }

    public StatStageDelta StageDelta;

    public PotentialToKOResult BeforePTKOR;
    public PotentialToKOResult AfterPTKOR;

    public int SetupValue;
    public int SweepCount;
    public int ImprovedPTKOs;

    public ActionResultType Type { get; set; }
    public ActionType ActionType { get; set; }
    public IBattleAIUnit Candidate { get; set; }
}

public struct StatusThreatResult : IActionResult
{
    public OffensiveStatusType OffensiveStatusType;
    public SupportiveStatusType SupportiveStatusType;
    public int Score;
    public int StatusValue;
    public Move Move { get; set; }
    public IBattleAIUnit CurrentActor { get; set; }
    public List<IBattleAIUnit> Targets { get; set; }
    public List<BattleUnit> TargetBattleUnits;
    public TurnOutcomeProjection Top { get; set; }

    //--Offensive Status Values
    public int Coverage;
    public int Ambiguity;

    //--Supportive Status Values
    public int StrategicReach;
    public int Stability;

    //--Universal Values
    public int Reliability;
    public int Impact;
    public int Unique;

    public PotentialToKOResult AttackerPTKOR;
    public PotentialToKOResult OpponentPTKOR;
    public bool OpponentSwitches;

    public ActionResultType Type { get; set; }
    public ActionType ActionType { get; set; }
    public IBattleAIUnit Candidate { get; set; }
}

//--This stores the stage changes for setup moves.
public struct StatStageDelta
{
    public int HP;
    public int Attack;
    public int Defense;
    public int SpAttack;
    public int SpDefense;
    public int Speed;

    public int Accuracy;
    public int Evasion;

    public float CritRatio;
}

public struct SwitchCandidateResult : IActionResult
{
    public int Score { get; set; }
    public Pokemon Pokemon { get; set; }

    public PotentialToKO OriginalPTKO { get; set; }
    public PotentialToKO SwitchOffensePTKO { get; set; }
    public PotentialToKO SwitchDefensePTKO { get; set; }

    public float HPRatio { get; set; }
    public bool IsLegitimate { get; set; }
    public bool MovesFirst { get; set; }
    
    public TurnOutcomeProjection Top { get; set; }

    public ActionResultType Type { get; set; }
    public ActionType ActionType { get; set; }
    public IBattleAIUnit CurrentActor { get; set; }
    public List<IBattleAIUnit> Targets { get; set; }
    public IBattleAIUnit Candidate { get; set; }
    public Move Move { get; set; }

    public Dictionary<Pokemon, SwitchCandidateResult> ReturnAllList;
}

public struct EstimatedDamageResult
{
    public int Score;

    public float DamageEstimate;
    public float LowRollEstimate;

    public Stat AttackStat;
    public Stat DefenseStat;

    public float Attack;
    public float Defense;

    public float AttackStages;
    public float DefenseStages;

    public float AttackModifiers;
    public float DefenseModifiers;

    public float TargetMHP;

    public float LevelFactor;
    public float MovePower;
    public float Modifier;
    public float BrnOrFBT;
    public float Screens;
    public float AuroraVeil;
    public float Targets;
    public float Hits;

    public float MidRollModifier;
    public float LowRollModifier;

    public IBattleAIUnit Attacker;
    public IBattleAIUnit Target;
}

public struct PotentialToKOResult
{
    public int Score { get; set; }
    public PotentialToKO PTKO { get; set; }
    public float Modifier { get; set; }
    public float EstimatedDamage { get; set; }
    public EstimatedDamageResult EDR { get; set; }
}

public struct TempoStateResult
{
    public TempoState TempoState { get; set; }
    public bool AttackerHasPriority { get; set; }
    public bool TargetHasPriority { get; set; }
    public string AttackerName { get; set; }
    public string TargetName { get; set; }
}

public struct ExchangeEvaluation
{
    public string AttackerName;
    public string OpponentName;

    public IBattleAIUnit Attacker;
    public IBattleAIUnit Opponent;

    public MoveThreatResult AttackerMTR;
    public MoveThreatResult OpponentMTR;

    public bool AttackerMovesFirst;
    public bool OpponentMovesFirst;

    public bool AttackerHasPriorityMove;
    public bool OpponentHasPriorityMove;

    public bool AttackerThreatensKO;
    public bool OpponentThreatensKO;

    public bool AttackerKillsFirst;
    public bool OpponentKillsFirst;

    public bool AttackerSurvives;
    public bool OpponentSurvives;

    public PotentialToKOResult AttackerPTKOR;
    public PotentialToKOResult OpponentPTKOR;
    public PotentialToKO AttackerPTKO;
    public PotentialToKO OpponentPTKO;

    public float AttackerHPR;
    public float OpponentHPR;

    public bool OpponentSwitches;
    public bool AttackerSwitches;
    public float OpponentSwitchProbability;
    public float AttackerSwitchProbability;

    public string AttackerMoveName;
    public string OpponentMoveName;

    public ExchangeState ExchangeState;
}

public struct ExchangePack
{
    public ExchangeEvaluation UsVS_Threat;
    public ExchangeEvaluation UsVS_ThreatAlly;
    public ExchangeEvaluation AllyVS_Threat;
    public ExchangeEvaluation AllyVS_ThreatAlly;

    public bool IsDoubles;
    public bool OurAllyExists;
    public bool ThreatAllyExists;
}

public struct BoardContext
{
    public bool IsForcedTrade;
    public bool HasSafePivot;

    public bool IsAhead;
    public bool IsBehind;

    public float MyTeamHPPercent;
    public float OppTeamHPPercent;

    public int MyRemainingPieces;
    public int OppRemainingPieces;

    public bool IsTerminal;
    public float MyExpendability;

    public List<IBattleAIUnit> MyTeamAlive;
    public List<IBattleAIUnit> OppTeamAlive;

    public BattlefieldState BattlefieldState;
}

public struct PieceValue
{
    public int OffensiveValue;
    public int DefensiveValue;
    public int ThreatCount;
    public int SpeedScore;
    public int SetupValue;
    public int SupportValue;
}

public struct UniqueWallingScoreMove
{
    public Stat AttackingStat;
    public Stat DefendingStat;
}

public class ActionEvaluation
{
    public ActionType Type;
    public IActionResult ActionResult;
    public int Score;
    public Pokemon Actor;
    public List<BattleUnit> Targets;
    public Move MovePayload;
    public Pokemon SwitchPayload;
    public TurnOutcomeProjection Top1;
    public TurnOutcomeProjection Top2;
    public ProjectedBoardState PBS;

    public ExchangePack ExchangePack;

    public bool NextTurn_WeAreForcedOut;
    public bool NextTurn_TheyAreForcedOut;

    public SurvivalClass SurvivalClass;
}

public struct MaterialStatus
{
    public int MyRemainingPieces;
    public int OppRemainingPieces;

    public float MyTeamHPPercent;
    public float OppTeamHPPercent;

    public bool IsAhead;
    public bool IsBehind;
}

public enum PlanType { None, Stabilize, Trade, Aggress, EnableSweep, PreventSweep }
public class CurrentPlan
{
    public PlanType Type;
    public Pokemon FocusMon;
    public float Confidence;
    public bool AllowSacrifice;
    public bool SweepPotential;

    public int TurnsActive;
}

public enum ThreatUrgency { None, Low, Medium, High, Critical }
public enum ThreatType
{
    None,
    Immediate,      //--can immediately swing/remove units
    Escalating,     //--Becomes exceedingly dangerous if unchecked
    Persistent,     //--Hard to remove and/or provides long-term pressure
    Disruptive,     //--Status, hazards, denial, speed control, etc.
    Constraining,   //--Limits safe actions/switches
}

public enum ExpectedThreatBehavior
{
    Aggressive, //--Attack!
    Reactive, //--Switch defensively?
    Passive, //--Stay in, maybe make a suboptimal switch?
    SetupAction, //--Swords dance
    RecoveryAction, //--Slack off
    UtilityAction, //--Thunder wave, sleep powder, light screen
}

public struct ThreatProfile
{   
    public ThreatType Type;
    public ExpectedThreatBehavior ExpectedThreatBehavior;

    public IBattleAIUnit ThreatUnit;
    public Pokemon ThreatPokemon;

    //--Main Signals
    public bool ThreatensImmediateKO;
    public bool OutspeedsCurrent;
    public PotentialToKO ThreatPTKO;

    //--Team-wide Pressure
    public int ThreatenedAlliesCount; //--How many of our remaining mons it pressures
    public int OutspeedsAlliesCount; //--How many of our remaining mons it outspeeds

    //--Behavior Flags
    public bool ForcesSwitch;
    public bool SweepPotential;

    //--Pressure Scores & Urgency
    public float PressureScore;
    public float ConstrainingPressure;
    public float ImmediatePressure;
    public float EscalatingPressure;
    public float PersistentPressure;
    public float DisruptivePressure;
    public ThreatUrgency Urgency;

    //--Decay
    public float DecayScore;
    public bool IsDecaying;
}

public struct BattlefieldState
{
    public int Round;
    public bool IsEarlyGame;
    public bool IsMidGame;
    public bool IsLateGame;

    public WeatherConditionID Weather;
    public int WeatherDuration;
    public TerrainID Terrain;
    public int TerrainDuration;

    public int EntryHazardsOn_MySide;
    public int EntryHazardsOn_TheirSide;

    public bool WeHave_Tailwind;
    public bool TheyHave_Tailwind;
    public bool WeHave_TailwindSetter;
    public bool TheyHave_TailwindSetter;

    public int OurTailwindDuration;
    public int TheirTailwindDuration;

    public bool TrickRoomActive;
    public bool WeHave_TrickRoomAdvantage;
    public bool TheyHave_TrickRoomAdvantage;
    public bool WeHave_TrickRoomSetter;
    public bool TheyHave_TrickRoomSetter;
    public int TrickRoomDuration;

    public bool WeHave_WeatherControl;
    public bool TheyHave_WeatherControl;
    public bool WeHave_WeatherSetter_Ability;
    public bool TheyHave_WeatherSetter_Ability;
    public bool WeHave_WeatherSetter_Move;
    public bool TheyHave_WeatherSetter_Move;

    public bool WeHave_TerrainSetter_Ability;
    public bool TheyHave_TerrainSetter_Ability;
    public bool WeHave_TerrainSetter_Move;
    public bool TheyHave_TerrainSetter_Move;
    public bool WeHave_TerrainControl;
    public bool TheyHave_TerrainControl;

    public bool WeHave_Reflect;
    public bool WeHave_LightScreen;
    public bool WeHave_AuroraVeil;
    public bool WeHave_ReflectSetter;
    public bool WeHave_LightScreenSetter;
    public bool WeHave_AuroraSetter;
    public int OurReflectDuration;
    public int OurLightScreenDuration;
    public int OurAuroraVeilDuration;

    public bool TheyHave_Reflect;
    public bool TheyHave_LightScreen;
    public bool TheyHave_AuroraVeil;
    public bool TheyHave_ReflectSetter;
    public bool TheyHave_LightScreenSetter;
    public bool TheyHave_AuroraSetter;
    public int TheirReflectDuration;
    public int TheirLightScreenDuration;
    public int TheirAuroraVeilDuration;

    public bool WeHave_FieldControl;
    public bool TheyHave_FieldControl;
    public int FieldControlDelta;
}

public enum TeamArchetype
{
    HyperOffense,
    BulkyOffense,
    Balance,
    Stall,
    HardTrickRoom,
}

public enum TeamStrategy
{
    HazardPressure,
    PivotCycling,
    SetupSweeping,
    WeatherAbuse,
    SpeedControl,
    TrickRoom,
    StatusAttrition,
    ScreenSupport,
    Phazing,
    Sun,
    Rain,
    Sand,
    Snow,
    TerrainControl,
}

public struct TeamStrengthProfile
{
    public int Offense;
    public int Bulk;
    public int Utility;
    public int Speed;
    public int Setup;
    public int Pressure;
}

public class TeamComposition
{
    public TeamArchetype PrimaryArchetype;
    public TeamArchetype SecondaryArchetype;
    public Dictionary<TeamArchetype, float> ArchetypeScores;

    public TeamStrengthProfile Strengths;
    
    public HashSet<TeamStrategy> Strategies;
    public Dictionary<TeamStrategy, int> StrategyScores;

    public BattleAI_PokemonAdapter Primary_Sweeper;
    public BattleAI_PokemonAdapter Primary_SetupSweeper;
    public BattleAI_PokemonAdapter Primary_Pivot;
    public BattleAI_PokemonAdapter Primary_PhysicalWall;
    public BattleAI_PokemonAdapter Primary_SpecialWall;
    public BattleAI_PokemonAdapter Primary_Disruption;
    public BattleAI_PokemonAdapter Primary_HazardSetter;
    public BattleAI_PokemonAdapter Primary_SpeedControlProvider;
    public BattleAI_PokemonAdapter Primary_WeatherSetter;
    public BattleAI_PokemonAdapter Primary_TrickRoomSetter;

    public List<BattleAI_PokemonAdapter> Team;
}

public class GamePlan
{
    public Pokemon OurPrimaryWinCon;
    public Pokemon TheirPrimaryWinCon;
    public List<Pokemon> OurBlockers;
    public List<Pokemon> OurEnablers;
    public List<Pokemon> TheirBlockers;
    public List<Pokemon> TheirEnablers;
}

public class GamePlanAnalysis
{
    public int AdvantageScore;
    public int DangerScore;
    public int EnableScore;
    public int BlockScore;
    public int WinningMatchups;
    public int LosingMatchups;
    public int WinConScore;
}

public struct WinCondition
{
    
}

public class UnitOrder
{
    private readonly BattleAI _ai;
    public ThreatIntentResult Tir;
    public CoordinationIntentResult Cir;
    public readonly bool UseTir;

    public UnitOrder( BattleAI ai, ThreatIntentResult tir, CoordinationIntentResult cir )
    {
        _ai = ai;
        Tir = tir;
        Cir = cir;
        UseTir = !cir.Active;
    }

    public bool TryGetJob( Pokemon pokemon, out CurrentJob job )
    {
        if( Cir.Jobs?.Count > 0 && Cir.Jobs.TryGetValue( pokemon, out var currentJob ) )
        {
            job = currentJob;
            return true;
        }

        job = default;
        return false;
    }

    public bool TryGetOpponent( ActionType actionType, Pokemon pokemon, out IBattleAIUnit opponent )
    {
        opponent = null;

        if( UseTir )
        {
            opponent = Tir.Threat;
            return true;
        }
        else
        {
            if( actionType != ActionType.DefensiveSwitch && actionType != ActionType.OffensiveSwitch )
            {
                if( TryGetJob( pokemon, out var job ) && job.Exists )
                {
                    opponent = _ai.GetPokemonAs_IBattleAIUnit( job.Target );
                    return true;
                }
                else
                    return false;
            }
            else
            {
                if( TryGetJob( _ai.CurrentUnitDeciding.Pokemon, out var job ) && job.Exists )
                {
                    opponent = _ai.GetPokemonAs_IBattleAIUnit( job.Target );
                    return true;
                }
                else
                    return false;
            }
        }
    }

    public IActionResult GetOpponentResult( Pokemon opponent )
    {
        IActionResult result = null;

        if( UseTir )
        {
            result = Tir.PrimaryIntent.IntentResult;
        }
        else
        {
            var left = Cir.Pir.PrimaryStrategy?.LeftIntent.IntentResult?.CurrentActor;
            var right = Cir.Pir.PrimaryStrategy?.RightIntent.IntentResult?.CurrentActor;

            if( opponent == left?.Pokemon )
                result = Cir.Pir.PrimaryStrategy.LeftIntent.IntentResult;
            else if( opponent == right?.Pokemon )
                result = Cir.Pir.PrimaryStrategy.RightIntent.IntentResult;
        }

        return result;
    }

    public bool TryGetAllyResult( IBattleAIUnit ally, out IActionResult result )
    {
        result = null;

        // if( ally == null )
            // return false;

        if( Cir.Jobs.TryGetValue( ally.Pokemon, out var job ) )
        {
            switch( job.ActionType )
            {
                case ActionType.Attack:             result = _ai.CandidateSelect.GetMove_BestAttack( ally, _ai.GetPokemonAs_IBattleAIUnit( job.Target ), job: job, source: "UnitOrder.TryGetAllyResult()" ); break;
                case ActionType.DefensiveSwitch:    result = _ai.CandidateSelect.GetSwitch_Defensive( ally, job: job ); break;
                case ActionType.OffensiveSwitch:    result = _ai.CandidateSelect.GetSwitch_Offensive( ally, job: job ); break;
                case ActionType.Setup:              result = _ai.CandidateSelect.GetMove_Setup( ally, _ai.GetPokemonAs_IBattleAIUnit( job.Target ), job: job ); break;
                case ActionType.OffensiveStatus:    result = _ai.CandidateSelect.GetMove_OffensiveStatus( ally, _ai.GetPokemonAs_IBattleAIUnit( job.Target ), job: job ); break;
                case ActionType.SupportiveStatus:   result = _ai.CandidateSelect.GetMove_SupportiveStatus( ally, _ai.GetPokemonAs_IBattleAIUnit( job.Target ), job: job ); break;
            }

            return result != null;
        }

        return false;
    }
}
