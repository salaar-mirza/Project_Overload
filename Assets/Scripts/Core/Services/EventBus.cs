using System;
using System.Collections.Generic;
using ProjectOverload.Core.Interfaces;

namespace ProjectOverload.Core.Services
{
    public class EventBus : IService
    {
        private readonly Dictionary<Type, HashSet<Delegate>> _subscribers = new Dictionary<Type, HashSet<Delegate>>();

        public void Subscribe<TEvent>(Action<TEvent> callback)
        {
            Type eventType = typeof(TEvent);

            if (!_subscribers.ContainsKey(eventType))
            {
                _subscribers[eventType] = new HashSet<Delegate>();
            }

            _subscribers[eventType].Add(callback);
        }

        public void Unsubscribe<TEvent>(Action<TEvent> callback)
        {
            Type eventType = typeof(TEvent);

            if (_subscribers.TryGetValue(eventType, out var eventSubscribers))
            {
                eventSubscribers.Remove(callback);
                
                // Memory cleanup: If no one is listening anymore, remove the HashSet for this event
                if (eventSubscribers.Count == 0)
                {
                    _subscribers.Remove(eventType);
                }
            }
        }

        public void Publish<TEvent>(TEvent eventData)
        {
            Type eventType = typeof(TEvent);

            if (_subscribers.TryGetValue(eventType, out var eventSubscribers))
            {
                // We iterate over the HashSet and explicitly cast to Action<TEvent>.
                // This completely avoids the massive performance cost of DynamicInvoke.
                foreach (var del in eventSubscribers)
                {
                    if (del is Action<TEvent> action)
                    {
                        action.Invoke(eventData);
                    }
                }
            }
        }

        public void ClearAll()
        {
            _subscribers.Clear();
        }
    }
}