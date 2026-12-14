namespace Project.Gameflow
{
    ///////////////////////////////////////////////////////////////////////////
    // Generated transitions for this state
    ///////////////////////////////////////////////////////////////////////////
    public partial class GameOverState
    {
        protected void TransitionToInitGameState()
        {
            StateMachine.TransitionTo(FlowStates.InitGame);
        }
        protected void TransitionToSplashScreenState()
        {
            StateMachine.TransitionTo(FlowStates.SplashScreen);
        }
    }
}
