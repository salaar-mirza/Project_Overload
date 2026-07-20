using System;
using System.Collections.Generic;
using ProjectOverload.Core.Interfaces;

namespace ProjectOverload.Core.Services
{
    public class EventBus : IService
    {
        // Using a HashSet internally to prevent duplicate subscriptions
        private readonly Dictionary<Type, HashSet<Delegate>> _subscribers = new Dictionary<Type, HashSet<Delegate>>();

        public void Subscribe<TEvent>(Action<TEvent> callback)
        {
            // TODO: Add callback to the HashSet safely
        }

        public void Unsubscribe<TEvent>(Action<TEvent> callback)
        {
            // TODO: Remove callback from the HashSet
        }

        public void Publish<TEvent>(TEvent eventData)
        {
            // TODO: Invoke all callbacks for this event type
        }

        public void ClearAll()
        {
            // TODO: Clear the dictionary to prevent memory leaks on scene reload or game reset
        }
    }
}