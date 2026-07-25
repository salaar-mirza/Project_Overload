using UnityEngine;
using ProjectOverload.Core.Data;
using ProjectOverload.Core.Events;
using ProjectOverload.Core.Services;
using ProjectOverload.Core.Models;

namespace ProjectOverload.Core.System
{
    public class InputManager : MonoBehaviour
    {
        [Header("Swipe Settings")]
        [SerializeField, Tooltip("Minimum distance in pixels to register a swipe.")] 
        private float _minSwipeDistance = 50f;
        
        [SerializeField, Tooltip("Maximum time in seconds allowed to complete a swipe.")]
        private float _maxSwipeTime = 1.0f;

        private Vector2 _touchStartPos;
        private float _touchStartTime;
        private bool _isSwiping;
        
        private bool _isInputActive = false;

        private EventBus _eventBus;
        private GridModel _gridModel;

        private void Start()
        {
            // Dependencies retrieved via ServiceLocator to keep the composition root clean.
            _eventBus = ServiceLocator.Get<EventBus>();
            _gridModel = ServiceLocator.Get<GridModel>();
            
            _eventBus.Subscribe<GameStartedEvent>(evt => _isInputActive = true);
            
            _eventBus.Subscribe<GameResetEvent>(evt => _isInputActive = false);
            _eventBus.Subscribe<LevelCompleteEvent>(evt => _isInputActive = false);
        }

        private void Update()
        {
            // If the game isn't actively playing, completely ignore input
            if (!_isInputActive) return;
            // Handle mobile touch input and fallback to mouse input for editor testing.
            if (Input.touchCount > 0)
            {
                HandleTouchInput(Input.GetTouch(0));
            }
            #if UNITY_EDITOR
            else
            {
                HandleMouseInput();
            }
            #endif
        }

        private void HandleTouchInput(Touch touch)
        {
            switch (touch.phase)
            {
                case TouchPhase.Began:
                    StartSwipe(touch.position);
                    break;
                case TouchPhase.Ended:
                    EndSwipe(touch.position);
                    break;
                case TouchPhase.Canceled:
                    _isSwiping = false;
                    break;
            }
        }

        private void HandleMouseInput()
        {
            if (Input.GetMouseButtonDown(0))
            {
                StartSwipe(Input.mousePosition);
            }
            else if (Input.GetMouseButtonUp(0))
            {
                EndSwipe(Input.mousePosition);
            }
        }

        private void StartSwipe(Vector2 position)
        {
            _touchStartPos = position;
            _touchStartTime = Time.time;
            _isSwiping = true;
        }

        private void EndSwipe(Vector2 position)
        {
            if (!_isSwiping) return;

            _isSwiping = false;

            float swipeDuration = Time.time - _touchStartTime;
            if (swipeDuration > _maxSwipeTime) return; // Swiped too slowly

            Vector2 swipeDelta = position - _touchStartPos;

            if (swipeDelta.magnitude < _minSwipeDistance) return; // Swiped too short

            Direction swipeDirection = DetermineDirection(swipeDelta);
            
            Vector2Int? playerPos = FindPlayerPosition(); // Find player on the grid to initiate movement.
            
            if (playerPos.HasValue)
            {
                Debug.Log($"[InputManager] Swipe Detected: {swipeDirection}. Publishing TryMoveEvent.");
                _eventBus.Publish(new TryMoveEvent(playerPos.Value, swipeDirection));
            }
            else
            {
                Debug.LogWarning("[InputManager] Cannot move: Player entity not found on the grid.");
            }
        }

        private Direction DetermineDirection(Vector2 delta)
        {
            // Determine if the swipe is primarily horizontal or vertical.
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                // Horizontal Swipe
                return delta.x > 0 ? Direction.Right : Direction.Left;
            }
            else
            {
                // Vertical Swipe
                return delta.y > 0 ? Direction.Up : Direction.Down;
            }
        }
        
        private Vector2Int? FindPlayerPosition()
        {
            // An O(N) search is acceptable for a small grid. A larger game might cache this.
            for (int x = 0; x < _gridModel.Width; x++)
            {
                for (int y = 0; y < _gridModel.Height; y++)
                {
                    if (_gridModel.GetCell(x, y) == CellType.Player)
                    {
                        return new Vector2Int(x, y);
                    }
                }
            }
            return null;
        }
    }
}