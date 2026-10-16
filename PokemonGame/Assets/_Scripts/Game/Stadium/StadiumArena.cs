using UnityEngine;
using System;

public class StadiumArena : MonoBehaviour
{
    [SerializeField] private StadiumArenaID _id;
    [SerializeField] private Transform _arenaPivot;
    [SerializeField] private Transform _arenaCenter;
    [SerializeField] private StadiumTrainer _topTrainer;
    [SerializeField] private StadiumTrainer _bottomTrainer;
    [SerializeField] private GameObject _trainerContainer;

    public StadiumArenaID ID => _id;
    public Transform ArenaPivot => _arenaPivot;
    public Transform ArenaCenter => _arenaCenter;
    public StadiumTrainer TopTrainer => _topTrainer;
    public StadiumTrainer BottomTrainer => _bottomTrainer;

    public void SetTrainerContainerActive( bool value )
    {
        _trainerContainer.SetActive( value );
    }

    public void SetTopTrainerPosition( Vector3 position, Transform arenaCenter )
    {
        _topTrainer.SetPosition( position );
        _topTrainer.LookAtArenaCenter( arenaCenter );
    }

    public void SetBottomTrainerPosition( Vector3 position, Transform arenaCenter )
    {
        _bottomTrainer.SetPosition( position );
        _bottomTrainer.LookAtArenaCenter( arenaCenter );
    }
}
