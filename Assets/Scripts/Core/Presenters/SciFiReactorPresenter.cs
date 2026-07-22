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
                    
                    if (TryPush(targetPosition, directionVector))
                    {
                        // The blocking cell successfully pushed out of the way, so the player can now move into the vacated space
                        CellType playerCell = _gridModel.GetCell(moveEvent.CurrentPosition.x, moveEvent.CurrentPosition.y);
                        _gridModel.MoveCell(moveEvent.CurrentPosition, targetPosition);
                        _eventBus.Publish(new CellMovedEvent(moveEvent.CurrentPosition, targetPosition, playerCell));
                        
                        // Check for reactions after the move is fully complete
                        if (playerCell == CellType.BlueCell)
                        {
                            CheckForReactions(targetPosition);
                        }
                        
                    }
                    else
                    {
                        Debug.Log("[SciFiReactorPresenter] Push failed. Path blocked.");
                    }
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
        
        // Recursively checks if a chain of cells can be pushed, and executes the moves back-to-front if successful.
        private bool TryPush(Vector2Int currentPosition, Vector2Int directionVector)
        {
            Vector2Int nextPosition = currentPosition + directionVector;
            CellType nextCellType = _gridModel.GetCell(nextPosition.x, nextPosition.y);

            // Base Case 1: The push is blocked by a wall
            if (nextCellType == CellType.Wall) return false;

            bool canPush = false;

            // Base Case 2: We found an empty space or a goal, meaning the chain can resolve
            if (nextCellType == CellType.Empty || nextCellType == CellType.Goal)
            {
                canPush = true;
            }
            // Recursive Case: We hit another cell, so we check if THAT cell can be pushed
            else if (nextCellType == CellType.BlueCell || nextCellType == CellType.RedCell || nextCellType == CellType.GreenCell)
            {
                canPush = TryPush(nextPosition, directionVector);
            }

            // If the chain ahead successfully resolved, execute this cell's move
            if (canPush)
            {
                CellType movingCell = _gridModel.GetCell(currentPosition.x, currentPosition.y);
                _gridModel.MoveCell(currentPosition, nextPosition);
                _eventBus.Publish(new CellMovedEvent(currentPosition, nextPosition, movingCell));
                
                return true;
            }

            return false;
        }
        
        
        // Checks if a Red cell is adjacent, and if so, triggers a blast clearing nearby walls.
        private void CheckForReactions(Vector2Int position)
        {
            // The four cardinal directions to check
            Vector2Int[] adjacentOffsets = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

            foreach (var offset in adjacentOffsets)
            {
                Vector2Int checkPos = position + offset;
                CellType cellAtPos = _gridModel.GetCell(checkPos.x, checkPos.y);

                if (cellAtPos == CellType.RedCell)
                {
                    Debug.Log($"[SciFiReactorPresenter] RedCell detected at {checkPos}. Initiating Blast Sequence!");
                    DetonateRedCell(checkPos);
                }
            }
        }

        // Clears obstacles around a Red cell and removes the Red cell itself.
        private void DetonateRedCell(Vector2Int redCellPosition)
        {
            Vector2Int[] blastOffsets = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
             
            foreach (var offset in blastOffsets)
            {
                Vector2Int blastPos = redCellPosition + offset;
                if (_gridModel.GetCell(blastPos.x, blastPos.y) == CellType.Wall) // Assuming Walls act as destructible obstacles for now
                {
                    _gridModel.ClearCell(blastPos.x, blastPos.y); // We need to add ClearCell to GridModel
                    _eventBus.Publish(new CellDestroyedEvent(blastPos));
                    Debug.Log($"[SciFiReactorPresenter] Obstacle destroyed at {blastPos}.");
                }
            }
             
            // Finally, destroy the Red Cell itself
            _gridModel.ClearCell(redCellPosition.x, redCellPosition.y);
            _eventBus.Publish(new CellDestroyedEvent(redCellPosition));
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