using UnityEngine;

public class ControlSchemeManager : MonoBehaviour
{
    public PlayerInput PlayerInput { get; private set; }

    private void OnEnable()
    {
        GameEvents.OnGamePaused += SetMenuNavigationControls;
        GameEvents.OnGameResumed += SetFreeRoamControls;
    }

    private void OnDisable()
    {
        GameEvents.OnGamePaused -= SetMenuNavigationControls;
        GameEvents.OnGameResumed -= SetFreeRoamControls;
    }

    public void Initialize()
    {
        PlayerInput ??= new();
        GlobalReferences.Instance.RegisterControlSchemeManager( this );
    }

    public void EnableCharacterControls()
    {
        if( GameMode.CurrentGameMode == CurrentGameMode.Stadium )
            return;

        PlayerInput.CharacterControls.Enable();
        GameEvents.RaiseCharacterControlsChanged( true );
    }

    public void DisableCharacterControls()
    {
        GameEvents.RaiseCharacterControlsChanged( false );
        PlayerInput.CharacterControls.Disable();
    }

    public void SetMenuNavigationControls()
    {
        DisableCharacterControls();
        PlayerInput.UI.Enable();
    }

    public void SetFreeRoamControls()
    {
        EnableCharacterControls();
        PlayerInput.UI.Disable();
    }

    public void EnableBattleControls()
    {
        EnableUI();
        PlayerInput.UIBattle.Enable();
    }

    public void DisableBattleControls()
    {
        // EventSystem.enabled = false;
        // Debug.LogWarning( $"If controls get funky uncomment event system!" );
        DisableUI();
        PlayerInput.UIBattle.Disable();
    }

    public void EnableUI()
    {
        // EventSystem.enabled = true;
        // Debug.LogWarning( $"If controls get funky uncomment event system!" );
        PlayerInput.UI.Enable();
    }

    public void DisableUI()
    {
        // EventSystem.enabled = false;
        // Debug.LogWarning( $"If controls get funky uncomment event system!" );
        PlayerInput.UI.Disable();
    }
}
