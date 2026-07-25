using System.Collections.Generic;
using ProjectOverload.Core.Interfaces;
using ProjectOverload.Core.Services;
using ProjectOverload.Core.Events;
using UnityEngine;

namespace ProjectOverload.Core.Commands
{
    public class CommandManager : IService
    {
        // The stack acts as our deterministic history line (LIFO: Last In, First Out)
        private readonly Stack<ICommand> _commandHistory = new Stack<ICommand>();
        
        // Declare the dependency
        private readonly EventBus _eventBus;
        
        //Inject it via the constructor
        public CommandManager(EventBus eventBus)
        {
            _eventBus = eventBus;
        }
        
        // This easily tracks the Par Steps for your Star Rating system
        public int TotalSteps => _commandHistory.Count;

        public void ExecuteCommand(ICommand command)
        {
            if (command.Execute())
            {
                _commandHistory.Push(command);
                Debug.Log($"[CommandManager] Command executed. Total steps: {TotalSteps}");
                _eventBus.Publish(new StepCountChangedEvent(_commandHistory.Count));
            }
        }

        public void UndoLastCommand()
        {
            if (_commandHistory.Count > 0)
            {
                ICommand lastCommand = _commandHistory.Pop();
                lastCommand.Undo();
                
                Debug.Log($"[CommandManager] Command undone. Remaining steps: {TotalSteps}");
                _eventBus.Publish(new StepCountChangedEvent(_commandHistory.Count));

            }
            else
            {
                Debug.LogWarning("[CommandManager] No history to undo.");
                
            }
        }

        // Useful for when a level is restarted or a new level is loaded
        public void ClearHistory()
        {
            _commandHistory.Clear();
            
            if (_eventBus != null)
            {
                _eventBus.Publish(new StepCountChangedEvent(0));
            }
        }
    }
}