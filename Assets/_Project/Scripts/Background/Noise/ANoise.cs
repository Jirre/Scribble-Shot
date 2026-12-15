using Unity.Mathematics;

namespace JvLib.Generation.Noise
{
    public abstract class ANoise<TResult, TFloat, TInt>
    {
        private bool _isCalibrated;
        private float _calibrationMin;
        private float _calibrationMax;

        protected readonly NoiseHash Hash;       // Random Hash Map for generation
        protected readonly float Frequency;      // Period in which the data is sampled from
        protected readonly int Octaves;          // Levels of diminishing influence on the noise map
        protected readonly float Lacunarity;     // Spacing between each octave
        protected readonly float Persistence;    // Diminishing influence of each successive octave

        protected readonly float MinValue, MaxValue;

        /// <summary>
        /// Sets Generation Parameters of Noise generator
        /// </summary>
        /// <param name="pHash">Random Hash Map for generation</param>
        /// <param name="pFrequency">Period in which the data is sampled from</param>
        /// <param name="pOctaves">Levels of diminishing influence on the noise map</param>
        /// <param name="pLacunarity">Spacing between each octave</param>
        /// <param name="pPersistence">Diminishing influence of each successive octave</param>
        /// <remarks>Note: Octaves increase runtime by O(frequency ^ N)</remarks>
        public ANoise(
            NoiseHash pHash,
            float pFrequency,
            int pOctaves,
            float pLacunarity,
            float pPersistence)
        {
            Hash = pHash;
            Frequency = pFrequency;
            Octaves = pOctaves;
            Lacunarity = pLacunarity;
            Persistence = pPersistence;
            MinValue = 0f;
            MaxValue = 1f;
        }
        
        public ANoise(
            NoiseHash pHash,
            float pFrequency,
            int pOctaves,
            float pLacunarity,
            float pPersistence,
            float pMinValue,
            float pMaxValue)
        {
            Hash = pHash;
            Frequency = pFrequency;
            Octaves = pOctaves;
            Lacunarity = pLacunarity;
            Persistence = pPersistence;
            MinValue = pMinValue;
            MaxValue = pMaxValue;
        }

        public abstract TResult CalcArray(TFloat pCoordinate, TInt pSize);

        protected abstract float[] SampleCalibration();

        protected void EnsureCalibrated()
        {
            if (_isCalibrated) return;

            float[] samples = SampleCalibration();
            _calibrationMin = float.PositiveInfinity;
            _calibrationMax = float.NegativeInfinity;
            for (int i = 0; i < samples.Length; i++)
            {
                _calibrationMin = math.min(_calibrationMin, samples[i]);
                _calibrationMax = math.max(_calibrationMax, samples[i]);
            }

            if (samples.Length == 0)
            {
                _calibrationMin = 0f;
                _calibrationMax = 0f;
            }

            _isCalibrated = true;
        }

        protected float Remap(float pValue)
        {
            float range = _calibrationMax - _calibrationMin;
            if (math.abs(range) <= 1e-6f)
                return math.lerp(MinValue, MaxValue, 0.5f);

            float normalized = math.saturate((pValue - _calibrationMin) / range);
            return math.lerp(MinValue, MaxValue, normalized);
        }

        // Calibration only: spreads samples over many lattice cells to find the real output range.
        // Never use this for the actual output, it would break the spatial coherence of the noise.
        protected float GetCalibrationStep() => Frequency > 0f ? CALIBRATION_SPACING / Frequency : 1f;

        protected const float SAMPLE_STEP = 1f;

        protected const int CALIBRATION_SIZE_1D = 65536;
        protected const int CALIBRATION_SIZE_2D = 256;
        protected const int CALIBRATION_SIZE_3D = 40;
        private const float CALIBRATION_SPACING = 0.7548777f;

        protected static float Grad1D(int pV)
        {
            int x = pV & GRADIENT_1D_SIZE;
            return x != 0 ? -1f : 1f;
        }
        protected const int GRADIENT_1D_SIZE = 1;
        
        /*protected static readonly float[] GRADIENTS_1D =
        {
            -1f,
            1f
        };*/

        protected static float2 Grad2D(int pV)
        {
            int v = pV & GRADIENT_2D_SIZE;
            if ((v & 4) != 0)
            {
                return math.normalize(new float2(
                    (v & 1) != 0 ? -1f : 1f,
                    (v & 2) != 0 ? -1f : 1f));
            }
            return new float2(
                ((v & 1) != 0 ? -1 : 1) * ((v & 2) == 0 ? 1 : 0),
                ((v & 1) != 0 ? -1 : 1) * ((v & 2) != 0 ? 1 : 0));
        }
        protected const int GRADIENT_2D_SIZE = 7;

        /*protected static readonly float2[] GRADIENTS_2D =
        {
            new float2(1f, 0f),
            new float2(-1f, 0f),
            new float2(0f, 1f),
            new float2(0f, -1f),
            math.normalize(new float2(1f, 1f)),
            math.normalize(new float2(-1f, 1f)),
            math.normalize(new float2(1f, -1f)),
            math.normalize(new float2(-1f, -1f))
        };*/

        protected static float3 Grad3D(int pV)
        {
            int v = pV & GRADIENT_3D_SIZE;
            float f0 = (v & 1) != 0 ? -1f : 1f;
            float f1 = (v & 2) != 0 ? -1f : 1f;
            if ((v & 8) != 0)
                return new float3(f0, f1, 0);
            if ((v & 4) != 0)
                return new float3(f0, 0f, f1);
            return new float3(0f, f0, f1);
        }
        protected const int GRADIENT_3D_SIZE = 15;
        /*
        protected static readonly float3[] GRADIENTS_3D =
        {
            new(1f, 1f, 0f), new(-1f, 1f, 0f), // 0-4
            new(1f, -1f, 0f), new(-1f, -1f, 0f),
            new(1f, 0f, 1f), new(-1f, 0f, 1f), // 5-8
            new(1f, 0f, -1f), new(-1f, 0f, -1f),
            new(0f, 1f, 1f), new(0f, -1f, 1f), // 9-12
            new(0f, 1f, -1f), new(0f, -1f, -1f),

            new(1f, 1f, 0f), new(-1f, 1f, 0f), //13-16
            new(0f, -1f, 1f), new(0f, -1f, -1f),
        };*/

        protected static float Dot(float2 pValue, float pX, float pY) => 
            pValue.x * pX + pValue.y * pY;

        protected static float Dot(float3 pValue, float pX, float pY, float pZ) =>
            pValue.x * pX + pValue.y * pY + pValue.z * pZ;
        
        protected static float Smooth(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);
    }
}
