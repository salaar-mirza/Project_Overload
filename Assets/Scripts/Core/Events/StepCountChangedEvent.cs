namespace ProjectOverload.Core.Events
{
    // Fired by the CommandManager whenever the stack changes
    public struct StepCountChangedEvent
    {
        public int TotalSteps;
        public StepCountChangedEvent(int totalSteps) { TotalSteps = totalSteps; }
    }

    // Fired by MoveCommand.Undo() to tell the View to instantly refresh
    public struct GridStateRestoredEvent { }
}