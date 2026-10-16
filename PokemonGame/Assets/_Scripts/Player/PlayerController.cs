using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float _interactableDetectionRadius;
    [SerializeField] private float _interactableRayLength;
    [SerializeField] private Transform _playerCenter;
    [SerializeField] private bool _disableMouse;
    private PlayerInput _playerInput;
    private PlayerMovement _playerMovement;
    private Vector3[] _interactionRayOriginPoints;
    private bool _isBumping;
    public EventSystem EventSystem => FindFirstObjectByType<EventSystem>( FindObjectsInactive.Include );
    public static event Action OnPause;

    private void OnEnable()
    {
        _playerInput ??= GlobalReferences.Instance.PlayerInput;

        _playerInput.CharacterControls.Interact.performed   += OnInteract;
        _playerInput.CharacterControls.PauseMenu.performed  += OnPausePressed;
        _playerInput.CharacterControls.Load.performed       += OnLoadPressed;

        //--Lock and Hide mouse
        if( _disableMouse )
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
    
    private void OnDisable()
    {
        _playerInput.CharacterControls.Interact.performed   -= OnInteract;
        _playerInput.CharacterControls.PauseMenu.performed  -= OnPausePressed;
        _playerInput.CharacterControls.Load.performed       -= OnLoadPressed;
    }

    public void SetPlayerInput( PlayerInput playerInput )
    {
        _playerInput ??= playerInput;
        //--this is temporary, i need to reorganize my player controls scripts. Perhaps i'll have a "setup" script that runs and assigns things --this is called a single point entry and you were right --09/29/26
    }

    public void SetPlayerMovement( PlayerMovement playerMovement ){
        _playerMovement = playerMovement;
    }

    private void HidePlayer()
    {
        
    }

    private void UnhidePlayer()
    {
        
    }
    
    private void OnInteract( InputAction.CallbackContext context )
    {
        _interactionRayOriginPoints = new Vector3[]
        {
            new ( _playerCenter.position.x, _playerCenter.position.y + 0.75f, _playerCenter.position.z ),
            new ( _playerCenter.position.x, _playerCenter.position.y - 0.35f, _playerCenter.position.z ),
            new ( _playerCenter.position.x, _playerCenter.position.y, _playerCenter.position.z ),
            new ( _playerCenter.position.x + 0.35f, _playerCenter.position.y, _playerCenter.position.z ),
            new ( _playerCenter.position.x - 0.35f, _playerCenter.position.y, _playerCenter.position.z ),
        };
        
        foreach( var origin in _interactionRayOriginPoints )
        {
            if( Physics.Raycast( origin, transform.forward, out RaycastHit raymond, _interactableRayLength ) )
            {
                if( raymond.transform.TryGetComponent<IInteractable>( out var interactable ) )
                    interactable.Interact();

                break;
            }
        }
    }

    private void OnControllerColliderHit( ControllerColliderHit hit )
    {
        if( hit.collider is TerrainCollider )
            return;

        if( _isBumping )
            return;

        if( hit.collider.CompareTag( "JumpCollider" ) || hit.collider.CompareTag( "LedgeCollider" ) && hit.collider.transform.forward == -transform.forward )
            return;

        _isBumping = true;
        StartCoroutine( PlayBump() );
    }

    private IEnumerator PlayBump(){
        float playbackSpeed = _playerMovement.PlayerSpeed * Time.deltaTime;
        playbackSpeed *= 4;
        AudioController.Instance.PlaySFX( SoundEffect.Bump );
        yield return new WaitForSeconds( playbackSpeed );
        _isBumping = false;
    }

    private void OnPausePressed( InputAction.CallbackContext context ){
        OnPause?.Invoke();
    }

    private void OnLoadPressed( InputAction.CallbackContext context ){
        if( GameStateController.Instance.CurrentStateEnum == GameStateType.FreeRoamState ){
            Debug.Log( "Load Fired" );
            SavingSystem.Instance.Load( "SaveSlot_1" );
        }
    }

    public void EnableCharacterControls(){
        _playerInput.CharacterControls.Enable();
        _playerMovement.AllowMovement = true;
    }

    public void DisableCharacterControls(){
        _playerMovement.AllowMovement = false;
        _playerInput.CharacterControls.Disable();
    }

    public void EnableBattleControls()
    {
        // EventSystem.enabled = true;
        Debug.LogWarning( $"If controls get funky uncomment event system!" );
        EnableUI();
        _playerInput.UIBattle.Enable();
    }

    public void DisableBattleControls()
    {
        // EventSystem.enabled = false;
        Debug.LogWarning( $"If controls get funky uncomment event system!" );
        DisableUI();
        _playerInput.UIBattle.Disable();
    }

    public void EnableUI()
    {
        // EventSystem.enabled = true;
        Debug.LogWarning( $"If controls get funky uncomment event system!" );
        _playerInput.UI.Enable();
    }

    public void DisableUI()
    {
        // EventSystem.enabled = false;
        Debug.LogWarning( $"If controls get funky uncomment event system!" );
        _playerInput.UI.Disable();
    }
    

#if UNITY_EDITOR
    
    public void OnDrawGizmos(){
        Gizmos.DrawWireSphere( transform.position, _interactableDetectionRadius );
        
        //--Middle Rays
        // Debug.DrawRay( new Vector3( _playerCenter.position.x, _playerCenter.position.y + 0.75f, _playerCenter.position.z ), transform.forward * _interactableRayLength, Color.red );
        Debug.DrawRay( new Vector3( _playerCenter.position.x, _playerCenter.position.y, _playerCenter.position.z ), transform.forward * _interactableRayLength, Color.red );
        Debug.DrawRay( new Vector3( _playerCenter.position.x + 0.35f, _playerCenter.position.y, _playerCenter.position.z ), transform.forward * _interactableRayLength, Color.red );
        Debug.DrawRay( new Vector3( _playerCenter.position.x - 0.35f, _playerCenter.position.y, _playerCenter.position.z ), transform.forward * _interactableRayLength, Color.red );
    }

#endif
}
