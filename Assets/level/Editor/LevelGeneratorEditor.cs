using UnityEngine;
using System.Collections;
using UnityEditor;

[CustomEditor(typeof(LevelGenerator))]
public class LevelGeneratorEditor : Editor {
    public override void OnInspectorGUI() {
        LevelGenerator levelGen = (LevelGenerator)target;

        DrawDefaultInspector();

        if(GUILayout.Button("Generate")) {
            levelGen.Generate();
        }
    }
}