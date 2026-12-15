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
