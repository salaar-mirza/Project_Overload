using ProjectOverload.Core.Events;
using ProjectOverload.Core.Models;
using ProjectOverload.Core.Services;
using ProjectOverload.Core.Interfaces;
using UnityEngine;

namespace ProjectOverload.Core.Presenters
{
    /// <summary>
    /// Acts as the ruleset mediator between player input and the GridModel.
    /// Evaluates movement requests and enforces puzzle mechanics.
    /// </summary>
    public class SciFiReactorPresenter : IService
    {
        private EventBus _eventBus;
        private GridModel _gridModel;

        public void Initialize()
        {
            _eventBus = ServiceLocator.Get<EventBus>();
            _gridModel = ServiceLocator.Get<GridModel>();

            _eventBus.Subscribe<TryMoveEvent>(OnTryMove);
        }

        private void OnTryMove(TryMoveEvent moveEvent)
        {
            // TODO: Implement grid validation and cell pushing mechanics
            Debug.Log("[SciFiReactorPresenter] Validating move request against GridModel.");
        }

        public void Cleanup()
        {
            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<TryMoveEvent>(OnTryMove);
            }
        }
    }
}