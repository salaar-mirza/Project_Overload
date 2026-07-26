using System.Collections.Generic;
using ProjectOverload.Core.Interfaces;
using ProjectOverload.Core.Services;
using ProjectOverload.Core.Events;
using UnityEngine;

namespace ProjectOverload.Core.Commands
{
    public class CommandManager : IService
    {
        // The history of executed commands for the Undo stack.
        private readonly Stack<ICommand> _commandHistory = new Stack<ICommand>();
        
        private readonly EventBus _eventBus;
        
        public CommandManager(EventBus eventBus)
        {
            _eventBus = eventBus;
        }
        
        // Tracks total moves made, used for star ratings.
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

        // Clears the command history, called on level restart or load.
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