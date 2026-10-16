using UnityEngine;
using System.Collections.Generic;
using System;

public class StadiumTeamDB : MonoBehaviour
{
    [SerializeField] private List<StadiumDefaultTeams> _defaultTeams;
    [SerializeField] private TrainerSpritesSO _defaultTrainerSprites;
    private bool _defaultTeamsLoaded;
    public List<StadiumTeam> StadiumTeams { get; private set; }

    private void Start()
    {
        InitialLoad();
    }

    public void InitialLoad()
    {
        StadiumTeams ??= new();
        
        if( !_defaultTeamsLoaded )
            LoadDefaultsToStadium();
    }

    private void LoadDefaultsToStadium()
    {
        for( int i = 0; i < _defaultTeams.Count; i++ )
        {
            var defaultTeam = _defaultTeams[i];
            StadiumTeam stadiumTeam = new( defaultTeam, _defaultTrainerSprites );

            StadiumTeams.Add( stadiumTeam );
        }

        _defaultTeamsLoaded = true;
    }

    public void AddTeam( StadiumTeam team )
    {
        StadiumTeams.Add( team );
    }

    public void RemoveTeam( StadiumTeam team )
    {
        if( StadiumTeams.Contains( team ) )
            StadiumTeams.Remove( team );
        else
            Debug.LogError( $"Team not found in list! Not removing anything..." );
    }
}
