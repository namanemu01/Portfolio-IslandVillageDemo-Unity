using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

static class OpenCamp
{
    [MenuItem("Island/Open Camp")]
    static void Open()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        const string path = "Assets/A1_Camp.unity";
        if (System.IO.File.Exists(path))
        {
            EditorSceneManager.OpenScene(path);
            return;
        }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        new GameObject("Camp").AddComponent<Camp>();
        if (!EditorSceneManager.SaveScene(scene, path))
            Debug.LogError("Could not save camp scene");
    }
}
