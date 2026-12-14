using JvLib.Utilities;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

namespace JvLib.Generation.Noise
{
    public class PerlinNoise1D : ANoise<float[], float, int>
    {
        public PerlinNoise1D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence)
        {
        }

        public PerlinNoise1D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence, float pMinValue, float pMaxValue) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence, pMinValue, pMaxValue)
        {
        }

        public override float[] CalcArray(float pCoordinate, int pSize)
        {
            NativeArray<float> naResults = new(pSize, Allocator.TempJob);

            Job job = new Job
            {
                Results = naResults,
                Hash = Hash,
                Coordinate = pCoordinate,
                Frequency = Frequency,
                Octaves = Octaves,
                Lacunarity = Lacunarity,
                Persistence = Persistence,
                
                Min = MinValue,
                Max = MaxValue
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
            [ReadOnly] public float Coordinate;
            [ReadOnly] public float Frequency;
            [ReadOnly] public int Octaves;
            [ReadOnly] public float Lacunarity;
            [ReadOnly] public float Persistence;
            [ReadOnly] public float Min;
            [ReadOnly] public float Max;

            public void Execute(int index)
            {
                float rCoordinate = Coordinate + index;
                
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

                Results[index] = MathUtility.FastLerp(Min, Max, value * (1f / range) * .5f + .5f);
            }

            private static float Calc(float pCoordinate, float pFrequency, NoiseHash pHash)
            {
                pCoordinate *= pFrequency;
                
                int i0 = MathUtility.FastFloor(pCoordinate);
                float t0 = pCoordinate - i0;
                float t1 = t0 - 1f;
                
                i0 &= NoiseHash.MASK;
                int i1 = i0 + 1;

                float g0 = Grad1D(pHash[i0] & GRADIENT_1D_SIZE);
                float g1 = Grad1D(pHash[i1] & GRADIENT_1D_SIZE);

                float v0 = g0 * t0;
                float v1 = g1 * t1;

                float t = Smooth(t0);
                return MathUtility.FastLerp(v0, v1, t) * 2f;
            }
        }
    }
}
