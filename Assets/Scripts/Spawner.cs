using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Spawner : MonoBehaviour
{
    [SerializeField]
    private Transform m_CubePrefab;
    [SerializeField, Range(1, 500)]
    private int m_TimeStep;
    [SerializeField]
    private RigidbodyInterpolation m_InterpolationMode;

    private PhysicsSceneExtended m_PhysicsScene;
    private readonly List<GameObject> m_Cubes = new List<GameObject>();

    void Start()
    {
        var currentScene = SceneManager.GetActiveScene();
        m_PhysicsScene = new PhysicsSceneExtended(currentScene.GetPhysicsScene());

        StartCoroutine(AfterFixedUpdate());
    }

    private IEnumerator AfterFixedUpdate()
    {
        while (true)
        {
            yield return new WaitForFixedUpdate();

            // With Articulations want to update our 2 poses AFTER the Simulation has ran.
            // That's because we don't have access to ArticulationBody.position/rotation properties
            // which are not affected by our interpolation logic like on Rigidbodies.

            // If you're using automatic simulation, WaitForFixedUpdate is a decent spot
            m_PhysicsScene.StoreInterpolateBodyTransforms();
        }
    }

    private void FixedUpdate()
    {
        // Update the last simulation step size and the total elapsed time
        m_PhysicsScene.UpdateTime(Time.fixedDeltaTime);
    }

    void Update()
    {
        Time.fixedDeltaTime = 1f / m_TimeStep;

        // Run the interpolation with the current game time
        // This need to be fancier if you're loading the scene later
        m_PhysicsScene.InterpolateBodies(Time.time);
    }

    public void SpawnCube()
    {
        var spawnedPrefab = Instantiate(m_CubePrefab).transform;
        m_Cubes.Add(spawnedPrefab.gameObject);

        var allArticulations = spawnedPrefab.GetComponentsInChildren<ArticulationBody>();

        foreach (var ab in allArticulations)
            m_PhysicsScene.AddInterpolatedArticulationBody(ab, m_InterpolationMode);
    }

    public void RemoveCubes()
    {
        m_PhysicsScene.ClearInterpolatedRigidbodies();

        foreach (var cube in m_Cubes)
            Destroy(cube);
    }
}
