namespace ProjectOverload.Core.Data
{
    public enum CellType
    {
        Empty = 0,
        Wall = 1,
        Goal = 2,
        BlueCell = 3,  // Standard
        RedCell = 4,   // Explosive
        GreenCell = 5,  // Frictionless
        Player = 6     //The user-controlled entity
    }
}