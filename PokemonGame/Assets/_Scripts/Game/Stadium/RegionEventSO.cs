using System.Collections.Generic;
using UnityEngine;

public enum RegionEventType { GymTrainer, GymLeader, EvilTeamGrunt, EvilTeamAdmin, Rival, EliteFour, Champion }
[CreateAssetMenu(fileName = "RegionEvent", menuName = "Gym Leader Castle/RegionEvent")]
public class RegionEventSO : ScriptableObject
{
    [SerializeField] private int _eventID;
    [SerializeField] private RegionEventType _eventType;
    [SerializeField] private StadiumTrainerCard _trainer;
    [SerializeField] private List<string> _introDialogue;
    [SerializeField] private List<string> _playerWinsDialogue;
    [SerializeField] private List<string> _playerLosesDialogue;

    public int EventID => _eventID;
    public RegionEventType EventType => _eventType;
    public StadiumTrainerCard Trainer => _trainer;
    public List<string> IntroDialogue => _introDialogue;
    public List<string> PlayerWinsDialogue => _playerWinsDialogue;
    public List<string> PlayerLosesDialogue => _playerLosesDialogue;
}
