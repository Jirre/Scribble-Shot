using JvLib.Pooling;
using JvLib.Pooling.Objects;
using UnityEngine;

namespace Project.Gameplay
{
    public struct BulletContext
    {
        public readonly float Direction;
        
        public BulletContext(float direction)
        {
            Direction = direction;
        }
    }
    
    public abstract class ABulletController : PooledObject, IOnPoolActivate
    {
        [SerializeField] private float _Speed;
        public float Speed
        {
            get => _Speed;
            set => _Speed = value;
        }
        public float Direction { get; protected set; }
        
        public virtual void OnActivate(params object[] pContexts)
        {
            if (pContexts[0] is not BulletContext context)
                return;
            
            Direction = context.Direction;
        }
        
        private void Update()
        {
            Movement();
        }

        protected virtual void Movement()
        {
            transform.position += new Vector3(Mathf.Cos(Direction), Mathf.Sin(Direction)) * Speed * Time.deltaTime;
            if (!Constants.DESPAWN_BOUNDS.Contains(transform.position))
                Deactivate();
        }
    }
}
