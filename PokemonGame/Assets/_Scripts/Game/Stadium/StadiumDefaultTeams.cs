using UnityEngine;
using System.Collections.Generic;
using System;

[Serializable]
public class StadiumDefaultTeams
{
    [SerializeField] private RentalTeamSO _rentalTeam;
    [SerializeField] private TrainerSpritesSO _trainerSprites;
    [SerializeField] private string _trainerName;
    [SerializeField] private TrainerClasses _trainerClass;
    [SerializeField] private DialogueColorSO _dialogueColors;
    [SerializeField] private MusicTheme _battleTheme => MusicTheme.BattleThemeDefault;
    public RentalTeamSO Team => _rentalTeam;
    public TrainerSpritesSO TrainerSprites => _trainerSprites;
    public string TrainerName => _trainerName;
    public TrainerClasses TrainerClass => _trainerClass;
    public DialogueColorSO DialogueColors => _dialogueColors;
    public MusicTheme BattleTheme => _battleTheme;
}
