using JvLib.Services;

namespace Project.Gameflow
{
    public partial class FlowStateMachine : IService
    {
        public bool IsServiceReady { get; private set; }

        private void Start()
        {
            ServiceLocator.Instance.Register(this);
            IsServiceReady = true;
            ServiceLocator.Instance.ReportInstanceReady(this);
        }

        private void OnDestroy()
        {
            ServiceLocator.Instance.Remove(this);
        }
    }
}
