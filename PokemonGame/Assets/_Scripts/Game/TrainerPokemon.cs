using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class TrainerPokemon
{
    [SerializeField] private PokemonSO _pokemon;
    [SerializeField] private string _nickName;
    [SerializeField] private int _level;
    [SerializeField] private NatureID _nature;
    [SerializeField] private AbilityID _ability;
    [SerializeField] private ItemSO _heldItem;
    [SerializeField] private int _hpEVs;
    [SerializeField] private int _attackEVs;
    [SerializeField] private int _defenseEVs;
    [SerializeField] private int _spattackEVs;
    [SerializeField] private int _spdefenseEVs;
    [SerializeField] private int _speedEVs;
    [SerializeField] private PokeBallType _ball = PokeBallType.PokeBall;
    [SerializeField] private Gender _gender;
    [SerializeField] private bool _shiny;
    [SerializeField] private List<MoveSO> _moves;

    private Dictionary<Stat, int> _effortValues;
    private const int MAX_TOTAL_EVs = 508;
    private const int MAX_STAT_EVs = 252;
    public int RemainingEffortPoints { get; private set; }

    public PokemonSO PokeSO => _pokemon;
    public string NickName => _nickName;
    public int Level => _level;
    public NatureID Nature => _nature;
    public AbilityID Ability => _ability;
    public ItemSO Item => _heldItem;
    public int HP_EVs => _hpEVs;
    public int Atk_EVs =>_attackEVs;
    public int Def_EVs => _defenseEVs;
    public int SpAtk_EVs => _spattackEVs;
    public int SpDef_EVs => _spdefenseEVs;
    public int Spe_EVs => _speedEVs;
    public PokeBallType Ball => _ball;
    public Gender Gender => _gender;
    public bool Shiny => _shiny;
    public List<MoveSO> Moves => _moves;
    public int StadiumID { get; private set; }

    public TrainerPokemon( PokemonSO pokeSO )
    {        
        _pokemon = pokeSO;
        _nickName = pokeSO.Species;
        _level = 100;
        _nature = NatureID.Neutral;
        _ability = pokeSO.Abilities[0];
        _heldItem = null;
        _hpEVs = 0;
        _attackEVs = 0;
        _defenseEVs = 0;
        _spattackEVs = 0;
        _spdefenseEVs = 0;
        _speedEVs = 0;
        _ball = PokeBallType.PokeBall;
        _moves = new();

        if( pokeSO.MaleRatio > 0f && pokeSO.FemaleRatio > 0f )
            _gender = UnityEngine.Random.value >= pokeSO.MaleRatio ? Gender.Male : Gender.Female;
        else if( pokeSO.MaleRatio <= 0f && pokeSO.FemaleRatio > 0f )
            _gender = Gender.Female;
        else if( pokeSO.MaleRatio > 0f && pokeSO.FemaleRatio <= 0f )
            _gender = Gender.Male;
        else
            _gender = Gender.None;

        RemainingEffortPoints = MAX_TOTAL_EVs;
    }

    public TrainerPokemon( PokemonSO pokeSO, string nickName, int level, NatureID nature, AbilityID abilityID, ItemSO heldItem, int hp, int atk, int def, int spatk, int spdef, int spe, PokeBallType ball, Gender gender, List<MoveSO> moves )
    {        
        _pokemon        = pokeSO;
        _nickName       = string.IsNullOrEmpty( nickName ) ? pokeSO.Species : nickName;
        _level          = level;
        _nature         = nature;
        _ability        = abilityID;
        _heldItem       = heldItem;
        _hpEVs          = hp;
        _attackEVs      = atk;
        _defenseEVs     = def;
        _spattackEVs    = spatk;
        _spdefenseEVs   = spdef;
        _speedEVs       = spe;
        _ball           = ball;
        _gender         = gender;
        _moves          = moves;

        RemainingEffortPoints = MAX_TOTAL_EVs - _hpEVs - _attackEVs - _defenseEVs - _spattackEVs - _spdefenseEVs - _speedEVs;
    }

    public TrainerPokemon( TrainerPokemon pokemon )
    {
        _pokemon = pokemon.PokeSO;
        _nickName = pokemon.NickName;
        _level = pokemon.Level;
        _nature = pokemon.Nature;
        _ability = pokemon.Ability;
        _heldItem = pokemon.Item;
        
        _hpEVs = pokemon.HP_EVs;
        _attackEVs = pokemon.Atk_EVs;
        _defenseEVs = pokemon.Def_EVs;
        _spattackEVs = pokemon.SpAtk_EVs;
        _spdefenseEVs = pokemon.SpDef_EVs;
        _speedEVs = pokemon.Spe_EVs;

        _ball = pokemon.Ball;
        _gender = pokemon.Gender;
        _moves = pokemon.Moves.ToList();

        RemainingEffortPoints = pokemon.RemainingEffortPoints;
    }

    public TrainerPokemon( TrainerPokemonSaveData saveData )
    {
        StadiumID = saveData.StadiumID;
        _pokemon = PokemonDB.GetPokemonBySpecies( ( saveData.Species, saveData.Form ) );

        _nickName = saveData.NickName;
        _level = saveData.Level;

        _nature = saveData.Nature;
        _ability = saveData.Ability;
        _heldItem = !string.IsNullOrEmpty( saveData.Item ) ? ItemsDB.GetItemByName( saveData.Item ) : null;
        _ball = saveData.Ball;

        RemainingEffortPoints = saveData.RemainingEffortPoints;
        _hpEVs = saveData.HP_EVs;
        _attackEVs = saveData.Atk_EVs;
        _defenseEVs = saveData.Def_EVs;
        _spattackEVs = saveData.SpAtk_EVs;
        _spdefenseEVs = saveData.SpDef_EVs;
        _speedEVs = saveData.Spe_EVs;

        _moves = new();
        for( int i = 0; i < saveData.ActiveMoves.Count; i++ )
            _moves.Add( MoveDB.GetMoveByName( saveData.ActiveMoves[i] ) );
    }

    public int GetEVs( Stat stat )
    {
        return stat switch
        {
            Stat.HP => _hpEVs,
            Stat.Attack => _attackEVs,
            Stat.Defense => _defenseEVs,
            Stat.SpAttack => _spattackEVs,
            Stat.SpDefense => _spdefenseEVs,
            Stat.Speed => _speedEVs,
            _ => 0,
        };
    }

    private void AssignEVsToStat( Stat stat, int value )
    {
        switch( stat )
        {
            case Stat.HP: _hpEVs += value; break;
            case Stat.Attack: _attackEVs += value; break;
            case Stat.Defense: _defenseEVs += value; break;
            case Stat.SpAttack: _spattackEVs += value; break;
            case Stat.SpDefense: _spdefenseEVs += value; break;
            case Stat.Speed: _speedEVs += value; break;
        }
    }

    public int GetCalculatedStat( Stat stat )
    {
        int iv = 31;

        return stat switch
        {
            Stat.HP => Mathf.FloorToInt( ( ( 2 * PokeSO.MaxHP + iv + GetStatEVS( stat )  ) * Level / 100f + Level ) + 10 ),
            Stat.Attack => Mathf.FloorToInt( ( ( ( 2 * PokeSO.Attack + iv + GetStatEVS( stat )   ) * Level / 100f ) + 5 ) * NatureDB.GetNatureModifier( stat, _nature ) ),
            Stat.Defense => Mathf.FloorToInt( ( ( ( 2 * PokeSO.Defense + iv + GetStatEVS( stat )   ) * Level / 100f ) + 5 ) * NatureDB.GetNatureModifier( stat, _nature ) ),
            Stat.SpAttack => Mathf.FloorToInt( ( ( ( 2 * PokeSO.SpAttack + iv + GetStatEVS( stat )   ) * Level / 100f ) + 5 ) * NatureDB.GetNatureModifier( stat, _nature ) ),
            Stat.SpDefense => Mathf.FloorToInt( ( ( ( 2 * PokeSO.SpDefense + iv + GetStatEVS( stat )   ) * Level / 100f ) + 5 ) * NatureDB.GetNatureModifier( stat, _nature ) ),
            Stat.Speed => Mathf.FloorToInt( ( ( ( 2 * PokeSO.Speed + iv + GetStatEVS( stat )   ) * Level / 100f ) + 5 ) * NatureDB.GetNatureModifier( stat, _nature ) ),
            _ => 0,
        };
    }

    private int GetStatEVS( Stat stat )
    {
        return stat switch
        {
            Stat.HP => CalcEVs( HP_EVs ),
            Stat.Attack => CalcEVs( Atk_EVs ),
            Stat.Defense => CalcEVs( Def_EVs ),
            Stat.SpAttack => CalcEVs( SpAtk_EVs ),
            Stat.SpDefense => CalcEVs( SpDef_EVs ),
            Stat.Speed => CalcEVs( Spe_EVs ),
            _ => 0,
        };
    }

    private int CalcEVs( int evs )
    {
        float ev = evs;
        float value = ev / 4;
        int floor = Mathf.FloorToInt( value );

        return Mathf.Max( 0, floor );
    }

    public void SetStadiumID( int id )
    {
        StadiumID = id;
    }

    public void AssignEVs( Stat stat, int amount )
    {
        if( amount > 0 && GetEVs( stat ) >= MAX_STAT_EVs )
        {
            DialogueManager.Instance.PlaySystemMessage( $"{_nickName}'s {stat} is maxed out!" );
            return;
        }

        int currentEVs = GetEVs( stat );
        
        if( amount > 0 )
        {
            //--Remove from pool, add to Stat
            int maxAdd = MAX_STAT_EVs - currentEVs;
            int add = Mathf.Min( amount, maxAdd, RemainingEffortPoints );

            AssignEVsToStat( stat, add );
            RemainingEffortPoints -= add;
        }
        else if( amount < 0 )
        {
            //--Remove from stat, add to pool
            int maxReturn = Mathf.Min( Mathf.Abs( amount ), currentEVs );
            int remove = -maxReturn;
            
            AssignEVsToStat( stat, remove );
            RemainingEffortPoints += maxReturn;
        }

        RemainingEffortPoints = Mathf.Clamp( RemainingEffortPoints, 0, MAX_TOTAL_EVs );
    }

    public void ApplyTrainingChanges( PokemonTrainingChanges changes )
    {
        SetStadiumName( changes.Name );
        SetStadiumNature( changes.Nature );
        SetStadiumAbility( changes.Ability );
        SetStadiumItem( changes.Item );
        SetStadiumLevel( changes.Level );
        SetStadiumBall( changes.Ball );
        SetStadiumGender( changes.Gender );
        SetStadiumShiny( changes.Shiny );

        _moves.Clear();
        for( int i = 0; i < changes.Moves.Count; i++ )
            AddStadiumMove( changes.Moves[i] );

        foreach( var kvp in changes.EffortValues )
        {
            var stat = kvp.Key;
            var points = kvp.Value;

            switch( stat )
            {
                case Stat.HP: _hpEVs = points; break;
                case Stat.Attack: _attackEVs = points; break;
                case Stat.Defense: _defenseEVs = points; break;
                case Stat.SpAttack: _spattackEVs = points; break;
                case Stat.SpDefense: _spdefenseEVs = points; break;
                case Stat.Speed: _speedEVs = points; break;
            }
        }
    }

    private void SetStadiumName( string name )
    {
        _nickName = name;
    }

    private void SetStadiumNature( NatureID nature )
    {
        _nature = nature;
    }

    private void SetStadiumAbility( AbilityID ability )
    {
        _ability = ability;
    }

    private void SetStadiumItem( ItemSO item )
    {
        _heldItem = item;
    }

    private void SetStadiumLevel( int level )
    {
        _level = level;
    }

    private void SetStadiumBall( PokeBallType ball )
    {
        _ball = ball;
    }

    private void SetStadiumGender( Gender gender )
    {
        _gender = gender;
    }

    private void SetStadiumShiny( bool value )
    {
        _shiny = value;
    }

    private void AddStadiumMove( MoveSO move )
    {
        _moves.Add( move );
    }

    private void RemoveStadiumMove( MoveSO move )
    {
        _moves.Remove( move );
    }

    public TrainerPokemonSaveData CreateSaveData()
    {
        TrainerPokemonSaveData saveData = new()
        {
            StadiumID = StadiumID,
            Species = PokeSO.Species,
            Form = PokeSO.Form,
            NickName = NickName,
            Level = Level,
            Nature = Nature,
            Ability = Ability,
            Item = Item != null ? Item.Name : string.Empty,
            Ball = Ball,
            RemainingEffortPoints = RemainingEffortPoints,
            HP_EVs = _hpEVs,
            Atk_EVs = _attackEVs,
            Def_EVs = _defenseEVs,
            SpAtk_EVs = _spattackEVs,
            SpDef_EVs = _spdefenseEVs,
            Spe_EVs = _speedEVs,
            ActiveMoves = Moves.Select( m => m.Name ).ToList(),
        };

        return saveData;
    }

    public PokemonDetailsSnapshot GetDetailsSnapshot()
    {
        return new()
        {
            PokeSO = PokeSO,
            Species = PokeSO.Species,
            Nickname = NickName,
            DexNo = PokeSO.DexNO,
            Level = Level,
            Gender = Gender,
            Ball = Ball,
            Shiny = false,
            Nature = Nature,
            Ability = Ability,
            Item = Item,

            SevereStatus = SevereConditionID.None,

            MoveSOs = Moves.ToList(),

            HP = GetCalculatedStat( Stat.HP ),
            Atk = GetCalculatedStat( Stat.Attack ),
            Def = GetCalculatedStat( Stat.Defense ),
            SpAtk = GetCalculatedStat( Stat.SpAttack ),
            SpDef = GetCalculatedStat( Stat.SpDefense ),
            Spe = GetCalculatedStat( Stat.Speed ),

            HPEV = HP_EVs,
            AtkEV = Atk_EVs,
            DefEV = Def_EVs,
            SpAtkEV = SpAtk_EVs,
            SpDefEV = SpDef_EVs,
            SpeEV = Spe_EVs,
            RemainingEffortPoints = RemainingEffortPoints,
        };
    }
}

[Serializable]
public class TrainerPokemonSaveData
{
    public int StadiumID;
    public string Species;
    public int Form;
    public string NickName;
    public int Level;
    public NatureID Nature;
    public AbilityID Ability;
    public string Item;
    public PokeBallType Ball;
    public int RemainingEffortPoints;
    public int HP_EVs;
    public int Atk_EVs;
    public int Def_EVs;
    public int SpAtk_EVs;
    public int SpDef_EVs;
    public int Spe_EVs;
    public List<string> ActiveMoves;
}
