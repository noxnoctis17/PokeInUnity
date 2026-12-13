using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using DG.Tweening;

public class MenuPanelAnimator : MonoBehaviour
{
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private RectTransform _rt;

    public async Awaitable FadePanel( float alpha, float duration )
    {
        await _canvasGroup.DOFade( alpha, duration ).AsyncWaitForCompletion();
        await Awaitable.NextFrameAsync();
    }

    public async Awaitable MovePanel( float x, float y, float duration )
    {
        await _rt.DOMove( new( x, y, 0 ), duration ).AsyncWaitForCompletion();
    }

    public async Awaitable MoveAndFadePanel( float alpha, Vector2 pos, float fadeDuration, float moveDuration, bool interactable )
    {
        var sequence = DOTween.Sequence();

        sequence.Join( _canvasGroup.DOFade( alpha, fadeDuration ) );
        sequence.Join( _rt.DOAnchorPos( pos, moveDuration ) );

        await sequence.AsyncWaitForCompletion();

        SetGroupInteractable( interactable );
    }

    public void SetGroupInteractable( bool value )
    {
        _canvasGroup.interactable = value;
        _canvasGroup.blocksRaycasts = value;
    }
}
