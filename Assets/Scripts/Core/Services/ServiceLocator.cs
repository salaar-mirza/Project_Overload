using System;
using System.Collections.Generic;
using ProjectOverload.Core.Interfaces;

namespace ProjectOverload.Core.Services
{
    public static class ServiceLocator
    {
        // Holds our registered services
        private static readonly Dictionary<Type, IService> _services = new Dictionary<Type, IService>();

        public static void Register<T>(T service) where T : IService
        {
            // TODO: Implement registration logic
            throw new NotImplementedException();
        }

        public static T Get<T>() where T : IService
        {
            // TODO: Implement retrieval logic
            throw new NotImplementedException();
        }

        public static void Clear()
        {
            _services.Clear();
        }
    }
}