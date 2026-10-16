using System.Collections;
using System.Collections.Generic;
using System.Runtime.Remoting.Messaging;
using Unity.VisualScripting;
using UnityEngine;

public class WeatherListener : MonoBehaviour
{
    [SerializeField] private Canvas _sunCanvas;
    [SerializeField] private GameObject _harshSunlight_VFX;
    [SerializeField] private GameObject _rainfall_VFX;
    [SerializeField] private GameObject _sandstorm_VFX;
    [SerializeField] private GameObject _snowfall_VFX;
    [SerializeField] private WeatherConditionID _currentWeather;
    [SerializeField] private WeatherConditionID _defaultAreaWeather;
    private GameObject _currentWeatherVFX;
    public WeatherConditionID CurrentWeather => _currentWeather;
    public WeatherConditionID DefaultAreaWeather => _defaultAreaWeather;

    private void Start()
    {
        WeatherController.Instance.OnChangeWeather += ChangeWeather;
        WeatherController.Instance.OnSubscribeToWeatherController?.Invoke( this );
        _sunCanvas.worldCamera = GlobalReferences.Instance.MainCameraTransform.GetComponent<Camera>();
        
        ChangeWeather( _defaultAreaWeather );
    }

    private void OnDisable()
    {
        WeatherController.Instance.OnChangeWeather -= ChangeWeather;
        WeatherController.Instance.OnLeaveWC?.Invoke( this );
    }

    //--10/11/26--1:28am--
    //--Weather Listener needs a way for the weather to be placed in the correct location
    //--Assuming weather is going to take effect per route, or per area, we'll need a way to gracefully move
    //--the weather effects as the player travels around the overworld
    //--for stadiums, it can simply remain at 0, 0, 0, or in whatever position makes sense for that stadium
    //--------------------

    private void ChangeWeather( WeatherConditionID weatherID )
    {
        if( _currentWeatherVFX != null )
        {
            Debug.Log( $"_currentWeatherVFX is: {_currentWeatherVFX}, and its weather is: {_currentWeatherVFX.name}" );
            _currentWeatherVFX.SetActive( false );
            _currentWeatherVFX = null;
        }

        _currentWeather = weatherID;

        switch( _currentWeather )
        {
            case WeatherConditionID.None:
                if( _defaultAreaWeather != WeatherConditionID.None )
                {
                    if( _currentWeatherVFX != null )
                    {
                        _currentWeatherVFX.SetActive( false );
                        _currentWeatherVFX = null;
                    }
                    
                    _currentWeather = _defaultAreaWeather;
                    ChangeWeather( _currentWeather );
                }
                else
                    _currentWeatherVFX = null;
            break;

            case WeatherConditionID.Sun:
                if( _harshSunlight_VFX != null )
                    _currentWeatherVFX = _harshSunlight_VFX;
            break;

            case WeatherConditionID.Rain:
                if( _rainfall_VFX != null )
                    _currentWeatherVFX = _rainfall_VFX;
            break;

            case WeatherConditionID.Sand:
                if( _sandstorm_VFX != null )
                    _currentWeatherVFX = _sandstorm_VFX;
            break;

            case WeatherConditionID.Snow:
                if( _snowfall_VFX != null )
                    _currentWeatherVFX = _snowfall_VFX;
            break;
        }

        if( _currentWeatherVFX != null )
        {
            _currentWeatherVFX.transform.rotation = Quaternion.identity;
            _currentWeatherVFX.SetActive( true );
        }
    }
}
