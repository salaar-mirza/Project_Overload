using UnityEngine;
using ProjectOverload.Core.Services;
using ProjectOverload.Core.Models;
using ProjectOverload.Core.Commands;
using ProjectOverload.Core.Presenters;
using ProjectOverload.Core.Data; 
namespace ProjectOverload.Core.System
{
    /// <summary>
    /// The application's Composition Root.
    /// Initializes and wires up all core services, models, and presenters at startup.
    /// </summary>
    public class GameInitializer : MonoBehaviour
    {
        [Header("Level Configuration")]
        [SerializeField] private LevelConfig _startingLevel;
        
        [Header("UI Manager")]
        [SerializeField] private UnityViews.UI.UIManager _uiManager;

        // Core Services
        private EventBus _eventBus;
        private GridModel _gridModel;
        private CommandManager _commandManager;

        // Presenters
        private SciFiReactorPresenter _gamePresenter;

        private void Awake()
        {
            InitializeServices();
            InitializePresenters();
            _uiManager.Initialize(_eventBus);
            
            // Register services for global access. While core logic uses constructor injection,
            // other systems (like UI) can use the ServiceLocator for convenience.
            ServiceLocator.Register<EventBus>(_eventBus);
            ServiceLocator.Register<GridModel>(_gridModel);
            ServiceLocator.Register<CommandManager>(_commandManager);
            
            // LOAD THE LEVEL IN AWAKE BEFORE ANY OTHER SCRIPTS CALL START()
            if (_startingLevel != null)
            {
                _gridModel.LoadLevel(_startingLevel);
                Debug.Log($"[GameInitializer] Level Loaded: {_startingLevel.name}. Grid Size: {_gridModel.Width}x{_gridModel.Height}");
            }
            else
            {
                Debug.LogWarning("[GameInitializer] No LevelConfig assigned! The GridModel is empty.");
            }
            
        }

        private void Start()
        {
            /*if (_startingLevel != null)
            {
                // Initialize the data model with the designer's level configuration.
                _gridModel.LoadLevel(_startingLevel);
                Debug.Log($"[GameInitializer] Level Loaded: {_startingLevel.name}. Grid Size: {_gridModel.Width}x{_gridModel.Height}");
            }
            else
            {
                Debug.LogWarning("[GameInitializer] No LevelConfig assigned! The GridModel is empty.");
            }*/
        }

        private void InitializeServices()
        {
            // Create instances of core, non-MonoBehaviour services.
            _eventBus = new EventBus();
            _gridModel = new GridModel();
            _commandManager = new CommandManager(_eventBus);
        }

        private void InitializePresenters()
        {            
            // Use constructor injection to provide the presenter with its dependencies.
            _gamePresenter = new SciFiReactorPresenter(_eventBus, _gridModel, _commandManager);
            
            // The presenter now subscribes to events.
            _gamePresenter.Initialize();
        }

        private void OnDestroy()
        {
            // Unsubscribe from events to prevent memory leaks when the scene unloads.
            _gamePresenter?.Cleanup();

            // Clear the ServiceLocator to avoid issues on scene reloads.
            ServiceLocator.Clear();
        }
    }
}