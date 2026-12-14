namespace Project.Gameflow
{
    ///////////////////////////////////////////////////////////////////////////
    // Generated transitions for this state
    ///////////////////////////////////////////////////////////////////////////
    public partial class SplashScreenState
    {
        protected void TransitionToPlayerSelectState()
        {
            StateMachine.TransitionTo(FlowStates.PlayerSelect);
        }
    }
}
