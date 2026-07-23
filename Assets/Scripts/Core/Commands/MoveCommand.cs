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

        private readonly Dictionary<Vector2Int, CellType> _previousState = new Dictionary<Vector2Int, CellType>();
        private bool _executedSuccessfully = false;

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

            // Blocked by a wall or boundary
            if (targetCell == CellType.Wall) return false;

            // 1. Moving into an Empty or Goal space
            if (targetCell == CellType.Empty || targetCell == CellType.Goal)
            {
                SaveState(_startPos);
                SaveState(targetPos);
                
                CellType playerCell = _gridModel.GetCell(_startPos.x, _startPos.y);
                _gridModel.MoveCell(_startPos, targetPos);
                _eventBus.Publish(new CellMovedEvent(_startPos, targetPos, playerCell));
                
                _executedSuccessfully = true;
                return true; 
            }
            // 2. Hitting a pushable block
            else if (targetCell == CellType.BlueCell || targetCell == CellType.RedCell || targetCell == CellType.GreenCell)
            {
                if (TryPush(targetPos, _direction))
                {
                    SaveState(_startPos);
                    SaveState(targetPos);
                    
                    CellType playerCell = _gridModel.GetCell(_startPos.x, _startPos.y);
                    _gridModel.MoveCell(_startPos, targetPos);
                    _eventBus.Publish(new CellMovedEvent(_startPos, targetPos, playerCell));

                    _executedSuccessfully = true;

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
            if (!_executedSuccessfully) return;

            // Loop through the snapshot and restore the pure data state
            foreach (var kvp in _previousState)
            {
                _gridModel.SetCell(kvp.Key.x, kvp.Key.y, kvp.Value);
                
                // Fire an event so the View layer visually snaps the sprites back
                // We use kvp.Key for both positions to indicate a direct warp, not a slide
                _eventBus.Publish(new CellMovedEvent(kvp.Key, kvp.Key, kvp.Value)); 
            }
        }

        // Helper method: Only records a coordinate if it hasn't been saved yet this turn
        private void SaveState(Vector2Int pos)
        {
            if (!_previousState.ContainsKey(pos))
            {
                _previousState[pos] = _gridModel.GetCell(pos.x, pos.y);
            }
        }

        // The recursive push logic, now with SaveState() hooks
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
                
                // Check for the Win Condition!
                if (movingCell == CellType.BlueCell && nextCell == CellType.Goal)
                {
                    Debug.Log("[MoveCommand] Reactor Core secured! Broadcasting LevelCompleteEvent.");
                    _eventBus.Publish(new LevelCompleteEvent());
                }
                
                return true;
            }
            return false;
        }

        // Evaluates RedCell blasts and forces the physical bounce-back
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
                // Calculate Knockback
                Vector2Int knockbackDir = -_direction;
                Vector2Int spaceBehindPlayer = playerPos + knockbackDir;

                // If the space behind the player is safe, execute the bounce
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