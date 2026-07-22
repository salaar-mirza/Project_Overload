using UnityEngine;

namespace ProjectOverload.Core.Events
{
    public struct CellDestroyedEvent
    {
        public Vector2Int Position;

        public CellDestroyedEvent(Vector2Int position)
        {
            Position = position;
        }
    }
}