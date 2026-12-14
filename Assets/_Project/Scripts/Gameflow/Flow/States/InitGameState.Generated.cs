namespace Project.Gameflow
{
    ///////////////////////////////////////////////////////////////////////////
    // Generated transitions for this state
    ///////////////////////////////////////////////////////////////////////////
    public partial class InitGameState
    {
        protected void TransitionToGameplayState()
        {
            StateMachine.TransitionTo(FlowStates.Gameplay);
        }
    }
}
