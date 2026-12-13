using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;

public class SavingSystem : MonoBehaviour
{
    public static SavingSystem Instance { get; private set; }
    public static readonly JsonSerializerSettings JsonSettings = new()
    {
        TypeNameHandling = TypeNameHandling.Auto,
        Formatting = Formatting.Indented,
        Converters = { new Newtonsoft.Json.Converters.StringEnumConverter() },
    };

    private Dictionary<string, object> _gameState = new();

    private void Awake()
    {
        Instance = this;
    }

    public void CaptureEntityStates(List<SavableEntity> savableEntities)
    {
        foreach (SavableEntity savable in savableEntities)
        {
            _gameState[savable.UniqueId] = savable.CaptureState();
        }
    }

    public void RestoreEntityStates(List<SavableEntity> savableEntities)
    {
        foreach (SavableEntity savable in savableEntities)
        {
            string id = savable.UniqueId;
            if (_gameState.ContainsKey(id))
                savable.RestoreState(_gameState[id]);
        }
    }

    public void Save(string saveFile)
    {
        CaptureState(_gameState);
        SaveFile(saveFile, _gameState);
    }

    public void Load(string saveFile)
    {
        _gameState = LoadFile(saveFile);
        RestoreState(_gameState);
    }

    public void Delete(string saveFile)
    {
        File.Delete(GetPath(saveFile));
    }

    // Used to capture states of all savable objects in the game
    private void CaptureState(Dictionary<string, object> state)
    {
        foreach (SavableEntity savable in FindObjectsByType<SavableEntity>( FindObjectsSortMode.None ))
        {
            state[savable.UniqueId] = savable.CaptureState();
        }
    }

    // Used to restore states of all savable objects in the game
    private void RestoreState(Dictionary<string, object> state)
    {
        foreach (SavableEntity savable in FindObjectsByType<SavableEntity>( FindObjectsSortMode.None ))
        {
            string id = savable.UniqueId;
            if (state.ContainsKey(id))
                savable.RestoreState(state[id]);
        }
    }

    void SaveFile(string saveFile, Dictionary<string, object> state)
    {
        string path = GetPath(saveFile);
        print($"saving to {path}");

        string json = JsonConvert.SerializeObject( state, JsonSettings );
        File.WriteAllText( path, json );
    }

    Dictionary<string, object> LoadFile(string saveFile)
    {
        string path = GetPath(saveFile);
        if (!File.Exists(path))
            return new Dictionary<string, object>();

        string json = File.ReadAllText( path );
        return JsonConvert.DeserializeObject<Dictionary<string, object>>( json, JsonSettings );
    }

    private string GetPath(string saveFile)
    {
        return Path.Combine(Application.persistentDataPath, saveFile);
    }
}
