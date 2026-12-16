using UnityEngine;
using UnityEngine.InputSystem;
using JvLib.Pooling.Data.Objects;
using JvLib.Pooling.Objects;
using JvLib.Services;

namespace Project.Gameplay
{
    public partial class PlayerController //.Shoot
    {
        [Header("Shooting")] 
        [SerializeField] private PooledObjectConfig _BulletPool;
        private ObjectPool _bulletPool;
        [SerializeField] private Transform[] _BulletOrigins;
        [SerializeField] private InputActionReference _ShootInput;
        [SerializeField] private float _ShootCooldown = 0.25f;
        private float _shootCooldownTimer = 0;

        private void ShootStart()
        {
            _bulletPool = Svc.ObjectPools.GetPool(_BulletPool);
        }
        
        private void ShootUpdate()
        {
            if (_ShootInput.action.IsPressed())
            {
                _shootCooldownTimer -= Time.deltaTime;
                if (_shootCooldownTimer > 0)
                    return;
                
                _shootCooldownTimer = _ShootCooldown;
                foreach (Transform origin in _BulletOrigins)
                {
                    _bulletPool.Activate(origin.position, Quaternion.identity, new BulletContext(Mathf.PI * 0.5f));
                }
            }
            else
            {
                _shootCooldownTimer = 0;
            }
        }
    }
}
