using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Level2 gibi sahnelerde NavMesh'i oyun basinda otomatik pisirir (editorde bake gerekmez).
/// Sahnedeki NavMeshSurface bilesenini bulur ve BuildNavMesh() cagirir.
/// Kapilar acilinca Rebake() ile yol tekrar hesaplanir.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class RuntimeNavMesh : MonoBehaviour
{
    public static RuntimeNavMesh Instance;
    Component surface;
    MethodInfo build, update;

    void Awake()
    {
        Instance = this;
        surface = FindSurface();
        if (surface == null)
        {
            Debug.LogWarning("RuntimeNavMesh: sahnede NavMeshSurface yok.");
            return;
        }
        Type t = surface.GetType();
        build = t.GetMethod("BuildNavMesh", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
        Rebake();
        PlaceAgents();
    }

    Component FindSurface()
    {
        foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            if (mb != null && mb.GetType().Name == "NavMeshSurface") return mb;
        return null;
    }

    public void Rebake()
    {
        if (surface != null && build != null) build.Invoke(surface, null);
    }

    void PlaceAgents()
    {
        foreach (var agent in FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None))
        {
            if (agent.isOnNavMesh) continue;
            NavMeshHit hit;
            if (NavMesh.SamplePosition(agent.transform.position, out hit, 3f, NavMesh.AllAreas))
            {
                agent.enabled = false;
                agent.transform.position = hit.position;
                agent.enabled = true;
            }
        }
    }
}
