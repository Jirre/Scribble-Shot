using JvLib.Utilities;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace JvLib.Generation.Noise
{
    public class SimplexNoise3D : ASimplexNoise<float[,,], float3, Vector3Int>
    {
        public SimplexNoise3D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence)
        {
        }

        public SimplexNoise3D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence, float pMinValue, float pMaxValue) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence, pMinValue, pMaxValue)
        {
        }

        public override float[,,] CalcArray(float3 pCoordinate, Vector3Int pSize)
        {
            NativeArray<float> naResults = new(pSize.x * pSize.y, Allocator.TempJob);

            Job job = new()
            {
                Results = naResults,
                Hash = Hash,
                Coordinate = pCoordinate,
                Width = pSize.x,
                Height = pSize.y,
                
                Frequency = Frequency,
                Octaves = Octaves,
                Lacunarity = Lacunarity,
                Persistence = Persistence,
                
                Min = MinValue,
                Max = MaxValue
            };

            JobHandle handle = job.Schedule(naResults.Length, 1);
            handle.Complete();

            float[,,] result = new float[pSize.x, pSize.y, pSize.z];
            for (int i = 0; i < naResults.Length; i++)
            {
                int ix = i % pSize.x;
                int iy = Mathf.FloorToInt((float) i / pSize.x);
                int iz = Mathf.FloorToInt((float) i / (pSize.x * pSize.y));
                
                result[ix, iy, iz] = naResults[i];
            }
            naResults.Dispose();

            return result;
        }
        
        [BurstCompile]
        private struct Job : IJobParallelFor
        {
            [WriteOnly] public NativeArray<float> Results;

            [ReadOnly] public NoiseHash Hash;
            [ReadOnly] public float3 Coordinate;
            [ReadOnly] public float Width;
            [ReadOnly] public float Height;
            
            [ReadOnly] public float Frequency;
            [ReadOnly] public int Octaves;
            [ReadOnly] public float Lacunarity;
            [ReadOnly] public float Persistence;
            
            [ReadOnly] public float Min;
            [ReadOnly] public float Max;

            public void Execute(int index)
            {
                float3 rCoordinate = Coordinate + new float3(
                    index % Width, 
                    MathUtility.FastFloor((float)index / Width) % Height,
                    MathUtility.FastFloor((float)index / (Width * Height)));
                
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

                Results[index] = MathUtility.FastLerp(Min, Max, value * (1f / range) * 0.5f + .5f);
            }

            private static float Calc(float3 pCoordinate, float pFrequency, NoiseHash pHash)
            {
                pCoordinate *= pFrequency;
                float skew = (pCoordinate.x + pCoordinate.y) * TRIANGLES_TO_SQUARES;
                float sx = pCoordinate.x + skew;
                float sy = pCoordinate.y + skew;
                float sz = pCoordinate.z + skew;

                int ix = MathUtility.FastFloor(sx);
                int iy = MathUtility.FastFloor(sy);
                int iz = MathUtility.FastFloor(sz);

                float v = CalcPart(pCoordinate, ix, iy, iz, pHash);
                v += CalcPart(pCoordinate, ix + 1, iy + 1, iz + 1, pHash);
                
                float x = sx - ix;
                float y = sy - iy;
                float z = sz - iz;
                if (x >= y)
                {
                    if (x >= z)
                    {
                        v += CalcPart(pCoordinate, ix + 1, iy, iz, pHash);
                        if (y >= z) v += CalcPart(pCoordinate, ix + 1, iy + 1, iz, pHash);
                        else v += CalcPart(pCoordinate, ix + 1, iy, iz + 1, pHash);
                    }
                    else
                    {
                        v += CalcPart(pCoordinate, ix, iy, iz + 1, pHash);
                        v += CalcPart(pCoordinate, ix + 1, iy, iz + 1, pHash);
                    }
                }
                else
                {
                    if (y >= z)
                    {
                        v += CalcPart(pCoordinate, ix, iy + 1, iz, pHash);
                        if (x >= z) v += CalcPart(pCoordinate, ix + 1, iy + 1, iz, pHash);
                        else v += CalcPart(pCoordinate, ix + 1, iy, iz + 1, pHash);
                    }
                    else
                    {
                        v += CalcPart(pCoordinate, ix, iy, iz + 1, pHash);
                        v += CalcPart(pCoordinate, ix, iy + 1, iz + 1, pHash);
                    }
                }

                return v * SCALE;
            }

            private static float CalcPart(float3 pCoordinate, int pX, int pY, int pZ, NoiseHash pHash)
            {
                float unskew = (pX + pY) * SQUARES_TO_TRIANGLES;
                float x = pCoordinate.x - pX + unskew;
                float y = pCoordinate.y - pY + unskew;
                float z = pCoordinate.z - pZ + unskew;
                float f = .5f - x * x - y * y - z * z;

                if (f <= 0f) return 0f;

                float3 g = SimplexGrad3D(pHash[pHash[pHash[pX & NoiseHash.MASK] + pY & NoiseHash.MASK] + pZ & NoiseHash.MASK] & SIMPLEX_GRADIENT_3D_MASK);
                float v = Dot(g, x, y, z);
                
                return v * f * f * f;
            }

            private static readonly float SCALE = 8192f * math.sqrt(3f) / 375f;
        }
    }
}
