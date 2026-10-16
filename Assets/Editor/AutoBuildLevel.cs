using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

[InitializeOnLoad]
public static class AutoBuildLevel
{
    const string ScenePath = "Assets/Scenes/Level1.unity";
    const string MarkerTile = "Assets/Tiles/Terrain/Grass_Top.asset";
    const string TriedKey = "AutoBuildLevel.Tried";

    static AutoBuildLevel()
    {
        if (Application.isBatchMode) return;
        EditorApplication.delayCall += TryBuild;
    }

    static void TryBuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += TryBuild;
            return;
        }
        if (SessionState.GetBool(TriedKey, false) || !NeedsBuild()) return;
        SessionState.SetBool(TriedKey, true);

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            if (SceneManager.GetSceneAt(i).isDirty)
            {
                Debug.LogWarning("[AutoBuildLevel] Level1 perlu dibuat, tapi ada scene yang belum disimpan. Simpan scene lalu jalankan Tools > Platformer > Build Level Scene.");
                return;
            }
        }

        Debug.Log("[AutoBuildLevel] Level1 belum ada atau masih versi lama, membuat ulang otomatis...");
        if (GameSceneBuilder.Build()) EditorSceneManager.OpenScene(ScenePath);
    }

    static bool NeedsBuild()
    {
        if (!File.Exists(ScenePath)) return true;
        if (AssetDatabase.LoadAssetAtPath<Tile>(MarkerTile) == null) return true;
        return !File.ReadAllText(ScenePath).Contains("Tilemap:");
    }
}
