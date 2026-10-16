using UnityEngine;
using UnityEngine.EventSystems;

public class GlobalReferences : MonoBehaviour
{
    public static GlobalReferences Instance;

    [SerializeField] private Transform _mainCameraTransform;
    [SerializeField] private EventSystem _eventSystem;

    public Transform MainCameraTransform => _mainCameraTransform;
    public EventSystem EventSystem => _eventSystem;
    public PlayerInput PlayerInput;

    private void OnEnable()
    {
        if( Instance != null && Instance != this )
        {
            Destroy( this );
            return;
        }

        Instance = this;
        PlayerInput = new();
    }
}
