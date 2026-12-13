using UnityEngine;
using UnityEngine.EventSystems;

public class GlobalReferences : MonoBehaviour
{
    public static GlobalReferences Instance { get; private set; }

    [SerializeField] private Transform _mainCameraTransform;
    [SerializeField] private EventSystem _eventSystem;
    [SerializeField] private GameStateController _gameStateController;
    public GameStateController GameStateController => _gameStateController;
    public MenuManager MenuManager { get; private set; }
    public BattleSystem BattleSystem { get; private set; }
    public ControlSchemeManager ControlSchemeManager { get; private set; }
    public Transform MainCameraTransform => _mainCameraTransform;
    public EventSystem EventSystem => _eventSystem;
    public PlayerInput PlayerInput { get; private set; }

    private void OnEnable()
    {
        if( Instance != null && Instance != this )
        {
            Destroy( this );
            return;
        }

        Instance = this;
    }

    public void RegisterControlSchemeManager( ControlSchemeManager manager )
    {
        ControlSchemeManager = manager;
        PlayerInput = ControlSchemeManager.PlayerInput;
    }

    public void RegisterGameplaySystems( MenuManager menuManager, BattleSystem battleSystem )
    {
        MenuManager = menuManager;
        BattleSystem = battleSystem;

        //--Other Systems that may want to be here from the Gameplay Scene
        //--Dialogue Manager
        //--Audio Manager
        //--Time Controller

        GameEvents.RaiseGlobalReferenceServicesRegistered();
    }
}
