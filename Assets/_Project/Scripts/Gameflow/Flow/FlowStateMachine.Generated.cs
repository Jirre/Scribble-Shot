using JvLib.StateMachine;

namespace Project.Gameflow
{
    ///////////////////////////////////////////////////////////////////////////
    // This code is generated. Do not modify manually.
    ///////////////////////////////////////////////////////////////////////////
    public partial class FlowStateMachine : StateMachine<FlowStates, FlowState, FlowStateMachine>
    {
        protected virtual void Awake()
        {
            Initialize();
        }
        protected void Initialize()
        {
            AddState<InitState>(FlowStates.Init);
            AddState<SplashScreenState>(FlowStates.SplashScreen);
            AddState<PlayerSelectState>(FlowStates.PlayerSelect);
            AddState<InitGameState>(FlowStates.InitGame);
            AddState<GameplayState>(FlowStates.Gameplay);
            AddState<GameOverState>(FlowStates.GameOver);

            CreateTransition(FlowStates.Init, FlowStates.SplashScreen);
            CreateTransition(FlowStates.SplashScreen, FlowStates.PlayerSelect);
            CreateTransition(FlowStates.PlayerSelect, FlowStates.SplashScreen);
            CreateTransition(FlowStates.PlayerSelect, FlowStates.InitGame);
            CreateTransition(FlowStates.InitGame, FlowStates.Gameplay);
            CreateTransition(FlowStates.Gameplay, FlowStates.GameOver);
            CreateTransition(FlowStates.GameOver, FlowStates.InitGame);
            CreateTransition(FlowStates.GameOver, FlowStates.SplashScreen);
            SetStartState(FlowStates.Init);
            EnterStartState();
        }
    }

    public enum FlowStates
    {
        Init,
        SplashScreen,
        PlayerSelect,
        InitGame,
        Gameplay,
        GameOver,
    }
}
