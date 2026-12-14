using Unity.Mathematics;
using UnityEngine;

namespace JvLib.Generation.Noise
{
    public abstract class ASimplexNoise<TResult, TFloat, TInt> : ANoise<TResult, TFloat, TInt>
    {
        public ASimplexNoise(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence)
        {
        }

        public ASimplexNoise(NoiseHash pHash, float pFrequency, int pOctaves, float pLacunarity, float pPersistence, float pMinValue, float pMaxValue) : 
            base(pHash, pFrequency, pOctaves, pLacunarity, pPersistence, pMinValue, pMaxValue)
        {
        }
        
        protected static float3 SimplexGrad3D(int pV)
        {
            int v = pV & SIMPLEX_GRADIENT_3D_MASK;
            
            float f0 = (v & 1) != 0 ? -1f : 1f;
            float f1 = (v & 2) != 0 ? -1f : 1f;
            float f2 = (v & 4) != 0 ? -1f : 1f;

            if ((v & 15) >= 12)
            {
                return math.normalize((v & 16) == 0 ? 
                    new float3(f0, f1, f2) : 
                    new float3(-f0, -f1, -f2));
            }

            if ((v & 8) != 0)
                return new float3(f0, f1, 0);
            if ((v & 4) != 0)
                return new float3(f0, 0f, f1);
            return new float3(0f, f0, f1);
        }
        
        protected const int SIMPLEX_GRADIENT_3D_MASK = 31;

        protected static readonly float SQUARES_TO_TRIANGLES = (3f - math.sqrt(3f)) / 6f;
        protected static readonly float TRIANGLES_TO_SQUARES = (math.sqrt(3f) - 1f) / 2f;
    }
}
