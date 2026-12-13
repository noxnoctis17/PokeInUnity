using UnityEngine;
using System;
using System.Collections.Generic;

[Serializable]
public class PortraitSheet
{
    [SerializeField] private List<Sprite> _idle;
    [SerializeField] private List<Sprite> _talking;
    [SerializeField] private List<Sprite> _surprised;
    [SerializeField] private List<Sprite> _excited;
    [SerializeField] private List<Sprite> _scared;
    [SerializeField] private List<Sprite> _sad;

    public List<Sprite> Idle => _idle;
    public List<Sprite> Talking => _talking;
    public List<Sprite> Surprised => _surprised;
    public List<Sprite> Excited => _excited;
    public List<Sprite> Scared => _scared;
    public List<Sprite> Sad => _sad;
}
