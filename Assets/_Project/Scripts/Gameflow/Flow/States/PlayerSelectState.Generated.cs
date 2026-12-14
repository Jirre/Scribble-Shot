namespace Project.Gameflow
{
    ///////////////////////////////////////////////////////////////////////////
    // Generated transitions for this state
    ///////////////////////////////////////////////////////////////////////////
    public partial class PlayerSelectState
    {
        protected void TransitionToSplashScreenState()
        {
            StateMachine.TransitionTo(FlowStates.SplashScreen);
        }
        protected void TransitionToInitGameState()
        {
            StateMachine.TransitionTo(FlowStates.InitGame);
        }
    }
}
