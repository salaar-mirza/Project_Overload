using System.Collections.Generic;
using ProjectOverload.Core.Data;
using ProjectOverload.Core.Interfaces;
using UnityEngine;

namespace ProjectOverload.Core.Models
{
    /// <summary>
    /// Represents the pure data state of the puzzle board.
    /// Registered as a service to provide grid data to the Presenter and other systems.
    /// </summary>
    
    public class GridModel : IService
    {
        private CellType[,] _grid;
        
        public int Width { get; private set; }
        public int Height { get; private set; }
        
        public int[] StarThresholds { get; private set; }
        
        public HashSet<Vector2Int> GoalPositions { get; private set; }

        // Allocates a new grid based on the provided dimensions.
        public void Initialize(int width, int height)
        {
            Width = width;
            Height = height;
            _grid = new CellType[width, height];
            
            GoalPositions = new HashSet<Vector2Int>();
        }

        // Validates if the given coordinates fall within the active grid bounds.
        public bool IsValidCoordinate(int x, int y)
        {
            return x >= 0 && x < Width && y >= 0 && y < Height;
        }
        
        // Populates the grid using designer-defined data from a LevelConfig.
        public void LoadLevel(LevelConfig config)
        {
            Initialize(config.Width, config.Height);
            
            // Cache the thresholds so the Presenter can grab them later
            StarThresholds = config.StarThresholds;

            // Loop through all predefined entities and place them on the grid
            foreach (var entity in config.InitialEntities)
            {
               // If the entity is a Goal, permanently record its coordinate
                if (entity.Type == CellType.Goal)
                {
                    GoalPositions.Add(entity.Position);
                }
                SetCell(entity.Position.x, entity.Position.y, entity.Type);
            }
        }

        // Updates the cell type at the specified coordinate.
        // Ignores out-of-bounds requests.
        public void SetCell(int x, int y, CellType type)
        {
            if (IsValidCoordinate(x, y))
            {
                _grid[x, y] = type;
            }
        }

        // Returns the cell type at the specified coordinate.
        public CellType GetCell(int x, int y)
        {
            if (IsValidCoordinate(x, y))
            {
                return _grid[x, y];
            }
            
            // Treat out-of-bounds coordinates as walls to prevent entities from escaping the map.
            return CellType.Wall; 
        }
        
        // Moves a cell from one coordinate to another, leaving the origin empty.
        public void MoveCell(Vector2Int from, Vector2Int to)
        {
            if (IsValidCoordinate(from.x, from.y) && IsValidCoordinate(to.x, to.y))
            {
                CellType cellToMove = _grid[from.x, from.y];
                _grid[to.x, to.y] = cellToMove;
                _grid[from.x, from.y] = CellType.Empty;
            }
        }

        public void ClearCell(int x, int y)
        {
            if (IsValidCoordinate(x, y))
            {
                _grid[x, y] = CellType.Empty;
            }
        }

    }
}