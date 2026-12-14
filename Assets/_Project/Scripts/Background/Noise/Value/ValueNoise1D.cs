using JvLib.Utilities;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

namespace JvLib.Generation.Noise
{
    public class ValueNoise1D : ANoise<float[], float, int>
    {
        public ValueNoise1D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence)
        {
        }

        public ValueNoise1D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence, float pMinValue, float pMaxValue) : 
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

                Results[index] = MathUtility.FastLerp(Min, Max, value * (1f / range));
            }

            private static float Calc(float pCoordinate, float pFrequency, NoiseHash pHash)
            {
                pCoordinate *= pFrequency;
                
                int i0 = MathUtility.FastFloor(pCoordinate);
                float t = pCoordinate - i0;
                i0 &= NoiseHash.MASK;
                int i1 = i0 + 1;

                int h0 = pHash[i0];
                int h1 = pHash[i1];

                t = Smooth(t);
                return MathUtility.FastLerp(h0, h1, t) * (2f / NoiseHash.MASK) - 1f;
            }
        }
    }
}

