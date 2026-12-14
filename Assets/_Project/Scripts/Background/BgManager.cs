using System;
using JvLib.Generation.Noise;
using UnityEngine;
using UnityEngine.Tilemaps;
using Random = System.Random;

namespace Project.Background
{
    public class BgManager : MonoBehaviour
    {
        [SerializeField] private TileContext[] _TileContexts;
        [SerializeField] private NoiseContext _NoiseContext;
        private SimplexNoise2D _noise;

        private void Awake()
        {
            Random rnd = new Random();
            _noise = new SimplexNoise2D(NoiseHash.Generate(rnd.Next()), _NoiseContext.Frequency, _NoiseContext.Octaves, _NoiseContext.Lacunarity, _NoiseContext.Persistence);
        }
    }
    
    [Serializable]
    public class NoiseContext
    {
        [SerializeField] private float _Frequency;
        [SerializeField] private int _Octaves;
        [SerializeField] private float _Lacunarity;
        [SerializeField] private float _Persistence;
        
        [SerializeField] private float _Min;
        [SerializeField] private float _Max;
        
        public float Min => _Min;
        public float Max => _Max;
        
        public float Frequency => _Frequency;
        public int Octaves => _Octaves;
        public float Lacunarity => _Lacunarity;
        public float Persistence => _Persistence;
    }

    [Serializable]
    public class TileContext
    {
        public enum ECondition
        {
            LessThan,
            GreaterThan
        }
        
        [SerializeField] private TileBase _Tile;
        [SerializeField] private ECondition _Condition;
        [SerializeField] private float _Value;
        
        public TileBase Tile => _Tile;
        
        public bool IsTile(float pValue) => 
            _Condition == ECondition.LessThan ? 
                pValue < _Value : 
                pValue > _Value;
    }
}
