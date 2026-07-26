using System.Collections.Generic;
using UnityEngine;
using ProjectOverload.Core.Interfaces;
using ProjectOverload.Core.Models;
using ProjectOverload.Core.Services;
using ProjectOverload.Core.Data;
using ProjectOverload.Core.Events;

namespace ProjectOverload.Core.Commands
{
    public class MoveCommand : ICommand
    {
        private readonly GridModel _gridModel;
        private readonly EventBus _eventBus;
        
        private readonly Vector2Int _startPos;
        private readonly Vector2Int _direction;

        // Stores the original state of any cells that are modified, for the Undo operation.
        private readonly Dictionary<Vector2Int, CellType> _previousState = new Dictionary<Vector2Int, CellType>();
        private bool _wasSuccessfullyExecuted = false; // Prevents Undo from running on a command that failed to execute.

        public MoveCommand(GridModel gridModel, EventBus eventBus, Vector2Int startPos, Vector2Int direction)
        {
            _gridModel = gridModel;
            _eventBus = eventBus;
            _startPos = startPos;
            _direction = direction;
        }

        public bool Execute()
        {
            Vector2Int targetPos = _startPos + _direction;
            CellType targetCell = _gridModel.GetCell(targetPos.x, targetPos.y);

            // Move is blocked by a wall.
            if (targetCell == CellType.Wall) return false;

            // Case 1: Moving into an empty or goal space.
            if (targetCell == CellType.Empty || targetCell == CellType.Goal)
            {
                SaveState(_startPos);
                SaveState(targetPos);
                
                CellType playerCell = _gridModel.GetCell(_startPos.x, _startPos.y);
                _gridModel.MoveCell(_startPos, targetPos);
                _eventBus.Publish(new CellMovedEvent(_startPos, targetPos, playerCell));
                
                _wasSuccessfullyExecuted = true;
                return true; 
            }
            // Case 2: Attempting to push a block.
            else if (targetCell == CellType.BlueCell || targetCell == CellType.RedCell || targetCell == CellType.GreenCell)
            {
                if (TryPush(targetPos, _direction))
                {
                    SaveState(_startPos);
                    SaveState(targetPos);
                    
                    CellType playerCell = _gridModel.GetCell(_startPos.x, _startPos.y);
                    _gridModel.MoveCell(_startPos, targetPos);
                    _eventBus.Publish(new CellMovedEvent(_startPos, targetPos, playerCell));

                    _wasSuccessfullyExecuted = true;

                    if (targetCell == CellType.BlueCell)
                    {
                        Vector2Int newBluePos = targetPos + _direction;
                        CheckForReactionsAndKnockback(newBluePos, targetPos); 
                    }
                    return true;
                }
            }
            return false;
        }

        public void Undo()
        {
            if (!_wasSuccessfullyExecuted) return;

            // Restore the grid to its state before the command was executed.
            foreach (var kvp in _previousState)
            {
                _gridModel.SetCell(kvp.Key.x, kvp.Key.y, kvp.Value);
            }
            
            // A full redraw is simpler than reversing animations for complex chain reactions.
            _eventBus.Publish(new GridStateRestoredEvent());
        }

        // Records a cell's state if it hasn't been saved yet during this command.
        private void SaveState(Vector2Int pos)
        {
            if (!_previousState.ContainsKey(pos))
            {
                _previousState[pos] = _gridModel.GetCell(pos.x, pos.y);
            }
        }

        // Recursively attempts to push a line of blocks.
        private bool TryPush(Vector2Int currentPos, Vector2Int dir)
        {
            Vector2Int nextPos = currentPos + dir;
            CellType nextCell = _gridModel.GetCell(nextPos.x, nextPos.y);

            if (nextCell == CellType.Wall) return false;

            bool canPush = false;
            if (nextCell == CellType.Empty || nextCell == CellType.Goal)
            {
                canPush = true;
            }
            else if (nextCell == CellType.BlueCell || nextCell == CellType.RedCell || nextCell == CellType.GreenCell)
            {
                canPush = TryPush(nextPos, dir);
            }

            if (canPush)
            {
                SaveState(currentPos);
                SaveState(nextPos);

                CellType movingCell = _gridModel.GetCell(currentPos.x, currentPos.y);
                _gridModel.MoveCell(currentPos, nextPos);
                _eventBus.Publish(new CellMovedEvent(currentPos, nextPos, movingCell));
                
                // Check for win condition.
                if (movingCell == CellType.BlueCell &&  _gridModel.GoalPositions.Contains(nextPos))
                {
                    Debug.Log("[MoveCommand] Reactor Core secured! Broadcasting LevelCompleteEvent.");
                    _eventBus.Publish(new LevelCompleteEvent(_gridModel.StarThresholds));
                    ServiceLocator.Get<AudioManager>().PlaySFX(SoundType.LevelComplete);
                }
                
                return true;
            }
            return false;
        }

        // Checks for and triggers special interactions, like a Blue cell near a Red cell.
        private void CheckForReactionsAndKnockback(Vector2Int blueCellPos, Vector2Int playerPos)
        {
            Vector2Int[] adjacentOffsets = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            bool blastOccurred = false;

            foreach (var offset in adjacentOffsets)
            {
                Vector2Int checkPos = blueCellPos + offset;
                if (_gridModel.GetCell(checkPos.x, checkPos.y) == CellType.RedCell)
                {
                    Debug.Log($"[MoveCommand] RedCell detonated at {checkPos}!");
                    DetonateRedCell(checkPos);
                    blastOccurred = true;
                }
            }

            if (blastOccurred)
            {
                Vector2Int knockbackDir = -_direction;
                Vector2Int spaceBehindPlayer = playerPos + knockbackDir;

                // If the space behind the player is clear, execute the knockback.
                if (_gridModel.GetCell(spaceBehindPlayer.x, spaceBehindPlayer.y) == CellType.Empty)
                {
                    SaveState(spaceBehindPlayer); 
                    
                    // Bounce Player back
                    _gridModel.MoveCell(playerPos, spaceBehindPlayer);
                    _eventBus.Publish(new CellMovedEvent(playerPos, spaceBehindPlayer, CellType.Player));

                    // Bounce BlueCell back into the player's old spot
                    _gridModel.MoveCell(blueCellPos, playerPos);
                    _eventBus.Publish(new CellMovedEvent(blueCellPos, playerPos, CellType.BlueCell));
                    
                    Debug.Log("[MoveCommand] Knockback applied successfully.");
                }
            }
        }

        // Handles the destruction of a Red cell and adjacent destructible walls.
        private void DetonateRedCell(Vector2Int redCellPosition)
        {
            Vector2Int[] blastOffsets = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

            foreach (var offset in blastOffsets)
            {
                Vector2Int blastPos = redCellPosition + offset;
                SaveState(blastPos); 
                
                if (_gridModel.GetCell(blastPos.x, blastPos.y) == CellType.Wall) 
                {
                    _gridModel.ClearCell(blastPos.x, blastPos.y); 
                    _eventBus.Publish(new CellDestroyedEvent(blastPos));
                }
            }

            SaveState(redCellPosition);
            _gridModel.ClearCell(redCellPosition.x, redCellPosition.y);
            _eventBus.Publish(new CellDestroyedEvent(redCellPosition));
        }
    }
}