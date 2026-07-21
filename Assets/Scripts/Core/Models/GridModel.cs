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
    }
}