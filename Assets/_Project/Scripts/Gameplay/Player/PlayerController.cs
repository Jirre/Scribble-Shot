using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Project.Gameplay
{
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private float _Speed;
        [SerializeField] private Vector2 _MovementBounds;
        
        [SerializeField] private InputActionReference _MovementInput;

        [SerializeField] private float _SkewAngle;
        [SerializeField] SpriteRenderer[] _Renderers;
        

        private void Update()
        {
            Movement();
        }

        private void Movement()
        {
            Vector2 delta = _MovementInput.action.ReadValue<Vector2>();
            foreach (SpriteRenderer r in _Renderers)
            {
                r.transform.rotation = Quaternion.Euler(0, 0, delta.x * _SkewAngle);
            }
            
            Vector2 position = transform.position;
            position += delta * _Speed * Time.deltaTime;
            position = new Vector2(Mathf.Clamp(position.x, -_MovementBounds.x, _MovementBounds.x), Mathf.Clamp(position.y, -_MovementBounds.y, _MovementBounds.y));
            
            transform.position = position;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(Vector2.zero, _MovementBounds * 2f);
        }
    }
}
