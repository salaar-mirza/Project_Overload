using UnityEngine;
using ProjectOverload.Core.Services;
using ProjectOverload.Core.Models;
using ProjectOverload.Core.Commands;
using ProjectOverload.Core.Presenters;
using ProjectOverload.Core.Data; 
using ProjectOverload.Core.Events; 

namespace ProjectOverload.Core.System
{
    /// <summary>
    /// The application's Composition Root.
    /// Initializes and wires up all core services, models, and presenters at startup.
    /// </summary>
    public class GameInitializer : MonoBehaviour
    {
        [Header("Level Configuration")]
        [Tooltip("Place all your LevelConfig assets here in order.")]
        [SerializeField] private LevelConfig[] _levels;
        
        [Header("UI Manager")]
        [SerializeField] private UnityViews.UI.UIManager _uiManager;
        [Header("Audio Manager")]
        [SerializeField] private AudioManager _audioManager;

        // Core Services
        private EventBus _eventBus;
        private GridModel _gridModel;
        private CommandManager _commandManager;

        // Presenters
        private SciFiReactorPresenter _gamePresenter;
        
        private int _currentLevelIndex = 0;

        private void Awake()
        {
            InitializeServices();
            InitializePresenters();
            _uiManager.Initialize(_eventBus);
            
            // Register core systems for easy access by other parts of the application.
            ServiceLocator.Register<EventBus>(_eventBus);
            ServiceLocator.Register<GridModel>(_gridModel);
            ServiceLocator.Register<CommandManager>(_commandManager);
            ServiceLocator.Register<AudioManager>(_audioManager);
            
            // Subscribe to game flow events from the UI.
            _eventBus.Subscribe<NextLevelRequestedEvent>(OnNextLevelRequested);
            _eventBus.Subscribe<RestartLevelRequestedEvent>(OnRestartRequested);
            _eventBus.Subscribe<NewGameRequestedEvent>(OnNewGameRequested);
            
            // Pre-load the first level's data into the model. Visuals are not spawned yet.
            LoadLevelAtIndex(0);
            //Audio
            _audioManager.Initialize();
            ServiceLocator.Get<AudioManager>().PlayBGM(SoundType.BgmMain);
        }
        
        private void OnDestroy()
        {
            // Unsubscribe from events to prevent memory leaks when the scene is unloaded.
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<NextLevelRequestedEvent>(OnNextLevelRequested);
                _eventBus.Unsubscribe<RestartLevelRequestedEvent>(OnRestartRequested);
                _eventBus.Unsubscribe<NewGameRequestedEvent>(OnNewGameRequested);
            }

            _gamePresenter?.Cleanup();
            ServiceLocator.Clear();
        }

        // --- Event Handlers ---

        private void OnNextLevelRequested(NextLevelRequestedEvent evt)
        {
            _currentLevelIndex++;

            if (_currentLevelIndex < _levels.Length)
            {
                ResetAndStartLevel();
            }
            else
            {
                // The player has completed the final level.
                _eventBus.Publish(new AllLevelsCompletedEvent());
            }
        }
        
        private void OnRestartRequested(RestartLevelRequestedEvent evt)
        {
            // Reloads the current level from its initial state.
            ResetAndStartLevel();
        }

        private void OnNewGameRequested(NewGameRequestedEvent evt)
        {
            // Go back to the first level.
            _currentLevelIndex = 0;
            ResetAndStartLevel();
        }

        // --- Initialization ---

        private void InitializeServices()
        {
            _eventBus = new EventBus();
            _gridModel = new GridModel();
            _commandManager = new CommandManager(_eventBus);
        }

        private void InitializePresenters()
        {            
            _gamePresenter = new SciFiReactorPresenter(_eventBus, _gridModel, _commandManager);
            _gamePresenter.Initialize();
        }

        // --- Helper Methods ---

        private void LoadLevelAtIndex(int index)
        {
            if (_levels != null && index >= 0 && index < _levels.Length)
            {
                _gridModel.LoadLevel(_levels[index]);
                Debug.Log($"[GameInitializer] Level data loaded: {_levels[index].name}");
            }
            else
            {
                Debug.LogError($"[GameInitializer] Failed to load level. Index {index} is out of bounds.");
            }
        }

        /// <summary>
        /// A central method to handle the logic for starting or restarting a level.
        /// </summary>
        private void ResetAndStartLevel()
        {
            // Resets command history (e.g., step counter).
            _commandManager.ClearHistory();

            // Loads the clean level data into the model.
            LoadLevelAtIndex(_currentLevelIndex);

            // Signals the view to destroy old GameObjects and create new ones.
            _eventBus.Publish(new GameResetEvent());
            _eventBus.Publish(new GameStartedEvent(_currentLevelIndex + 1));
        }
    }
}