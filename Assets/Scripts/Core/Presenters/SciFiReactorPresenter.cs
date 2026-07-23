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

        // Dependencies are provided via constructor injection.
        public SciFiReactorPresenter(EventBus eventBus, GridModel gridModel, CommandManager commandManager)
        {
            _eventBus = eventBus;
            _gridModel = gridModel;
            _commandManager = commandManager;
        }

        public void Initialize()
        {
            _eventBus.Subscribe<TryMoveEvent>(OnTryMove);
            _eventBus.Subscribe<LevelCompleteEvent>(OnLevelComplete);
            _eventBus.Subscribe<UndoRequestedEvent>(OnUndoRequested); // NEW
        }

        private void OnLevelComplete(LevelCompleteEvent evt)
        {
            // TODO: Connect this to a UI Manager to display a victory screen.
            Debug.Log("🎉 LEVEL COMPLETE! YOU SAVED THE REACTOR! 🎉");
        }
        
        private void OnTryMove(TryMoveEvent moveEvent)
        {
            Vector2Int directionVector = GetDirectionVector(moveEvent.MoveDirection);
            
            // The Presenter's role is to translate input events into executable commands.
            MoveCommand moveCommand = new MoveCommand(_gridModel, _eventBus, moveEvent.CurrentPosition, directionVector);
            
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
        
        
        private void OnUndoRequested(UndoRequestedEvent evt)
        {
            _commandManager.UndoLastCommand(); 
        }
        
        public void Cleanup()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<TryMoveEvent>(OnTryMove);
                _eventBus.Unsubscribe<LevelCompleteEvent>(OnLevelComplete);
                _eventBus.Unsubscribe<UndoRequestedEvent>(OnUndoRequested); 
            }
        }
    }
}