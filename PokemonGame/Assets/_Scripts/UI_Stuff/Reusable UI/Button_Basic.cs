using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEngine.InputSystem;

[RequireComponent( typeof(Button) )]
[RequireComponent( typeof(Outline) )]
public class Button_Basic : MonoBehaviour, ISelectHandler, ISubmitHandler, IDeselectHandler, ICancelHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private ButtonStyleSO _buttonStyle;
    [SerializeField] private Button _thisButton;
    [SerializeField] private protected Outline _outline;
    [SerializeField] private protected Shadow _shadow;
    [SerializeField] private protected RectTransform _rectTransform;
    private protected Vector3 _defaultScale;
    public bool Initialized { get; private set; }
    public ButtonStyleSO ButtonStyle => _buttonStyle;
    public Button ThisButton => _thisButton;
    public RectTransform RectTransform => _rectTransform;

    private void OnEnable()
    {
        if( !Initialized )
            Initialize();
    }

    public void SetInteractable( bool value )
    {
        ThisButton.interactable = value;
    }

    public void Select()
    {
        ThisButton.Select();
    }

    public void Initialize()
    {
        if( TryGetComponent<Button>( out var button ) )
            _thisButton = button;

        if( TryGetComponent<Outline>( out var outline ) )
            _outline = outline;

        // if( TryGetComponent<Shadow>( out var shadow ) && shadow != outline )
            // _shadow = shadow;

        if( TryGetComponent<RectTransform>( out var rectTransform ) )
        {
            _rectTransform = rectTransform;
            _defaultScale = _rectTransform.localScale;
        }

        Initialized = true;
    }

#if UNITY_EDITOR
    [ContextMenu( "Set Button Style" )]
    public void SetupButton()
    {
        Initialize();
        SetDefaultButtonStyle();
    }

    public void SetDefaultButtonStyle()
    {
        if( _buttonStyle == null )
            _buttonStyle = (ButtonStyleSO)AssetDatabase.LoadAssetAtPath( "Assets/Resources/Button Styles/Default.asset", typeof(ButtonStyleSO) );

        if( _buttonStyle != null )
        {
            Debug.LogWarning( $"Setting Button {name} style from SO..." );

            //--Button Image
            if( TryGetComponent<Image>( out var image ) && _buttonStyle.ButtonSprite != null )
                image.sprite = _buttonStyle.ButtonSprite;
            
            Debug.LogWarning( $"Image: {image != null}" );

            //--Button Color Block
            Button thisButton = GetComponent<Button>();
            thisButton.colors = _buttonStyle.Colors;

            if( _outline != null )
            {
                Debug.LogWarning( $"Outline found. Button Style's Use Outline is: {_buttonStyle.UseOutline}" );

                if( _buttonStyle.UseOutline )
                {
                    _outline.enabled = true;
                    _outline.effectColor = _buttonStyle.OutlineBaseColor;
                    _outline.effectDistance = _buttonStyle.OutlineThickness;
                }
                else
                {
                    _outline.enabled = false;
                }

                Debug.LogWarning( $"Outline is enabled: {_outline.enabled}, Outline Color: {_outline.effectColor}, Outline Distance: {_outline.effectDistance}" );
            }
        }
    }
#endif

    public virtual void OnSelect( BaseEventData baseEventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
        // transform.localScale = new( _defaultScale.x + 0.1f, _defaultScale.y + 0.1f , _defaultScale.z );
        if( _outline != null && _outline.enabled && _buttonStyle != null )
            _outline.effectColor = _buttonStyle.OutlineHighlightedColor;
    }

    public virtual void OnPointerEnter( PointerEventData eventData )
    {
        if( !ThisButton.IsInteractable() )
            return;

        Select();
    }

    public virtual void OnPointerExit( PointerEventData eventData )
    {
        // // if( EventSystem.current != null )
        // if( EventSystem.current.currentSelectedGameObject != null )
        //     EventSystem.current.SetSelectedGameObject( null );
    }

    public virtual void OnDeselect( BaseEventData eventData )
    {
        // transform.localScale = _defaultScale;
        if( _outline != null && _outline.enabled && _buttonStyle != null )
            _outline.effectColor = _buttonStyle.OutlineBaseColor;
    }

    public virtual void OnSubmit( BaseEventData baseEventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
    }

    public virtual void OnPointerClick( PointerEventData eventData )
    {
        if( eventData.button != PointerEventData.InputButton.Left )
            return;

        if( !ThisButton.IsInteractable() )
            return;

        OnSubmit( eventData );
    }

    public virtual void OnCancel( BaseEventData eventData )
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
    }

    public virtual void OnBack()
    {
        AudioController.Instance.PlaySFX( SoundEffect.ButtonSelect );
    }
}
