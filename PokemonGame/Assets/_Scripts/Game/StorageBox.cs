using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class StorageBox
{
    [SerializeField] private StorageSlot _slotPrefab;
    [SerializeField] private StorageSlot[] _slots;
    [SerializeField] private int _boxNumber;
    public StorageSlot[] Slots => _slots;
    public int BoxNumber => _boxNumber;

    public StorageBox( StorageGameMode gameMode, int boxNumber )
    {
        _boxNumber = boxNumber;

        _slots = new StorageSlot[36];

        for( int i = 0; i < _slots.Length; i++ )
        {
            int slotNumber = i;
            _slots[i] = new( mode: gameMode, box: this, slot: slotNumber );
        }
    }
}

[Serializable]
public class StorageBoxSaveData
{
    public int BoxNumber;
    public List<StorageSlotSaveData> Slots;
}
