using JvLib.Utilities;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace JvLib.Generation.Noise
{
    public class PerlinNoise2D : ANoise<float[,], float2, Vector2Int>
    {
        public PerlinNoise2D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence)
        {
        }

        public PerlinNoise2D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence, float pMinValue, float pMaxValue) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence, pMinValue, pMaxValue)
        {
        }

        public override float[,] CalcArray(float2 pCoordinate, Vector2Int pSize)
        {
            EnsureCalibrated();
            float[] raw = Run(pCoordinate, pSize.x, pSize.y, SAMPLE_STEP);
            float[,] result = new float[pSize.x, pSize.y];
            for (int i = 0; i < raw.Length; i++)
            {
                int ix = i % pSize.x;
                int iy = i / pSize.x;
                result[ix, iy] = Remap(raw[i]);
            }

            return result;
        }

        protected override float[] SampleCalibration() => Run(float2.zero, CALIBRATION_SIZE_2D, CALIBRATION_SIZE_2D, GetCalibrationStep());

        private float[] Run(float2 pCoordinate, int pWidth, int pHeight, float pStep)
        {
            NativeArray<float> naResults = new(pWidth * pHeight, Allocator.TempJob);

            Job job = new()
            {
                Results = naResults,
                Hash = Hash,
                Coordinate = pCoordinate,
                Width = pWidth,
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
            [ReadOnly] public float2 Coordinate;
            [ReadOnly] public int Width;
            [ReadOnly] public float Step;
            [ReadOnly] public float Frequency;
            [ReadOnly] public int Octaves;
            [ReadOnly] public float Lacunarity;
            [ReadOnly] public float Persistence;

            public void Execute(int index)
            {
                float2 rCoordinate = Coordinate + new float2(index % Width, index / Width) * Step;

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
            
            private static float Calc(float2 pCoordinate, float pFrequency, NoiseHash pHash)
            {
                pCoordinate *= pFrequency;
            
                int ix0 = MathUtility.FastFloor(pCoordinate.x);
                int iy0 = MathUtility.FastFloor(pCoordinate.y);
                float tx0 = pCoordinate.x - ix0;
                float ty0 = pCoordinate.y - iy0;
                float tx1 = tx0 - 1f;
                float ty1 = ty0 - 1f;

                ix0 &= NoiseHash.MASK;
                iy0 &= NoiseHash.MASK;
                int ix1 = ix0 + 1;
                int iy1 = iy0 + 1;

                int h0 = pHash[ix0];
                int h1 = pHash[ix1];
                float2 g00 = Grad2D(pHash[h0 + iy0]);
                float2 g10 = Grad2D(pHash[h1 + iy0]);
                float2 g01 = Grad2D(pHash[h0 + iy1]);
                float2 g11 = Grad2D(pHash[h1 + iy1]);

                float v00 = Dot(g00, tx0, ty0);
                float v10 = Dot(g10, tx1, ty0);
                float v01 = Dot(g01, tx0, ty1);
                float v11 = Dot(g11, tx1, ty1);

                float tx = Smooth(tx0);
                float ty = Smooth(ty0);

                return MathUtility.FastLerp(
                    MathUtility.FastLerp(v00, v10, tx),
                    MathUtility.FastLerp(v01, v11, tx),
                    ty) * math.SQRT2;
            }
        }
    }
}
