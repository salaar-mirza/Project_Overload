using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectOverload.Core.Data
{
    // This allows us to map a specific coordinate to a specific cell type in the inspector
    [Serializable]
    public struct GridEntity
    {
        public Vector2Int Position;
        public CellType Type;
    }

    [CreateAssetMenu(fileName = "NewLevelConfig", menuName = "Project Overload/Level Config")]
    public class LevelConfig : ScriptableObject
    {
        [Header("Grid Dimensions")]
        public int Width = 10;
        public int Height = 10;

        [Header("Level Entities")]
        [Tooltip("Define where walls, goals, and energy cells spawn.")]
        public List<GridEntity> InitialEntities = new List<GridEntity>();

        [Header("Scoring (Par Steps)")]
        [Tooltip("Index 0 = 3 Stars, Index 1 = 2 Stars, Index 2 = 1 Star")]
        public int[] StarThresholds = new int[3] { 10, 15, 20 };
    }
}