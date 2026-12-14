namespace Project.Gameflow
{
    ///////////////////////////////////////////////////////////////////////////
    // Generated transitions for this state
    ///////////////////////////////////////////////////////////////////////////
    public partial class GameplayState
    {
        protected void TransitionToGameOverState()
        {
            StateMachine.TransitionTo(FlowStates.GameOver);
        }
    }
}
