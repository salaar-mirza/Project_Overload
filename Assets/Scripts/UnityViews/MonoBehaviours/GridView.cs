using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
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
        
        [Header("Prefabs")]
        [SerializeField] private List<CellPrefabMapping> _prefabMappings;

        private Dictionary<CellType, GameObject> _prefabLookup;
        
        // Maps grid coordinates to the instantiated entity GameObjects.
        private readonly Dictionary<Vector2Int, GameObject> _activeEntities = new Dictionary<Vector2Int, GameObject>();

        private EventBus _eventBus;
        private GridModel _gridModel;

        private void Start()
        {
            _eventBus = ServiceLocator.Get<EventBus>();
            _gridModel = ServiceLocator.Get<GridModel>();

            InitializeLookup();
            SubscribeToEvents();
            SpawnFloor();
            SpawnInitialGrid();
        }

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
        }

        private Vector3 GetCenteredWorldPosition(int x, int y, float zIndex = 0f)
        {
            // Calculate how far to shift the grid left and down based on its total size
            float xOffset = (_gridModel.Width - 1) * _cellSize / 2f;
            float yOffset = (_gridModel.Height - 1) * _cellSize / 2f;
            
            return new Vector3((x * _cellSize) - xOffset, (y * _cellSize) - yOffset, zIndex);
        }
        
        
        private void SpawnFloor()
        {
            // Loop through the width and height already stored in your model
            for (int x = 0; x < _gridModel.Width; x++)
            {
                for (int y = 0; y < _gridModel.Height; y++)
                {
                    Vector3 spawnPos = GetCenteredWorldPosition(x, y, 1f); // Z = 1 so it sits BEHIND dynamic entities (Z = 0)
                    GameObject prefabToSpawn = _standardFloorPrefab;

                    // Ask the model if this specific coordinate contains the Goal
                    if (_gridModel.GetCell(x, y) == CellType.Goal)
                    {
                        prefabToSpawn = _goalFloorPrefab;
                    }

                    // Instantiate the tile and parent it to the GridView for a clean hierarchy
                    Instantiate(prefabToSpawn, spawnPos, Quaternion.identity, transform);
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
                    if (type != CellType.Empty && type != CellType.Goal) // Goals are often just visual floor tiles, not separate entities.
                    {
                        SpawnEntity(new Vector2Int(x, y), type);
                    }
                }
            }
        }
        
        private void OnGridStateRestored(GridStateRestoredEvent evt)
        {
            // 1. Destroy all current visual entities using the correct dictionary reference
            foreach (var kvp in _activeEntities)
            {
                if (kvp.Value != null)
                {
                    Destroy(kvp.Value);
                }
            }
            
            // 2. Clear the dictionary so we have a clean slate
            _activeEntities.Clear();

            // 3. Loop through the entire GridModel and rebuild the visuals
            for (int x = 0; x < _gridModel.Width; x++)
            {
                for (int y = 0; y < _gridModel.Height; y++)
                {
                    CellType type = _gridModel.GetCell(x, y);

                    // We don't spawn visuals for Empty spaces or the Goal (since the Goal is part of the floor)
                    if (type != CellType.Empty && type != CellType.Goal)
                    {
                        // Use your existing, properly configured spawn method
                        SpawnEntity(new Vector2Int(x, y), type);
                    }
                }
            }
            
            Debug.Log("[GridView] Visuals wiped and redrawn to match restored state.");
        }

        
      
        
        private void SpawnEntity(Vector2Int gridPosition, CellType type)
        {
            if (_prefabLookup.TryGetValue(type, out GameObject prefab))
            {
                Vector3 worldPos = GridToWorldPosition(gridPosition);
                GameObject instance = Instantiate(prefab, worldPos, Quaternion.identity, this.transform);
                instance.name = $"{type}_{gridPosition.x}_{gridPosition.y}";
                
                _activeEntities[gridPosition] = instance;
            }
        }

        private void OnCellMoved(CellMovedEvent moveEvent)
        {
            // 1. Get the entity GameObject from its last known grid position.
            if (_activeEntities.TryGetValue(moveEvent.PreviousPosition, out GameObject entityToMove))
            {
                // 2. Update the entity's position in the lookup dictionary.
                _activeEntities.Remove(moveEvent.PreviousPosition);
                
                // If a piece is knocked back into the same space during an Undo, handle the overwrite safely
                if (_activeEntities.ContainsKey(moveEvent.NewPosition))
                {
                    Destroy(_activeEntities[moveEvent.NewPosition]);
                }
                
                _activeEntities[moveEvent.NewPosition] = entityToMove;

                // 3. Rename for easier debugging in the hierarchy.
                entityToMove.name = $"{moveEvent.MovedCellType}_{moveEvent.NewPosition.x}_{moveEvent.NewPosition.y}";

                // 4. Trigger the movement animation.
                Vector3 targetWorldPos = GridToWorldPosition(moveEvent.NewPosition);
                StartCoroutine(AnimateMovement(entityToMove.transform, targetWorldPos, _moveAnimationDuration));
            }
            else
            {
                Debug.LogWarning($"[GridView] Tried to move entity from {moveEvent.PreviousPosition} to {moveEvent.NewPosition}, but no GameObject was found at the origin.");
                
                // This can happen during an Undo where an entity was created/destroyed. Respawn it.
                SpawnEntity(moveEvent.NewPosition, moveEvent.MovedCellType);
            }
        }

        private void OnCellDestroyed(CellDestroyedEvent destroyEvent)
        {
            if (_activeEntities.TryGetValue(destroyEvent.Position, out GameObject entityToDestroy))
            {
                _activeEntities.Remove(destroyEvent.Position);
                
                // TODO: Trigger a particle effect or animation before destroying.
                Destroy(entityToDestroy);
            }
        }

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

        private Vector3 GridToWorldPosition(Vector2Int gridPos)
        {
            // Calculate a half-cell offset to center the entities inside the grid squares
            float offset = _cellSize * 0.5f;
            
            return GetCenteredWorldPosition(gridPos.x, gridPos.y, 0f);
        }

        private void OnDestroy()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<CellMovedEvent>(OnCellMoved);
                _eventBus.Unsubscribe<GridStateRestoredEvent>(OnGridStateRestored); 
                _eventBus.Unsubscribe<CellDestroyedEvent>(OnCellDestroyed);
            }
        }
    }
}