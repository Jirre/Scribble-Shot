using JvLib.Utilities;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace JvLib.Generation.Noise
{
    public class ValueNoise2D : ANoise<float[,], float2, Vector2Int>
    {
        public ValueNoise2D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence)
        {
        }

        public ValueNoise2D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence, float pMinValue, float pMaxValue) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence, pMinValue, pMaxValue)
        {
        }

        public override float[,] CalcArray(float2 pCoordinate, Vector2Int pSize)
        {
            NativeArray<float> naResults = new(pSize.x * pSize.y, Allocator.TempJob);

            Job job = new Job
            {
                Results = naResults,
                Hash = Hash,
                Coordinate = pCoordinate,
                Width = pSize.x,
                
                Frequency = Frequency,
                Octaves = Octaves,
                Lacunarity = Lacunarity,
                Persistence = Persistence,
                
                Min = MinValue,
                Max = MaxValue
            };
            
            JobHandle handle = job.Schedule(naResults.Length, 1);
            handle.Complete();

            float[,] result = new float[pSize.x, pSize.y];
            for (int i = 0; i < naResults.Length; i++)
            {
                int ix = i % pSize.x;
                int iy = Mathf.FloorToInt((float) i / pSize.x);
                
                result[ix, iy] = naResults[i];
            }
            naResults.Dispose();

            return result;
        }
        
        [BurstCompile]
        private struct Job : IJobParallelFor
        {
            [WriteOnly] public NativeArray<float> Results;

            [ReadOnly] public NoiseHash Hash;
            [ReadOnly] public float2 Coordinate;
            [ReadOnly] public float Width;
            [ReadOnly] public float Frequency;
            [ReadOnly] public int Octaves;
            [ReadOnly] public float Lacunarity;
            [ReadOnly] public float Persistence;
            [ReadOnly] public float Min;
            [ReadOnly] public float Max;

            public void Execute(int index)
            {
                float rY = math.floor(index / Width);
                float2 rCoordinate = Coordinate + new float2(index % Width, rY);
                
                float value = Calc(rCoordinate, Frequency, Hash);
                float amplitude = 1f;
                float range = 1f;
                float frequency = Frequency;
                for (int octave = 1; octave < Octaves; octave++)
                {
                    frequency *= Lacunarity;
                    amplitude *= Persistence;
                    range += amplitude;
                    value += Calc(rCoordinate, frequency, Hash) * amplitude;
                }

                Results[index] = MathUtility.FastLerp(Min, Max, value * (1f / range));
            }

            private static float Calc(float2 pCoordinate, float pFrequency, NoiseHash pHash)
            {
                pCoordinate *= pFrequency;
                
                int ix0 = MathUtility.FastFloor(pCoordinate.x);
                int iy0 = MathUtility.FastFloor(pCoordinate.y);
                float tx = pCoordinate.x - ix0;
                float ty = pCoordinate.y - iy0;
                ix0 &= NoiseHash.MASK;
                iy0 &= NoiseHash.MASK;
                int ix1 = ix0 + 1;
                int iy1 = iy0 + 1;

                int h0 = pHash[ix0];
                int h1 = pHash[ix1];
                int h00 = pHash[h0 + iy0];
                int h10 = pHash[h1 + iy0];
                int h01 = pHash[h0 + iy1];
                int h11 = pHash[h1 + iy1];

                tx = Smooth(tx);
                ty = Smooth(ty);

                return MathUtility.FastLerp(
                           MathUtility.FastLerp(h00, h10, tx),
                           MathUtility.FastLerp(h01, h11, tx),
                           ty) * (2f / NoiseHash.MASK) - 1f;
            }
        }
    }
}
