using JvLib.Generation.Noise;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Project.Background
{
    [RequireComponent(typeof(Tilemap))]
    public class BgChunk : MonoBehaviour
    {
        private Tilemap _tilemap;

        public void Generate(
            SimplexNoise2D pNoise,
            int pChunkSize,
            int pOffset,
            TileContext[] pTileContexts)
        {
            float2 start = new float2(0, pChunkSize * pOffset);
            
            float[,] noiseMap = pNoise.CalcArray(start, new Vector2Int(pChunkSize, pChunkSize));
            TileBase[] tiles = new TileBase[pChunkSize * pChunkSize];

            for (int y = 0; y < pChunkSize; y++)
            {
                for (int x = 0; x < pChunkSize; x++)
                {
                    float noiseValue = noiseMap[x, y];

                    foreach (TileContext context in pTileContexts)
                    {
                        if (!context.IsTile(noiseValue))
                            continue;

                        tiles[x + y * pChunkSize] = context.Tile;
                        break;
                    }
                }
            }

            BoundsInt bounds = new BoundsInt(
                0, 0, 0,
                pChunkSize, pChunkSize, 1
            );

            _tilemap.SetTilesBlock(bounds, tiles);
        }
    }
}
