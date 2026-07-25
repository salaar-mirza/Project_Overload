using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;
using ProjectOverload.Core.Events;
using ProjectOverload.Core.Services;
using ProjectOverload.Core.Data;
using ProjectOverload.Core.Models;

namespace ProjectOverload.UnityViews
{
    [Serializable]
    public struct CellPrefabMapping
    {
        public CellType Type;
        public GameObject Prefab;
    }

    public class GridView : MonoBehaviour
    {
        [Header("Visual Settings")]
        [SerializeField] private float _cellSize = 1.0f;
        [SerializeField] private float _moveAnimationDuration = 0.15f;
        
        [Header("Layer 2: Floor Assets")]
        [SerializeField] private GameObject _standardFloorPrefab; 
        [SerializeField] private GameObject _goalFloorPrefab;    
        
        [Header("Camera Settings")]
        [SerializeField] private CinemachineCamera _vcam; 
        [SerializeField] private BoxCollider2D _cameraBounds;
        
        [Header("Prefabs")]
        [SerializeField] private List<CellPrefabMapping> _prefabMappings;

        private Dictionary<CellType, GameObject> _prefabLookup;
        
        // Maps grid coordinates to the instantiated entity GameObjects.
        private readonly Dictionary<Vector2Int, GameObject> _activeEntities = new Dictionary<Vector2Int, GameObject>();
        private readonly List<GameObject> _activeFloorTiles = new List<GameObject>();
        
        private EventBus _eventBus;
        private GridModel _gridModel;

        private void Start()
        {
            _eventBus = ServiceLocator.Get<EventBus>();
            _gridModel = ServiceLocator.Get<GridModel>();

            InitializeLookup();
            SubscribeToEvents();
           
        }
        
