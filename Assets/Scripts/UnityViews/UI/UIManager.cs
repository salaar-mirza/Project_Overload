using UnityEngine;
using TMPro;
using ProjectOverload.Core.Events;
using ProjectOverload.Core.Services;
using ProjectOverload.Core.Commands;

namespace ProjectOverload.UnityViews.UI
{
    public class UIManager : MonoBehaviour
    {
        [Header("HUD Elements")]
        [SerializeField] private TextMeshProUGUI _stepCounterText;
        [SerializeField] private TextMeshProUGUI _levelText;
        
        [Header("Scoring Elements")]
        [Tooltip("Assign the 3 star GameObjects here in order (Left to Right)")]
        [SerializeField] private GameObject[] _starIcons;
        
        [Header("UI Panels")]
        [SerializeField] private CanvasGroup _hudPanel;              
        [SerializeField] private CanvasGroup _levelCompletePanel;
        [SerializeField] private CanvasGroup _mainMenuPanel;
        [SerializeField] private CanvasGroup _howToPlayPanel;
        [SerializeField] private CanvasGroup _pausePanel;
        [SerializeField] private CanvasGroup _gameOverPanel;

        private EventBus _eventBus;
        private int _currentSteps;

        public void Initialize(EventBus eventBus)
        {
            _eventBus = eventBus;
            
            _currentSteps = 0;
            UpdateStepCounterDisplay();
            
            // Start the game by showing ONLY the Main Menu
            ShowPanel(_mainMenuPanel);

            _eventBus.Subscribe<StepCountChangedEvent>(OnStepCountChanged);
            _eventBus.Subscribe<LevelCompleteEvent>(OnLevelComplete);
            _eventBus.Subscribe<AllLevelsCompletedEvent>(evt => ShowPanel(_gameOverPanel));
            
            _eventBus.Subscribe<GameStartedEvent>(OnGameStarted); 
        }
        
        private void OnGameStarted(GameStartedEvent evt)
        {
            if (_levelText != null)
            {
                _levelText.text = $"LEVEL {evt.LevelNumber}";
            }
        }
        private void OnStepCountChanged(StepCountChangedEvent evt)
        {
            _currentSteps = evt.TotalSteps;
            UpdateStepCounterDisplay();
        }

        private void OnCellMoved(CellMovedEvent evt)
        {
            _currentSteps++;
            UpdateStepCounterDisplay();
        }

        private void OnLevelComplete(LevelCompleteEvent evt)
        {
            ServiceLocator.Get<AudioManager>().PlaySFX(SoundType.LevelComplete);
            
            // Use ShowPanel instead of SetActive to utilize the CanvasGroup logic
            ShowPanel(_levelCompletePanel);

            int earnedStars = CalculateStars(_currentSteps, evt.StarThresholds);
            Debug.Log($"[UIManager] Level Complete! Steps: {_currentSteps}. Stars Earned: {earnedStars}");

            if (_starIcons != null)
            {
                for (int i = 0; i < _starIcons.Length; i++)
                {
                    _starIcons[i].SetActive(i < earnedStars);
                }
            }            
        }

        private int CalculateStars(int stepsTaken, int[] thresholds)
        {
            if (thresholds == null || thresholds.Length < 3) return 1; 

            if (stepsTaken <= thresholds[0]) return 3;
            if (stepsTaken <= thresholds[1]) return 2;
            
            return 1; 
        }
        
        private void ShowPanel(CanvasGroup panelToShow)
        {
            // First, hide absolutely everything
            HidePanel(_hudPanel);
            HidePanel(_levelCompletePanel);
            HidePanel(_mainMenuPanel);
            HidePanel(_howToPlayPanel);
            HidePanel(_pausePanel);
            HidePanel(_gameOverPanel);
        
            // Then, show the specific requested panel
            if (panelToShow != null)
            {
                panelToShow.alpha = 1f;
                panelToShow.interactable = true;
                panelToShow.blocksRaycasts = true;
            }
        }
        
        private void HidePanel(CanvasGroup panel)
        {
            if (panel != null)
            {
                panel.alpha = 0f;
                panel.interactable = false;
                panel.blocksRaycasts = false;
            }
        }
        
        private void UpdateStepCounterDisplay()
        {
            if (_stepCounterText != null)
            {
                _stepCounterText.text = $"STEPS: {_currentSteps}";
            }
        }

        // --- PUBLIC BUTTON METHODS ---

        public void OnPlayClicked()
        {
            ServiceLocator.Get<AudioManager>().PlaySFX(SoundType.ButtonClick);
            
            // Hide the menu and show the gameplay HUD
            ShowPanel(_hudPanel);
            
            if (_eventBus != null)
            {
                _eventBus.Publish(new NewGameRequestedEvent());
            }
            
        }

        public void OnHowToPlayClicked()
        {
            ServiceLocator.Get<AudioManager>().PlaySFX(SoundType.ButtonClick);
            ShowPanel(_howToPlayPanel);
        }

        public void OnPauseClicked()
        {
            ServiceLocator.Get<AudioManager>().PlaySFX(SoundType.ButtonClick);
            ShowPanel(_pausePanel);
        }

        public void OnResumeClicked()
        {
            ShowPanel(_hudPanel);
            ServiceLocator.Get<AudioManager>().PlaySFX(SoundType.ButtonClick);
        }

        public void OnMainMenuClicked()
        {
            ServiceLocator.Get<AudioManager>().PlaySFX(SoundType.ButtonClick);
            ShowPanel(_mainMenuPanel);
            
            if (_eventBus != null)
            {
                _eventBus.Publish(new GameResetEvent());
            }
        }
        
        public void OnNextLevelClicked()
        {
            ServiceLocator.Get<AudioManager>().PlaySFX(SoundType.ButtonClick);
            
            if (_eventBus != null)
            {
                // Switch back to the active gameplay HUD
                ShowPanel(_hudPanel);
                
                // Fire the signal to the GameInitializer to cycle the level
                _eventBus.Publish(new NextLevelRequestedEvent());
            }
        }
        
        
        public void OnRestartLevelClicked()
        {
            ServiceLocator.Get<AudioManager>().PlaySFX(SoundType.ButtonClick);
            if (_eventBus != null)
            {
                ShowPanel(_hudPanel);
                
                _eventBus.Publish(new RestartLevelRequestedEvent());
            }
        }

        public void OnExitClicked()
        {
            ServiceLocator.Get<AudioManager>().PlaySFX(SoundType.ButtonClick);
            Debug.Log("Exiting Game...");
            Application.Quit();
        }

        public void OnUndoButtonClicked()
        {
            ServiceLocator.Get<AudioManager>().PlaySFX(SoundType.ButtonClick);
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
                _eventBus.Unsubscribe<GameStartedEvent>(OnGameStarted);
            }
        }
        
        

        private void OnDestroy()
        {
            Cleanup(); 
        }
    }
}