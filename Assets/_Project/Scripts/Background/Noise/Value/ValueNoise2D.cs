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

            Job job = new Job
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
