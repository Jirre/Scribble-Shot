using JvLib.Utilities;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace JvLib.Generation.Noise
{
    public class SimplexNoise2D : ASimplexNoise<float[,], float2, Vector2Int>
    {
        public SimplexNoise2D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence)
        {
        }

        public SimplexNoise2D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence, float pMinValue, float pMaxValue) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence, pMinValue, pMaxValue)
        {
        }

        public override float[,] CalcArray(float2 pCoordinate, Vector2Int pSize)
        {
            NativeArray<float> naResults = new(pSize.x * pSize.y, Allocator.TempJob);

            Job job = new()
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
                float2 rCoordinate = Coordinate + new float2(index % Width, MathUtility.FastFloor((float)index / Width));
                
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

                Results[index] =  MathUtility.FastLerp(Min, Max, value * (1f / range) * 0.5f + 0.5f);
            }

            private static float Calc(float2 pCoordinate, float pFrequency, NoiseHash pHash)
            {
                pCoordinate *= pFrequency;
                float skew = (pCoordinate.x + pCoordinate.y) * TRIANGLES_TO_SQUARES;
                float sx = pCoordinate.x + skew;
                float sy = pCoordinate.y + skew;

                int ix = MathUtility.FastFloor(sx);
                int iy = MathUtility.FastFloor(sy);
                
                float v = CalcPart(pCoordinate, ix, iy, pHash);
                v += CalcPart(pCoordinate, ix + 1, iy + 1, pHash);
                if (sx - ix >= sy - iy)
                    v += CalcPart(pCoordinate, ix + 1, iy, pHash);
                else
                    v += CalcPart(pCoordinate, ix, iy + 1, pHash);

                return v * SCALE;
            }

            private static float CalcPart(float2 pCoordinate, int pX, int pY, NoiseHash pHash)
            {
                float unskew = (pX + pY) * SQUARES_TO_TRIANGLES;
                float x = pCoordinate.x - pX + unskew;
                float y = pCoordinate.y - pY + unskew;
                float f = .5f - x * x - y * y;

                if (!(f > 0f)) return 0f;
                
                float2 g = Grad2D(pHash[pHash[pX & NoiseHash.MASK] + pY & NoiseHash.MASK]);
                float v = Dot(g, x, y);

                return v * f * f * f;
            }

            private const float SCALE = 2916f * math.SQRT2 / 125f;
        }
    }
}
