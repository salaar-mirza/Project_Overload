using ProjectOverload.Core.Data;
using ProjectOverload.Core.Interfaces;

namespace ProjectOverload.Core.Models
{
    // Inheriting from IService so we can register this in the ServiceLocator later
    public class GridModel : IService
    {
        private CellType[,] _grid;
        
        public int Width { get; private set; }
        public int Height { get; private set; }

        // Step 1: Initialize the empty grid based on dimensions
        public void Initialize(int width, int height)
        {
            Width = width;
            Height = height;
            _grid = new CellType[width, height];
        }

        // Step 2: A crucial safety check. We will use this before attempting to move any cell.
        public bool IsValidCoordinate(int x, int y)
        {
            return x >= 0 && x < Width && y >= 0 && y < Height;
        }
        
        
        // Step 3: Populate the grid using the LevelConfig data
        public void LoadLevel(LevelConfig config)
        {
            Initialize(config.Width, config.Height);

            // Loop through all predefined entities and place them on the grid
            foreach (var entity in config.InitialEntities)
            {
                SetCell(entity.Position.x, entity.Position.y, entity.Type);
            }
        }

        // Step 4: Safely set a cell type at a specific coordinate
        public void SetCell(int x, int y, CellType type)
        {
            if (IsValidCoordinate(x, y))
            {
                _grid[x, y] = type;
            }
        }

        // Step 5: Safely read what is currently at a specific coordinate
        public CellType GetCell(int x, int y)
        {
            if (IsValidCoordinate(x, y))
            {
                return _grid[x, y];
            }
            
            // If something asks for a position outside the grid, treat it as a Wall so things don't fall off the map
            return CellType.Wall; 
        }
        
        
    }
}