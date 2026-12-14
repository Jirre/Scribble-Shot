using JvLib.Utilities;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace JvLib.Generation.Noise
{
    public class ValueNoise3D : ANoise<float[,,], float3, Vector3Int>
    {
        public ValueNoise3D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence)
        {
        }

        public ValueNoise3D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence, float pMinValue, float pMaxValue) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence, pMinValue, pMaxValue)
        {
        }

        public override float[,,] CalcArray(float3 pCoordinate, Vector3Int pSize)
        {
            NativeArray<float> naResults = new(pSize.x * pSize.y * pSize.z, Allocator.TempJob);

            Job job = new Job
            {
                Results = naResults,
                Hash = Hash,
                Coordinate = pCoordinate,
                Width = pSize.x,
                Height = pSize.z,
                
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
                float rY = math.floor(index / Width);
                float rZ = math.floor(rY / Height);
                float3 rCoordinate = Coordinate + new float3(index % Width, rY % Height, rZ);
                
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

            private static float Calc(float3 pCoordinate, float pFrequency, NoiseHash pHash)
            {
                pCoordinate *= pFrequency;
                int ix0 = MathUtility.FastFloor(pCoordinate.x);
                int iy0 = MathUtility.FastFloor(pCoordinate.y);
                int iz0 = MathUtility.FastFloor(pCoordinate.z);
                float tx = pCoordinate.x - ix0;
                float ty = pCoordinate.y - iy0;
                float tz = pCoordinate.z - iz0;
                ix0 &= NoiseHash.MASK;
                iy0 &= NoiseHash.MASK;
                iz0 &= NoiseHash.MASK;
                int ix1 = ix0 + 1;
                int iy1 = iy0 + 1;
                int iz1 = iz0 + 1;

                int h0 = pHash[ix0];
                int h1 = pHash[ix1];
                int h00 = pHash[h0 + iy0];
                int h10 = pHash[h1 + iy0];
                int h01 = pHash[h0 + iy1];
                int h11 = pHash[h1 + iy1];
                int h000 = pHash[h00 + iz0];
                int h100 = pHash[h10 + iz0];
                int h010 = pHash[h01 + iz0];
                int h110 = pHash[h11 + iz0];
                int h001 = pHash[h00 + iz1];
                int h101 = pHash[h10 + iz1];
                int h011 = pHash[h01 + iz1];
                int h111 = pHash[h11 + iz1];

                tx = Smooth(tx);
                ty = Smooth(ty);
                tz = Smooth(tz);

                return MathUtility.FastLerp(
                    MathUtility.FastLerp(MathUtility.FastLerp(h000, h100, tx), MathUtility.FastLerp(h010, h110, tx), ty),
                    MathUtility.FastLerp(MathUtility.FastLerp(h001, h101, tx), MathUtility.FastLerp(h011, h111, tx), ty),
                    tz) * (2f / NoiseHash.MASK) - 1f;
            }
        }
    }
}
