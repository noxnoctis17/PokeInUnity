using UnityEngine;
using System.Collections.Generic;

public class GameplayInitializer : MonoBehaviour
{
    [Header( "UI Systems" )]
    [SerializeField] private MenuManager _menuManager;
    [SerializeField] private UI_PokemonScreen _partyScreen;
    [SerializeField] private UI_BagScreen _bagScreen;
    [SerializeField] private CommonIconAtlas _iconAtlas;
    [SerializeField] private PokeBallIconAtlas _ballIconAtlas;
    [SerializeField] private StatusIconAtlas _statusIconAtlas;

    [Header( "Player Systems" )]
    [SerializeField] private BattleSystem _battleSystem;
    [SerializeField] private TimeController _timeController;
    [SerializeField] private DialogueManager _dialogueManager;
    [SerializeField] private AudioController _audioController;
    [SerializeField] private PlayerTrainer _playerTrainer;
    [SerializeField] private List<GameObject> _sceneRootObjects;
    
    private void OnEnable()
    {
        InitializeGameplayScene();
    }

    private async void InitializeGameplayScene()
    {
        //--initialize all gameplay scene systems, then we'll pass the necessary ones to Global References in the bootstrap scene

        //--UI Systems
        //--Atlases
        _iconAtlas.Initialize();
        _ballIconAtlas.Initialize();
        _statusIconAtlas.Initialize();

        //--Menus
        _menuManager.Initialize();
        _partyScreen.Initialize(); //--We do this before the player trainer because it needs to subscribe to an event the player trainer sends out first
        _bagScreen.Initialize();

        //--Player Systems
        _playerTrainer.Initialize();

        if( GlobalReferences.Instance != null )
            GlobalReferences.Instance.RegisterGameplaySystems( _menuManager, _battleSystem ); //--we'll consider also passing the dialogue manager, audio manager, and battle system here
        else
            Debug.LogError( $"Global References Singleton does not exist! Game will break!" );

        for( int i = 0; i < _sceneRootObjects.Count; i++ )
            _sceneRootObjects[i].SetActive( true );

        await Awaitable.NextFrameAsync();
    }
}