        private void OnDestroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<CellMovedEvent>(OnCellMoved);
                _eventBus.Unsubscribe<GridStateRestoredEvent>(OnGridStateRestored); 
                _eventBus.Unsubscribe<CellDestroyedEvent>(OnCellDestroyed);
                _eventBus.Unsubscribe<GameStartedEvent>(OnGameStarted);
                _eventBus.Unsubscribe<GameResetEvent>(OnGameReset);
            }
        }

        // --- Initialization ---

        private void InitializeLookup()
        {
            _prefabLookup = new Dictionary<CellType, GameObject>();
            foreach (var mapping in _prefabMappings)
            {
                // Use direct assignment; the last one in the inspector list wins if there are duplicates.
                _prefabLookup[mapping.Type] = mapping.Prefab;
            }
        }

        private void SubscribeToEvents()
        {
            _eventBus.Subscribe<CellMovedEvent>(OnCellMoved);
            _eventBus.Subscribe<GridStateRestoredEvent>(OnGridStateRestored); 
            _eventBus.Subscribe<CellDestroyedEvent>(OnCellDestroyed);
            _eventBus.Subscribe<GameStartedEvent>(OnGameStarted);
            _eventBus.Subscribe<GameResetEvent>(OnGameReset);
        }
        
        // --- Event Handlers ---

        private void OnGameStarted(GameStartedEvent evt)
        {
            SpawnFloor();
            SpawnInitialGrid();
            SetupCameraBounds();
        }
        
        private void OnGameReset(GameResetEvent evt)
        {
            ClearAllEntities();
            ClearFloor();
        }
        
        
        private void OnGridStateRestored(GridStateRestoredEvent evt)
        {
            // To handle a full state restoration (like from an Undo), the simplest strategy is
            // to destroy all current visuals and respawn them based on the restored model state.
            ClearAllEntities();

            // Respawn all entities based on the now-restored GridModel state.
            // Note: This does not respawn the floor, which is assumed to be static.
            SpawnInitialGrid();
            
            Debug.Log("[GridView] Visuals wiped and redrawn to match restored state.");
        }

        private void OnCellMoved(CellMovedEvent moveEvent)
        {
            // Trigger the correct SFX based on what entity is moving
            if (moveEvent.MovedCellType == CellType.Player)
            {
                ServiceLocator.Get<AudioManager>().PlaySFX(SoundType.PlayerMove);
            }
            else if (moveEvent.MovedCellType == CellType.BlueCell || moveEvent.MovedCellType == CellType.RedCell)
            {
                // The user's "push" clip goes here!
                ServiceLocator.Get<AudioManager>().PlaySFX(SoundType.CellPush);
            }
            
            // An entity is moving. Find its GameObject, update its position in our tracking dictionary, and animate it.
            if (_activeEntities.TryGetValue(moveEvent.PreviousPosition, out GameObject entityToMove))
            {
                _activeEntities.Remove(moveEvent.PreviousPosition);
                
                // If a piece is knocked back into the same space during an Undo, handle the overwrite safely
                if (_activeEntities.ContainsKey(moveEvent.NewPosition))
                {
                    Destroy(_activeEntities[moveEvent.NewPosition]);
                }
                
                _activeEntities[moveEvent.NewPosition] = entityToMove;

                // Rename for easier debugging in the scene hierarchy.
                entityToMove.name = $"{moveEvent.MovedCellType}_{moveEvent.NewPosition.x}_{moveEvent.NewPosition.y}";

                if (moveEvent.MovedCellType == CellType.Player)
                {
                    // Rotate the player sprite to face the direction of movement.
                    Vector2Int direction = moveEvent.NewPosition - moveEvent.PreviousPosition;
                    float targetAngle = 0f;
                    
                    if (direction == Vector2Int.right) targetAngle = -90f;
                    else if (direction == Vector2Int.left) targetAngle = 90f;
                    else if (direction == Vector2Int.up) targetAngle = 0f;
                    else if (direction == Vector2Int.down) targetAngle = 180f; // Can also use -180f

                    // Snap rotation immediately so it faces the right way while moving
                    entityToMove.transform.rotation = Quaternion.Euler(0, 0, targetAngle);
                }
                
                Vector3 targetWorldPos = GridToWorldPosition(moveEvent.NewPosition);
                StartCoroutine(AnimateMovement(entityToMove.transform, targetWorldPos, _moveAnimationDuration));
            }
            else
            {
                // This case can be hit during an Undo operation where an entity was created (e.g., a block
                // was pushed into existence). The 'move' is actually a creation, so we just spawn it.
                SpawnEntity(moveEvent.NewPosition, moveEvent.MovedCellType);
            }
        }

        // --- Spawning & Clearing ---

        private void SpawnFloor()
        {
            for (int x = 0; x < _gridModel.Width; x++)
            {
                for (int y = 0; y < _gridModel.Height; y++)
                {
                    Vector3 spawnPos = GetCenteredWorldPosition(x, y, 1f); // Z = 1 so it sits BEHIND dynamic entities (Z = 0)
                    GameObject prefabToSpawn = _standardFloorPrefab;

                    // Use the goal prefab for any tile that is a goal.
                    if (_gridModel.GetCell(x, y) == CellType.Goal)
                    {
                        prefabToSpawn = _goalFloorPrefab;
                    }

                    GameObject floorInstance = Instantiate(prefabToSpawn, spawnPos, Quaternion.identity, transform);
                    
                    // Set a low sorting order to ensure the floor is always rendered behind entities.
                    if (floorInstance.TryGetComponent<SpriteRenderer>(out var sr))
                    {
                        sr.sortingOrder = -5;
                    }
                    
                    _activeFloorTiles.Add(floorInstance);
                }
            }
        }
        
        private void SpawnInitialGrid()
        {
            // Populates the scene with GameObjects based on the initial GridModel state.
            for (int x = 0; x < _gridModel.Width; x++)
            {
                for (int y = 0; y < _gridModel.Height; y++)
                {
                    CellType type = _gridModel.GetCell(x, y);
                    if (type != CellType.Empty && type != CellType.Goal) // Goals are visual floor tiles, not separate entities.
                    {
                        SpawnEntity(new Vector2Int(x, y), type);
                    }
                }
            }
        }
        
        private void SpawnEntity(Vector2Int gridPosition, CellType type)
        {
            if (_prefabLookup.TryGetValue(type, out GameObject prefab))
            {
                Vector3 worldPos = GridToWorldPosition(gridPosition);
                GameObject instance = Instantiate(prefab, worldPos, Quaternion.identity, this.transform);
                instance.name = $"{type}_{gridPosition.x}_{gridPosition.y}";
                
                _activeEntities[gridPosition] = instance;
                
                // Tell the camera to follow the player when it spawns
                if (type == CellType.Player && _vcam != null)
                {
                    _vcam.Follow = instance.transform;
                }
            }
        }

        private void ClearAllEntities()
        {
            foreach (var entity in _activeEntities.Values)
            {
                Destroy(entity);
            }
            _activeEntities.Clear();
        }

        private void ClearFloor()
        {
            foreach (var floor in _activeFloorTiles)
            {
                Destroy(floor);
            }
            _activeFloorTiles.Clear();
        }

        private void OnCellDestroyed(CellDestroyedEvent destroyEvent)
        {
            ServiceLocator.Get<AudioManager>().PlaySFX(SoundType.Explosion);
            
            if (_activeEntities.TryGetValue(destroyEvent.Position, out GameObject entityToDestroy))
            {
                _activeEntities.Remove(destroyEvent.Position);
                
                // TODO: Trigger a particle effect or animation before destroying.
                Destroy(entityToDestroy);
            }
        }
        
        // --- Helpers & Camera ---

        private Vector3 GetCenteredWorldPosition(int x, int y, float zIndex = 0f)
        {
            // Calculates world position to ensure the entire grid is centered at the world origin.
            float xOffset = (_gridModel.Width - 1) * _cellSize / 2f;
            float yOffset = (_gridModel.Height - 1) * _cellSize / 2f;
            
            return new Vector3((x * _cellSize) - xOffset, (y * _cellSize) - yOffset, zIndex);
        }

        private void SetupCameraBounds()
        {
            if (_cameraBounds != null)
            {
                // Center the bounding box at the world origin, matching the grid.
                _cameraBounds.transform.position = Vector3.zero;

                // Add a small buffer so the camera can move slightly past the edge of the grid.
                float boundsWidth = (_gridModel.Width * _cellSize) + 2f;
                float boundsHeight = (_gridModel.Height * _cellSize) + 2f;

                _cameraBounds.size = new Vector2(boundsWidth, boundsHeight);
                
                if (_vcam != null && _vcam.TryGetComponent<CinemachineConfiner2D>(out var confiner))
                {
                    confiner.InvalidateBoundingShapeCache();
                }
            }
        }

        private Vector3 GridToWorldPosition(Vector2Int gridPos)
        {
            // Wrapper for GetCenteredWorldPosition to ensure entities are placed correctly.
            return GetCenteredWorldPosition(gridPos.x, gridPos.y, 0f);
        }

        // --- Coroutines ---

        private IEnumerator AnimateMovement(Transform entityTransform, Vector3 targetPosition, float duration)
        {
            Vector3 startPosition = entityTransform.position;
            float elapsedTime = 0f;

            while (elapsedTime < duration)
            {
                // Manual SmoothStep provides a nice ease-in, ease-out feel.
                float t = elapsedTime / duration;
                t = t * t * (3f - 2f * t); 
                
                entityTransform.position = Vector3.Lerp(startPosition, targetPosition, t);
                elapsedTime += Time.deltaTime;
                yield return null;
            }

            entityTransform.position = targetPosition;
        }
    }
}