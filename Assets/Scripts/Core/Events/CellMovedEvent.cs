using UnityEngine;
using ProjectOverload.Core.Data;

namespace ProjectOverload.Core.Events
{
    public struct CellMovedEvent
    {
        public Vector2Int PreviousPosition;
        public Vector2Int NewPosition;
        public CellType MovedCellType;

        public CellMovedEvent(Vector2Int previousPosition, Vector2Int newPosition, CellType movedCellType)
        {
            PreviousPosition = previousPosition;
            NewPosition = newPosition;
            MovedCellType = movedCellType;
        }
    }
}