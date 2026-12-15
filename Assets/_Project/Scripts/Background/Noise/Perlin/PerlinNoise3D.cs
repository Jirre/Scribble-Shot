using JvLib.Utilities;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace JvLib.Generation.Noise
{
    public class PerlinNoise3D : ANoise<float[,,], float3, Vector3Int>
    {
        public PerlinNoise3D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence)
        {
        }

        public PerlinNoise3D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence, float pMinValue, float pMaxValue) : 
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

            Job job = new()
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
                float tx0 = pCoordinate.x - ix0;
                float ty0 = pCoordinate.y - iy0;
                float tz0 = pCoordinate.z - iz0;
                float tx1 = tx0 - 1f;
                float ty1 = ty0 - 1f;
                float tz1 = tz0 - 1f;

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
                float3 g000 = Grad3D(pHash[h00 + iz0] & GRADIENT_3D_SIZE);
                float3 g100 = Grad3D(pHash[h10 + iz0] & GRADIENT_3D_SIZE);
                float3 g010 = Grad3D(pHash[h01 + iz0] & GRADIENT_3D_SIZE);
                float3 g110 = Grad3D(pHash[h11 + iz0] & GRADIENT_3D_SIZE);
                float3 g001 = Grad3D(pHash[h00 + iz1] & GRADIENT_3D_SIZE);
                float3 g101 = Grad3D(pHash[h10 + iz1] & GRADIENT_3D_SIZE);
                float3 g011 = Grad3D(pHash[h01 + iz1] & GRADIENT_3D_SIZE);
                float3 g111 = Grad3D(pHash[h11 + iz1] & GRADIENT_3D_SIZE);

                float v000 = Dot(g000, tx0, ty0, tz0);
                float v100 = Dot(g100, tx1, ty0, tz0);
                float v010 = Dot(g010, tx0, ty1, tz0);
                float v110 = Dot(g110, tx1, ty1, tz0);
                float v001 = Dot(g001, tx0, ty0, tz1);
                float v101 = Dot(g101, tx1, ty0, tz1);
                float v011 = Dot(g011, tx0, ty1, tz1);
                float v111 = Dot(g111, tx1, ty1, tz1);

                float tx = Smooth(tx0);
                float ty = Smooth(ty0);
                float tz = Smooth(tz0);

                return MathUtility.FastLerp(
                    MathUtility.FastLerp(MathUtility.FastLerp(v000, v100, tx), MathUtility.FastLerp(v010, v110, tx), ty),
                    MathUtility.FastLerp(MathUtility.FastLerp(v001, v101, tx), MathUtility.FastLerp(v011, v111, tx), ty),
                    tz) * math.SQRT2;
            }
        }
    }
}