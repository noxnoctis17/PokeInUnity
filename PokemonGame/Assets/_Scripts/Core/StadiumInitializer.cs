using UnityEngine;
using System.Collections.Generic;

public class StadiumInitializer : MonoBehaviour
{
    [Header( "Data Manager" )]
    [SerializeField] private StadiumDataManager _dataManager;

    private void Awake()
    {
        _dataManager.Initialize();
    }
}
