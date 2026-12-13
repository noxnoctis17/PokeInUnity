using UnityEngine;
using System.Collections.Generic;
using System;

[Serializable]
public class StadiumDefaultTrainerCards
{
    [SerializeField] private bool _unlocked;
    [SerializeField] private RentalTeamSO _rentalTeam;
    [SerializeField] private TrainerSpritesSO _trainerSprites;
    [SerializeField] private string _trainerName;
    [SerializeField] private TrainerClasses _trainerClass;
    [SerializeField] private string _teamName;
    [SerializeField] private DialogueColorSO _dialogueColors;
    [SerializeField] private MusicTheme _battleTheme => MusicTheme.BattleThemeDefault;
    public bool Unlocked => _unlocked;
    public RentalTeamSO Team => _rentalTeam;
    public TrainerSpritesSO TrainerSprites => _trainerSprites;
    public string TrainerName => _trainerName;
    public TrainerClasses TrainerClass => _trainerClass;
    public string TeamName => _teamName;
    public DialogueColorSO DialogueColors => _dialogueColors;
    public MusicTheme BattleTheme => _battleTheme;

    public void UnlockTeam()
    {
        _unlocked = true;

        //--do stuff;
    }
}
