namespace ProjectOverload.Core.Events
{
    public struct GameStartedEvent
    {
        public int LevelNumber;
        
        public GameStartedEvent(int levelNumber)
        {
            LevelNumber = levelNumber;
        }
    }
    
    public struct GameResetEvent { }
    
    public struct NextLevelRequestedEvent { }
    
    public struct AllLevelsCompletedEvent { }
    
    public struct RestartLevelRequestedEvent { }
    
    public struct NewGameRequestedEvent { }
}