using UnityEngine;
using TMPro;
using ProjectOverload.Core.Events;
using ProjectOverload.Core.Services;

namespace ProjectOverload.UnityViews.UI
{
    public class UIManager : MonoBehaviour
    {
        [Header("HUD Elements")]
        [SerializeField] private TextMeshProUGUI _stepCounterText;
        [SerializeField] private GameObject _levelCompletePanel;
        
        [Header("Scoring Elements")]
        [Tooltip("Assign the 3 star GameObjects here in order (Left to Right)")]
        [SerializeField] private GameObject[] _starIcons;

        private EventBus _eventBus;
        private int _currentSteps;

        // We use an Initialize method so your Bootstrapper handles dependencies
        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            
            // Set initial UI state
            _currentSteps = 0;
            UpdateStepCounterDisplay();
            
            if (_levelCompletePanel != null)
            {
                _levelCompletePanel.SetActive(false);
            }

            // Subscribe to the events broadcasted by your core logic
            _eventBus.Subscribe<StepCountChangedEvent>(OnStepCountChanged);
            _eventBus.Subscribe<LevelCompleteEvent>(OnLevelComplete);
        }
        
        private void OnStepCountChanged(StepCountChangedEvent evt)
        {
            _currentSteps = evt.TotalSteps;
            UpdateStepCounterDisplay();
        }

        private void OnCellMoved(CellMovedEvent evt)
        {
            // Note: If multiple cells move in one swipe (recursive push), 
            // you might want to filter this later to only count TryMoveEvent instead. 
            // For now, this proves the connection works!
            _currentSteps++;
            UpdateStepCounterDisplay();
        }

        private void OnLevelComplete(LevelCompleteEvent evt)
        {
            if (_levelCompletePanel != null)
            {
                _levelCompletePanel.SetActive(true);
            }

            // Calculate the final score
            int earnedStars = CalculateStars(_currentSteps, evt.StarThresholds);
            
            Debug.Log($"[UIManager] Level Complete! Steps: {_currentSteps}. Stars Earned: {earnedStars}");

            // Loop through the array and turn on the correct number of stars
            if (_starIcons != null)
            {
                for (int i = 0; i < _starIcons.Length; i++)
                {
                    // If the earnedStars is 2, this sets index 0 and 1 to true, and index 2 to false.
                    _starIcons[i].SetActive(i < earnedStars);
                }
            }            
        }

        private int CalculateStars(int stepsTaken, int[] thresholds)
        {
            // Guard clause just in case the designer forgot to set up the config properly
            if (thresholds == null || thresholds.Length < 3) return 1; 

            // thresholds[0] = 3 Stars, thresholds[1] = 2 Stars, thresholds[2] = 1 Star
            if (stepsTaken <= thresholds[0]) return 3;
            if (stepsTaken <= thresholds[1]) return 2;
            
            // If they beat the level but took too many steps, they get 1 star for completion
            return 1; 
        }

        private void UpdateStepCounterDisplay()
        {
            if (_stepCounterText != null)
            {
                _stepCounterText.text = $"STEPS: {_currentSteps}";
            }
        }

        
        public void OnUndoButtonClicked()
        {
            if (_eventBus != null)
            {
                _eventBus.Publish(new UndoRequestedEvent());
            }
        }
        
        
        public void Cleanup()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<StepCountChangedEvent>(OnStepCountChanged);
                _eventBus.Unsubscribe<LevelCompleteEvent>(OnLevelComplete);
            }
        }

        private void OnDestroy()
        {
            Cleanup(); // Safety net to prevent memory leaks
        }
    }
}