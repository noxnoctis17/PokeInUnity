using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class PokemonButton : Button_Basic
{
    [SerializeField] private RectTransform _container;

    [Header( "UI Elements" )]
    [SerializeField] private protected Image _portrait;
    [SerializeField] private protected TextMeshProUGUI _name;
    [SerializeField] private protected TextMeshProUGUI _level;
    [SerializeField] private protected TextMeshProUGUI _hp;
    [SerializeField] private protected HPBar _hpBar;
    [SerializeField] private protected Image _genderIcon;
    [SerializeField] private protected Image _ballIcon;
    [SerializeField] private protected Image _severeStatusIcon;
    [SerializeField] private protected Image _heldItemIcon;
    [SerializeField] private protected GameObject _statusContainer;
    [SerializeField] private protected Image _statusBackground;
    [SerializeField] private protected TextMeshProUGUI _statusText;

    private Vector3 _selectedBallRotation = new( 0f, 0f, 0f );
    private Vector3 _defaultBallRotation = new( 0f, 0f, 45f );
    public UI_PartyDisplay PartyDisplay { get; private set; }
    public Pokemon Pokemon {get; private set; }
    public RectTransform Container => _container;

    public virtual void Setup( Pokemon pokemon, UI_PartyDisplay partyDisplay )
    {
        Pokemon = pokemon;
        PartyDisplay = partyDisplay;

        Pokemon.OnDisplayInfoChanged += UpdateDisplay;
        Pokemon.OnStatusChanged += UpdateDisplay;

        AnimateBall( _defaultBallRotation );

        UpdateDisplay();

        gameObject.SetActive( true );
    }

    public void Clear()
    {
        if( Pokemon != null )
        {
            Pokemon.OnDisplayInfoChanged -= UpdateDisplay;
            Pokemon.OnStatusChanged -= UpdateDisplay;
        }

        Pokemon = null;
        gameObject.SetActive( false );
    }

    public override void OnSelect( BaseEventData eventData )
    {
        base.OnSelect( eventData );
        AnimateBall( _selectedBallRotation );
    }

    public override void OnDeselect( BaseEventData eventData )
    {
        base.OnDeselect( eventData );
        AnimateBall( _defaultBallRotation );
    }

    public override void OnSubmit( BaseEventData eventData )
    {
        base.OnSubmit( eventData );
    }

    public override void OnCancel( BaseEventData baseEventData )
    {
        base.OnCancel( baseEventData );
    }

    private void UpdateDisplay()
    {
        _portrait.sprite = Pokemon.PokeSO.Portrait_Normal;
        _name.text = Pokemon.NickName;
        _level.text = $"Lv. {Pokemon.Level}";
        
        _hpBar.SetHP( Pokemon.CurrentHP, Pokemon.MaxHP );
        _hp.text = $"{_hpBar.RedHPSlider.value}<size=65%>/{_hpBar.RedHPSlider.maxValue}</size>";
        _genderIcon.sprite = CommonIconAtlas.GenderIcons[Pokemon.Gender];
        _ballIcon.sprite = PokeBallIconAtlas.PokeBallIcons[Pokemon.CurrentBall];

        if( Pokemon.SevereStatus == null || Pokemon.SevereStatus?.ID == SevereConditionID.None )
        {
            _severeStatusIcon.gameObject.SetActive( false );
            _severeStatusIcon.sprite = null;
        }
        else
        {
            _severeStatusIcon.sprite = StatusIconAtlas.StatusIcons[Pokemon.SevereStatus.ID].Icon;
            _severeStatusIcon.gameObject.SetActive( true );
        }

        if( Pokemon.HeldItem != null )
        {
            _heldItemIcon.sprite = Pokemon.HeldItem.Icon;
            _heldItemIcon.gameObject.SetActive( true );
        }
        else
        {
            _heldItemIcon.gameObject.SetActive( false );
            _heldItemIcon.sprite = null;
        }

        UpdateStatusText_TM( null );
    }

    public void SubscribeToEvolutionAvailableEvent( bool value )
    {
        if( value )
        {
            PartyDisplay.OnEvolutionAvailable += UpdateStatusText_EvolutionAvailable;
        }
        else
        {
            PartyDisplay.OnEvolutionAvailable -= UpdateStatusText_EvolutionAvailable;
        }
    }

    public void SubscribeToBagPocketEvents( bool value )
    {
        if( value )
        {
            PartyDisplay.OnEvolutionItemSelected += UpdateStatusText_EvoItem;
            PartyDisplay.OnTMSelected += UpdateStatusText_TM;
        }
        else
        {
            PartyDisplay.OnEvolutionItemSelected -= UpdateStatusText_EvoItem;
            PartyDisplay.OnTMSelected -= UpdateStatusText_TM;
        }
    }

    public void UpdateStatusText_EvoItem( Item item, bool showStatus = false )
    {
        if( Pokemon == null )
            return;

        if( item != null )
        {
            var evoItem = (EvolutionItemsSO)item.ItemSO;

            if( Pokemon.CheckForEvolution( evoItem ) != null )
            {
                _statusBackground.color = Color.green;
                _statusText.text = "Compatible!";
            }
            else
            {
                _statusBackground.color = Color.red;
                _statusText.text = "Incompatible!";
            }

            _statusContainer.SetActive( showStatus );
        }
        else
            _statusContainer.SetActive( false );
    }

    public void UpdateStatusText_TM( Item item, bool showStatus = false )
    {
        if( Pokemon == null )
            return;

        if( item != null )
        {
            var tm = (TMItemSO)item.ItemSO;

            if( Pokemon.CheckHasMove( tm.MoveSO ) )
            {
                _statusBackground.color = Color.blue;
                _statusText.text = "Learned";
            }
            else if( Pokemon.CheckCanLearnTM( tm.MoveSO ) )
            {
                _statusBackground.color = Color.green;
                _statusText.text = "Can Learn";
            }
            else
            {
                _statusBackground.color = Color.red;
                _statusText.text = "Incompatible!";
            }
        }

        _statusContainer.SetActive( showStatus );
    }

    public void UpdateStatusText_EvolutionAvailable()
    {
        if( Pokemon == null )
            return;

        if( Pokemon.CanEvolveByLevelUp )
        {
            _statusBackground.color = Color.black;
            _statusText.text = "Evolve";
            _statusContainer.SetActive( true );
        }
        else
        {
            _statusText.text = "";
            _statusContainer.SetActive( false );
        }
    }

    public void AnimateBall( Vector3 rotate )
    {
        _ballIcon.GetComponent<RectTransform>().DOLocalRotate( rotate, 0.25f );
    }
}
