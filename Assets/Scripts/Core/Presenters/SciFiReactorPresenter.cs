using ProjectOverload.Core.Events;
using ProjectOverload.Core.Models;
using ProjectOverload.Core.Services;
using ProjectOverload.Core.Commands; 
using ProjectOverload.Core.Data;
using UnityEngine;

namespace ProjectOverload.Core.Presenters
{
    public class SciFiReactorPresenter
    {
        private readonly EventBus _eventBus;
        private readonly GridModel _gridModel;
        private readonly CommandManager _commandManager;

        // Constructor Injection: The Bootstrapper will pass these in.
        public SciFiReactorPresenter(EventBus eventBus, GridModel gridModel, CommandManager commandManager)
        {
            _eventBus = eventBus;
            _gridModel = gridModel;
            _commandManager = commandManager;
        }

        public void Initialize()
        {
            _eventBus.Subscribe<TryMoveEvent>(OnTryMove);
        }

        private void OnTryMove(TryMoveEvent moveEvent)
        {
            Vector2Int directionVector = GetDirectionVector(moveEvent.MoveDirection);
            
            // The Presenter no longer calculates rules. It just creates the command.
            MoveCommand moveCommand = new MoveCommand(_gridModel, _eventBus, moveEvent.CurrentPosition, directionVector);
            
            // Pass the command to the manager to execute and store in the Undo stack
            _commandManager.ExecuteCommand(moveCommand);
        }

        private Vector2Int GetDirectionVector(Direction dir)
        {
            switch (dir)
            {
                case Direction.Up: return new Vector2Int(0, 1);
                case Direction.Down: return new Vector2Int(0, -1);
                case Direction.Left: return new Vector2Int(-1, 0);
                case Direction.Right: return new Vector2Int(1, 0);
                default: return Vector2Int.zero;
            }
        }
        
        public void Cleanup()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<TryMoveEvent>(OnTryMove);
            }
        }
    }
}