using UnityEngine;
using System;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "StadiumDefaultTeamsSO", menuName = "Stadium/PremadeTeamList")]
[Serializable]
public class StadiumPremadeTeamsSO : ScriptableObject
{
    [SerializeField] private List<StadiumDefaultTrainerCards> _list;
    public List<StadiumDefaultTrainerCards> List => _list;
}
