using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;
using System.Linq;

public class SimpleAnimator : MonoBehaviour
{
    [SerializeField] private Image _image;
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private bool _isUI;
    private SpriteAnimator _animator;
    private List<Sprite> _currentAnimSheet;
    private bool _initialized;

    private void OnEnable()
    {
        if( !_initialized )
            Init();
    }

    private void Update()
    {
        if( _currentAnimSheet?.Count > 0 )
        {
            if( _animator.AnimationFrames?.Count <= 0 )
                SetSpriteSheet( _currentAnimSheet );

            _animator.HandleUpdate();
        }

        if( _isUI )
            _image.sprite = _spriteRenderer.sprite;
    }

    public void SetSpriteSheet( List<Sprite> sheet )
    {
        if( !_initialized )
            Init();

        _currentAnimSheet = sheet;

        _animator.AnimationFrames = _currentAnimSheet;
        _animator.Start();
    }

    private void Init()
    {
        _animator = new( _spriteRenderer );
        _currentAnimSheet = new();
        _initialized = true;
    }
}
