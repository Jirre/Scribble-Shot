
using System;
using JvLib.Generation.Noise;
using JvLib.Inspector;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Tilemaps;
using Random = System.Random;

namespace Project.Background
{
    public class BgManager : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private int _ChunkSize = 24;
        [SerializeField] private float _Speed = 2f;

        [Header("Generation")]
        [SerializeField] private TileContext[] _TileContexts;
        [SerializeField] private NoiseContext _NoiseContext;

        private Tilemap _tilemap;
        private SimplexNoise2D _noise;

        // Reusable buffers: no per-recycle allocations.
        private TileBase[] _tileBuffer;
        private TileBase[] _shiftBuffer;

        // Next global noise chunk to generate.
        private int _chunkIndex;

        private float _position;
        private Vector3 _baseTilemapPosition;

        private void Awake()
        {
            _tilemap = GetComponentInChildren<Tilemap>();

            if (_tilemap == null || _ChunkSize <= 0)
            {
                Debug.LogError("BgManager: Invalid Tilemap or chunk size.");
                enabled = false;
                return;
            }

            Random rnd = new Random();

            _noise = new SimplexNoise2D(
                NoiseHash.Generate(rnd.Next()),
                _NoiseContext.Frequency,
                _NoiseContext.Octaves,
                _NoiseContext.Lacunarity,
                _NoiseContext.Persistence, _NoiseContext.Min, _NoiseContext.Max
            );

            int bufferSize = _ChunkSize * _ChunkSize;

            _tileBuffer = new TileBase[bufferSize];
            _shiftBuffer = new TileBase[bufferSize];

            // Keep the Tilemap's position as our scrolling origin.
            _baseTilemapPosition = _tilemap.transform.position;

            _baseTilemapPosition.x = -_ChunkSize * 0.5f;
            _baseTilemapPosition.y = -_ChunkSize;

            // Generate the initial two chunks.
            GenerateChunk(_chunkIndex++, 0);
            GenerateChunk(_chunkIndex++, _ChunkSize);

            UpdateTilemapPosition();
        }

        private void Update()
        {
            _position += _Speed * Time.deltaTime;

            while (_position >= _ChunkSize)
            {
                _position -= _ChunkSize;

                RecycleChunks();
            }

            UpdateTilemapPosition();
        }

        private void RecycleChunks()
        {
            // Move the top chunk into the bottom chunk's position.
            ShiftChunk(_ChunkSize, 0);

            // Generate genuinely new terrain in the top position.
            GenerateChunk(_chunkIndex++, _ChunkSize);
        }

        private void ShiftChunk(int pSourceY, int pDestinationY)
        {
            BoundsInt sourceBounds = new BoundsInt(
                0, pSourceY, 0,
                _ChunkSize, _ChunkSize, 1
            );

            BoundsInt destinationBounds = new BoundsInt(
                0, pDestinationY, 0,
                _ChunkSize, _ChunkSize, 1
            );

            // Read the existing top chunk into our reusable buffer.
            _tilemap.GetTilesBlockNonAlloc(
                sourceBounds,
                _shiftBuffer
            );

            // Copy it into the bottom chunk's position.
            _tilemap.SetTilesBlock(
                destinationBounds,
                _shiftBuffer
            );

            // Clear the old top chunk.
            ClearChunk(pSourceY);
        }

        private void GenerateChunk(int pNoiseOffset, int pTilemapY)
        {
            float2 start = new float2(
                0,
                _ChunkSize * pNoiseOffset
            );

            float[,] noiseMap = _noise.CalcArray(
                start,
                new Vector2Int(_ChunkSize, _ChunkSize)
            );

            Array.Clear(_tileBuffer, 0, _tileBuffer.Length);

            for (int y = 0; y < _ChunkSize; y++)
            {
                for (int x = 0; x < _ChunkSize; x++)
                {
                    float noiseValue = noiseMap[x, y];

                    foreach (TileContext context in _TileContexts)
                    {
                        if (!context.IsTile(noiseValue))
                            continue;

                        _tileBuffer[x + y * _ChunkSize] = context.Tile;
                        break;
                    }
                }
            }

            BoundsInt bounds = new BoundsInt(
                0, pTilemapY, 0,
                _ChunkSize, _ChunkSize, 1
            );

            _tilemap.SetTilesBlock(bounds, _tileBuffer);
        }

        private void ClearChunk(int pTilemapY)
        {
            Array.Clear(_tileBuffer, 0, _tileBuffer.Length);

            BoundsInt bounds = new BoundsInt(
                0, pTilemapY, 0,
                _ChunkSize, _ChunkSize, 1
            );

            _tilemap.SetTilesBlock(bounds, _tileBuffer);
        }

        private void UpdateTilemapPosition()
        {
            _tilemap.transform.position = new Vector3(- _ChunkSize * 0.5f, _ChunkSize * -0.5f - _position);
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
            _Condition == ECondition.LessThan
                ? pValue < _Value
                : pValue > _Value;
    }
}
