using UnityEngine;

namespace Project.Gameplay
{
    public partial class PlayerController : MonoBehaviour
    {
        [Header("Rendering")]
        [SerializeField] private float _SkewAngle;
        [SerializeField] SpriteRenderer[] _Renderers;

        private void Start()
        {
            ShootStart();
        }

        private void Update()
        {
            MovementUpdate();
            ShootUpdate();
        }
        
        private void OnDrawGizmosSelected()
        {
            DrawMovementGizmos();
        }
    }
}
