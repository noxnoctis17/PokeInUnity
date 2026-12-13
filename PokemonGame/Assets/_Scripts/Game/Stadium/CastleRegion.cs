using System.Collections.Generic;
using UnityEngine;

public enum GymLeaderCastleRegions { Kanto, Johto, Hoenn, Sinnoh, Unova, Kalos, Alola, Galar, Paldea, Sola }
public class CastleRegion
{
    [SerializeField] private GymLeaderCastleRegions _region;
    [SerializeField] private List<RegionEventSO> _events;
    
}

public struct RegionProgress
{
    public GymLeaderCastleRegions Region;
    public int CurrentEventIndex;
}
