namespace ProjectOverload.Core.Interfaces
{
    public interface ICommand
    {
        bool Execute();
        void Undo();
    }
}