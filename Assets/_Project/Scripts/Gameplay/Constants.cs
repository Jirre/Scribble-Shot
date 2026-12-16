using UnityEngine;

namespace Project.Gameplay
{
    public static class Constants
    {
        public static readonly Bounds PLAYER_BOUNDS = 
            new Bounds(Vector2.zero, new Vector2(27f, 14f));
        
        public static readonly Bounds DESPAWN_BOUNDS = 
            new Bounds(Vector2.zero, new Vector3(40f, 20f));
    }
}
