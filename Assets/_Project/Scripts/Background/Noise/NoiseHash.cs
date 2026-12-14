using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;

namespace JvLib.Generation.Noise
{
    public struct NoiseHash : IDisposable
    {
        private NativeArray<int> _hash;
        public int this[int i] => _hash[i];
        
        public const byte MASK = 255;

        private NoiseHash(int[] pHash)
        {
            _hash = new NativeArray<int>(pHash, Allocator.Persistent);
        }

        public static NoiseHash Generate(int pSeed)
        {
            Random gen = new(pSeed);

            IEnumerable<int> list = Enumerable.Range(0, MASK + 1).Select(x => x & MASK);
            List<int> shuffled = list.Shuffle(gen).ToList();
            shuffled.AddRange(shuffled);
            
            return new NoiseHash(shuffled.ToArray());
        }

        public void Dispose()
        {
            _hash.Dispose();
        }
    }
}
