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