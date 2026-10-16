using UnityEngine;
using System;
using System.Collections.Generic;

public class StadiumTrainer : MonoBehaviour
{
    [SerializeField] private GameObject _trainerCenter;
    [SerializeField] private CharacterAnimator _animator;

    public GameObject TrainerCenter => _trainerCenter;
    public CharacterAnimator Animator => _animator;

    public void Setup( CharacterSpritesSO sprites )
    {
        _animator.Setup( sprites );
    }

    public void SetPosition( Vector3 position )
    {
        transform.localPosition = position;
    }

    public void LookAtArenaCenter( Transform arenaCenter )
    {
        var dir = ( transform.localPosition - arenaCenter.localPosition ).normalized;
        transform.forward = -dir;
    }
}
