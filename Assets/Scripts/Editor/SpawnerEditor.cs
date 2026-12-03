using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(Spawner))]
public class SpawnerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var spawner = (Spawner)target;

        if (GUILayout.Button("Gimme Cube.."))
        {
            spawner.SpawnCube();
        }

        if (GUILayout.Button("Destroy All Cubes!"))
        {
            spawner.RemoveCubes();
        }
    }
}