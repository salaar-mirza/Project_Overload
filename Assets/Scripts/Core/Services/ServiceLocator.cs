using System;
using System.Collections.Generic;
using ProjectOverload.Core.Interfaces;
using UnityEngine; // Only used for Debug.LogError, acceptable in the Core layer for standard logging

namespace ProjectOverload.Core.Services
{
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, IService> _services = new Dictionary<Type, IService>();

        public static void Register<T>(T service) where T : IService
        {
            Type type = typeof(T);
            
            if (_services.ContainsKey(type))
            {
                Debug.LogWarning($"[ServiceLocator] Service of type {type} is already registered. Overwriting is not allowed.");
                return;
            }

            _services.Add(type, service);
        }

        public static T Get<T>() where T : IService
        {
            Type type = typeof(T);
            
            if (_services.TryGetValue(type, out IService service))
            {
                return (T)service;
            }

            // Failing fast is crucial in architecture. If a service is missing, we need to know immediately.
            throw new Exception($"[ServiceLocator] Service of type {type} not found. Did you forget to register it in the bootstrapper?");
        }

        public static void Clear()
        {
            _services.Clear();
        }
    }
}