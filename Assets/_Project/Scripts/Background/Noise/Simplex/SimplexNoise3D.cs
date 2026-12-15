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
                float skew = (pCoordinate.x + pCoordinate.y + pCoordinate.z) * F3;
                float sx = pCoordinate.x + skew;
                float sy = pCoordinate.y + skew;
                float sz = pCoordinate.z + skew;

                int ix = MathUtility.FastFloor(sx);
                int iy = MathUtility.FastFloor(sy);
                int iz = MathUtility.FastFloor(sz);

                float unskew = (ix + iy + iz) * G3;
                float x = pCoordinate.x - ix + unskew;
                float y = pCoordinate.y - iy + unskew;
                float z = pCoordinate.z - iz + unskew;

                int i1, j1, k1, i2, j2, k2;
                if (x >= y)
                {
                    if (y >= z)
                    {
                        i1 = 1; j1 = 0; k1 = 0;
                        i2 = 1; j2 = 1; k2 = 0;
                    }
                    else if (x >= z)
                    {
                        i1 = 1; j1 = 0; k1 = 0;
                        i2 = 1; j2 = 0; k2 = 1;
                    }
                    else
                    {
                        i1 = 0; j1 = 0; k1 = 1;
                        i2 = 1; j2 = 0; k2 = 1;
                    }
                }
                else
                {
                    if (y >= z)
                    {
                        if (x >= z)
                        {
                            i1 = 0; j1 = 1; k1 = 0;
                            i2 = 1; j2 = 1; k2 = 0;
                        }
                        else
                        {
                            i1 = 0; j1 = 1; k1 = 0;
                            i2 = 0; j2 = 1; k2 = 1;
                        }
                    }
                    else
                    {
                        i1 = 0; j1 = 0; k1 = 1;
                        i2 = 0; j2 = 1; k2 = 1;
                    }
                }

                float v = CalcPart(pCoordinate, ix, iy, iz, pHash);
                v += CalcPart(pCoordinate, ix + i1, iy + j1, iz + k1, pHash);
                v += CalcPart(pCoordinate, ix + i2, iy + j2, iz + k2, pHash);
                v += CalcPart(pCoordinate, ix + 1, iy + 1, iz + 1, pHash);

                return v * SCALE;
            }

            private static float CalcPart(float3 pCoordinate, int pX, int pY, int pZ, NoiseHash pHash)
            {
                float unskew = (pX + pY + pZ) * G3;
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
            private const float F3 = 1f / 3f;
            private const float G3 = 1f / 6f;
        }
    }
}
