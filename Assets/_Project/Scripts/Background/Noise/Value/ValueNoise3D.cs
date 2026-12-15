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
            EnsureCalibrated();
            float[] raw = Run(pCoordinate, pSize.x, pSize.y, pSize.z, SAMPLE_STEP);
            float[,,] result = new float[pSize.x, pSize.y, pSize.z];
            for (int i = 0; i < raw.Length; i++)
            {
                int ix = i % pSize.x;
                int iy = i / pSize.x % pSize.y;
                int iz = i / (pSize.x * pSize.y);
                result[ix, iy, iz] = Remap(raw[i]);
            }

            return result;
        }

        protected override float[] SampleCalibration() => Run(float3.zero, CALIBRATION_SIZE_3D, CALIBRATION_SIZE_3D, CALIBRATION_SIZE_3D, GetCalibrationStep());

        private float[] Run(float3 pCoordinate, int pWidth, int pHeight, int pDepth, float pStep)
        {
            NativeArray<float> naResults = new(pWidth * pHeight * pDepth, Allocator.TempJob);

            Job job = new Job
            {
                Results = naResults,
                Hash = Hash,
                Coordinate = pCoordinate,
                Width = pWidth,
                Height = pHeight,
                Step = pStep,
                
                Frequency = Frequency,
                Octaves = Octaves,
                Lacunarity = Lacunarity,
                Persistence = Persistence
            };
            
            JobHandle handle = job.Schedule(naResults.Length, 1);
            handle.Complete();

            float[] result = naResults.ToArray();
            naResults.Dispose();

            return result;
        }
        
        [BurstCompile]
        private struct Job : IJobParallelFor
        {
            [WriteOnly] public NativeArray<float> Results;
            [ReadOnly] public NoiseHash Hash;
            [ReadOnly] public float3 Coordinate;
            [ReadOnly] public int Width;
            [ReadOnly] public int Height;
            [ReadOnly] public float Step;
            
            [ReadOnly] public float Frequency;
            [ReadOnly] public int Octaves;
            [ReadOnly] public float Lacunarity;
            [ReadOnly] public float Persistence;

            public void Execute(int index)
            {
                float3 rCoordinate = Coordinate + new float3(
                    index % Width,
                    index / Width % Height,
                    index / (Width * Height)) * Step;
                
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

                Results[index] = value * (1f / range);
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
