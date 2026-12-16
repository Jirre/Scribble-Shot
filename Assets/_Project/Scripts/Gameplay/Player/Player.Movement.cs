using UnityEngine;
using UnityEngine.InputSystem;

namespace Project.Gameplay
{
    public partial class PlayerController //.Movement : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float _Speed;
        [SerializeField] private InputActionReference _MovementInput;
        
        private void MovementUpdate()
        {
            Vector2 delta = _MovementInput.action.ReadValue<Vector2>();
            foreach (SpriteRenderer r in _Renderers)
            {
                r.transform.rotation = Quaternion.Euler(0, 0, delta.x * _SkewAngle);
            }
            
            Vector2 position = transform.position;
            position += delta * _Speed * Time.deltaTime;
            position = new Vector2(
                Mathf.Clamp(position.x, Constants.PLAYER_BOUNDS.min.x, Constants.PLAYER_BOUNDS.max.x), 
                Mathf.Clamp(position.y, Constants.PLAYER_BOUNDS.min.y, Constants.PLAYER_BOUNDS.max.y));
            
            transform.position = position;
        }

        private void DrawMovementGizmos()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(Constants.PLAYER_BOUNDS.center, Constants.PLAYER_BOUNDS.size);
        }
    }
    
}
