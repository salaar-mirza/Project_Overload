using ProjectOverload.Core.Events;
using ProjectOverload.Core.Models;
using ProjectOverload.Core.Services;
using ProjectOverload.Core.Interfaces;
using ProjectOverload.Core.Data;
using UnityEngine;

namespace ProjectOverload.Core.Presenters
{
    /// <summary>
    /// Acts as the ruleset mediator between player input and the GridModel.
    /// Evaluates movement requests and enforces puzzle mechanics.
    /// </summary>
    public class SciFiReactorPresenter : IService
    {
        private EventBus _eventBus;
        private GridModel _gridModel;

        public void Initialize()
        {
            _eventBus = ServiceLocator.Get<EventBus>();
            _gridModel = ServiceLocator.Get<GridModel>();

            _eventBus.Subscribe<TryMoveEvent>(OnTryMove);
        }

        private void OnTryMove(TryMoveEvent moveEvent)
        {
            Vector2Int directionVector = GetDirectionVector(moveEvent.MoveDirection);
            Vector2Int targetPosition = moveEvent.CurrentPosition + directionVector;
            
            // 1. Ask the GridModel what is at the target coordinates
            CellType targetCellType = _gridModel.GetCell(targetPosition.x, targetPosition.y);

            // 2. Evaluate the ruleset based on the cell type
            switch (targetCellType)
            {
                case CellType.Wall:
                    Debug.Log($"[SciFiReactorPresenter] Move blocked. {targetPosition} is a Wall.");
                    break;
                
                case CellType.Empty:
                case CellType.Goal:
                    Debug.Log($"[SciFiReactorPresenter] Move valid. Moving to {targetPosition}.");
                    
                    // Identify what is actually moving
                    CellType movingCell = _gridModel.GetCell(moveEvent.CurrentPosition.x, moveEvent.CurrentPosition.y);
                    
                    // Update the core data state
                    _gridModel.MoveCell(moveEvent.CurrentPosition, targetPosition);
                    
                    // Notify the view layer to update visuals
                    _eventBus.Publish(new CellMovedEvent(moveEvent.CurrentPosition, targetPosition, movingCell));
                    break;
                
                case CellType.BlueCell:
                case CellType.RedCell:
                case CellType.GreenCell:
                    Debug.Log($"[SciFiReactorPresenter] Encountered {targetCellType} at {targetPosition}. Initiating push sequence.");
                    // TODO: Implement recursive push logic (checking the next cell over)
                    break;
            }
            
        }

        // Converts a Direction enum into a grid coordinate offset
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