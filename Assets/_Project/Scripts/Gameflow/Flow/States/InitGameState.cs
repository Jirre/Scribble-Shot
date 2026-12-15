using System.Collections;
using JvLib.Routines;
using JvLib.Services;

namespace Project.Gameflow
{
    public partial class InitGameState : FlowState
    {
        protected override void OnEnter(FlowStates pPrevious)
        {
            base.OnEnter(pPrevious);

            Routine.Start(LoadDependencies());
        }
        
        private IEnumerator LoadDependencies()
        {
            yield return Svc.Ref.Window.WaitForInstanceReadyAsync();
            yield return new WaitForRealSeconds(0.1f);
            
            yield return Svc.Ref.Audio.WaitForInstanceReadyAsync();
            Svc.Audio.Initialize();
            
            StateMachine.TransitionTo(FlowStates.SplashScreen);
        }
    }
}
