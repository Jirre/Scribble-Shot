using JvLib.Utilities;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

namespace JvLib.Generation.Noise
{
    public class SimplexNoise1D : ASimplexNoise<float[], float, int>
    {
        public SimplexNoise1D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence)
        {
        }

        public SimplexNoise1D(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence, float pMinValue, float pMaxValue) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence, pMinValue, pMaxValue)
        {
        }

        public override float[] CalcArray(float pCoordinate, int pSize)
        {
            EnsureCalibrated();
            float[] result = Run(pCoordinate, pSize, SAMPLE_STEP);
            for (int i = 0; i < result.Length; i++)
                result[i] = Remap(result[i]);

            return result;
        }

        protected override float[] SampleCalibration() => Run(0f, CALIBRATION_SIZE_1D, GetCalibrationStep());

        private float[] Run(float pCoordinate, int pSize, float pStep)
        {
            NativeArray<float> naResults = new(pSize, Allocator.TempJob);

            Job job = new Job
            {
                Results = naResults,
                Hash = Hash,
                Coordinate = pCoordinate,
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
            [ReadOnly] public float Coordinate;
            [ReadOnly] public float Step;
            
            [ReadOnly] public float Frequency;
            [ReadOnly] public int Octaves;
            [ReadOnly] public float Lacunarity;
            [ReadOnly] public float Persistence;

            public void Execute(int index)
            {
                float rCoordinate = Coordinate + index * Step;
                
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

            private static float Calc(float pCoordinate, float pFrequency, NoiseHash pHash)
            {
                pCoordinate *= pFrequency;
                
                int ix = MathUtility.FastFloor(pCoordinate);
                float v = CalcPart(pCoordinate, ix, pHash);
                v += CalcPart(pCoordinate, ix + 1, pHash);
                return v;
            }

            private static float CalcPart(float pCoordinate, int pX, NoiseHash pHash)
            {
                float x = pCoordinate - pX;
                float f = 1f - x * x;
                float g = Grad1D(pHash[pX & NoiseHash.MASK] & GRADIENT_1D_SIZE);
                float v = g * x;
                return v * f * f * f * (64f / 27f);
            }
        }
    }
}
