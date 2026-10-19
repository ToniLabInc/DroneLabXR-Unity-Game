using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Service Locator Pattern: Provides decoupled, global access to core application services
/// (e.g. ISessionService, IAuthService, DroneController, etc.) without hardcoded dependencies
/// or expensive runtime FindFirstObjectByType tree traversals.
/// </summary>
public static class ServiceLocator
{
    private static readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

    /// <summary>
    /// Registers a service instance against type T.
    /// </summary>
    /// <typeparam name="T">Service type or interface.</typeparam>
    /// <param name="service">The service instance to register.</param>
    public static void Register<T>(T service) where T : class
    {
        if (service == null)
        {
            Debug.LogWarning($"[ServiceLocator] Attempted to register null service for {typeof(T).Name}");
            return;
        }

        var type = typeof(T);
        _services[type] = service;
        Debug.Log($"[ServiceLocator] Registered service: {type.Name}");
    }

    /// <summary>
    /// Unregisters the service instance of type T.
    /// </summary>
    /// <typeparam name="T">Service type or interface.</typeparam>
    public static void Unregister<T>() where T : class
    {
        var type = typeof(T);
        if (_services.Remove(type))
        {
            Debug.Log($"[ServiceLocator] Unregistered service: {type.Name}");
        }
    }

    /// <summary>
    /// Retrieves a registered service of type T.
    /// Throws InvalidOperationException if the service is not found and cannot be located.
    /// </summary>
    /// <typeparam name="T">Service type or interface.</typeparam>
    /// <returns>The resolved service instance.</returns>
    public static T Get<T>() where T : class
    {
        if (TryGet<T>(out var service))
        {
            return service;
        }
        throw new InvalidOperationException($"[ServiceLocator] Service not registered or found for type: {typeof(T).Name}");
    }

    /// <summary>
    /// Safely attempts to retrieve a registered service of type T.
    /// If not registered in cache, falls back to finding it in the active scene and caching it.
    /// </summary>
    /// <typeparam name="T">Service type or interface.</typeparam>
    /// <param name="service">Outputs the resolved service instance if found; otherwise, null.</param>
    /// <returns><c>true</c> if the service was resolved; otherwise, <c>false</c>.</returns>
    public static bool TryGet<T>(out T service) where T : class
    {
        var type = typeof(T);

        if (_services.TryGetValue(type, out var obj) && obj != null)
        {
            // Handle Unity Object destruction check
            if (obj is UnityEngine.Object unityObj && unityObj == null)
            {
                _services.Remove(type);
            }
            else
            {
                service = (T)obj;
                return true;
            }
        }

        // Automatic fallback: If T is a MonoBehaviour or Interface, attempt scene resolution and cache
        if (typeof(UnityEngine.Object).IsAssignableFrom(type) || type.IsInterface)
        {
            var found = UnityEngine.Object.FindFirstObjectByType(type) as T;
            if (found != null)
            {
                Register<T>(found);
                service = found;
                return true;
            }
        }

        service = null;
        return false;
    }

    /// <summary>
    /// Clears all registered services. Useful during scene transitions or unit tests.
    /// </summary>
    public static void Clear()
    {
        _services.Clear();
    }
}
