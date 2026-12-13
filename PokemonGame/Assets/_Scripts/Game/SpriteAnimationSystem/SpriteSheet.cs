using System.Collections.Generic;
using UnityEngine;
using System;

[Serializable]
public class SpriteSheet
{
    [SerializeField] private List<Sprite> _up;
    [SerializeField] private List<Sprite> _down;
    [SerializeField] private List<Sprite> _left;
    [SerializeField] private List<Sprite> _right;
    [SerializeField] private List<Sprite> _upLeft;
    [SerializeField] private List<Sprite> _upRight;
    [SerializeField] private List<Sprite> _downLeft;
    [SerializeField] private List<Sprite> _downRight;

    public List<Sprite> Up => _up;
    public List<Sprite> Down => _down;
    public List<Sprite> Left => _left;
    public List<Sprite> Right => _right;
    public List<Sprite> UpLeft => _upLeft;
    public List<Sprite> UpRight => _upRight;
    public List<Sprite> DownLeft => _downLeft;
    public List<Sprite> DownRight => _downRight;
}
