using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RoundEndPhase_StatusOrbs : IRoundEndPhaseHandler
{
    public void OnUnitTick( BattleSystem battleSystem, BattleUnit unit )
    {
        if( unit.Pokemon.HeldItem != null && ( unit.Pokemon.HeldItem.Name == "Flame Orb" || unit.Pokemon.HeldItem.Name == "Toxic Orb" || unit.Pokemon.HeldItem.Name == "Static Orb" ) )
            unit.Pokemon.BattleItemEffect?.OnItemRoundEnd?.Invoke( unit.Pokemon );
    }
}
