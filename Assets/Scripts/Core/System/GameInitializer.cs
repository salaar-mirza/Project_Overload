using UnityEngine;
using ProjectOverload.Core.Services;
using ProjectOverload.Core.Models;
using ProjectOverload.Core.Commands;
using ProjectOverload.Core.Presenters;
using ProjectOverload.Core.Data; 
namespace ProjectOverload.Core.System
{
    /// <summary>
    /// Acts as the Composition Root for the application.
    /// Responsible for instantiating core services, injecting dependencies, and starting the game loop.
    /// </summary>
    public class GameInitializer : MonoBehaviour
    {
        [Header("Level Configuration")]
        [SerializeField] private LevelConfig _startingLevel; // Drag and drop your ScriptableObject here in the Inspector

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
            
            // Optional: Register with ServiceLocator if other systems (like UI) need global access.
            // While we use constructor injection for core logic, UI often benefits from the Locator.
            ServiceLocator.Register<EventBus>(_eventBus);
            ServiceLocator.Register<GridModel>(_gridModel);
            ServiceLocator.Register<CommandManager>(_commandManager);
        }

        private void Start()
        {
            if (_startingLevel != null)
            {
                // Initialize the pure data model with the designer's configuration
                _gridModel.LoadLevel(_startingLevel);
                Debug.Log($"[GameInitializer] Level Loaded: {_startingLevel.name}. Grid Size: {_gridModel.Width}x{_gridModel.Height}");
            }
            else
            {
                Debug.LogWarning("[GameInitializer] No LevelConfig assigned! The GridModel is empty.");
            }
        }

        private void InitializeServices()
        {
            // Instantiate the pure C# classes
            _eventBus = new EventBus();
            _gridModel = new GridModel();
            _commandManager = new CommandManager();
        }

        private void InitializePresenters()
        {
            // Constructor Injection: Pass the required services into the Presenter
            _gamePresenter = new SciFiReactorPresenter(_eventBus, _gridModel, _commandManager);
            
            // Start listening for events
            _gamePresenter.Initialize();
        }

        private void OnDestroy()
        {
            // Clean up event subscriptions when the scene changes or the game closes
            if (_gamePresenter != null)
            {
                _gamePresenter.Cleanup();
            }

            // Clear global services
            ServiceLocator.Clear();
        }
    }
}