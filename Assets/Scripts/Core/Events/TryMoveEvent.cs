using ProjectOverload.Core.Data;
using UnityEngine;

namespace ProjectOverload.Core.Events
{
    public struct TryMoveEvent
    {
        public Vector2Int CurrentPosition;
        public Direction MoveDirection;
        
        public TryMoveEvent(Vector2Int currentPosition, Direction moveDirection)
        {
            CurrentPosition = currentPosition;
            MoveDirection = moveDirection;
        }
    }
}