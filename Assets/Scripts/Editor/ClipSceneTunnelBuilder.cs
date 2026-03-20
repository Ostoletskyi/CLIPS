using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ClipSceneTunnelBuilder
{
    [MenuItem("Tools/Clip Scene/Create Base Tunnel")]
    public static void CreateBaseTunnel()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid())
        {
            Debug.LogWarning("Create Base Tunnel skipped: no active scene.");
            return;
        }

        var log = new StringBuilder();
        GameObject clipRoot = GameObject.Find("ClipRoot");

        if (clipRoot == null)
        {
            clipRoot = new GameObject("ClipRoot");
            Undo.RegisterCreatedObjectUndo(clipRoot, "Create ClipRoot");
            log.AppendLine("Created ClipRoot.");
        }
        else
        {
            Undo.RegisterCompleteObjectUndo(clipRoot, "Update ClipRoot");
            log.AppendLine("ClipRoot already exists. Missing elements will be added.");
        }

        EnsureCube(clipRoot.transform, "TunnelFloor", new Vector3(0f, -1f, 10f), new Vector3(12f, 0.2f, 60f), log);
        EnsureCube(clipRoot.transform, "TunnelWall_Left", new Vector3(-6f, 2f, 10f), new Vector3(0.2f, 6f, 60f), log);
        EnsureCube(clipRoot.transform, "TunnelWall_Right", new Vector3(6f, 2f, 10f), new Vector3(0.2f, 6f, 60f), log);
        EnsureCube(clipRoot.transform, "TunnelCeiling", new Vector3(0f, 5f, 10f), new Vector3(12f, 0.2f, 60f), log);
        EnsureCube(clipRoot.transform, "TunnelBack", new Vector3(0f, 2f, 40f), new Vector3(12f, 6f, 0.2f), log);

        EnsureCube(clipRoot.transform, "LightStrip_Left_01", new Vector3(-5.75f, 0.5f, 0f), new Vector3(0.08f, 0.35f, 40f), log);
        EnsureCube(clipRoot.transform, "LightStrip_Right_01", new Vector3(5.75f, 0.5f, 0f), new Vector3(0.08f, 0.35f, 40f), log);
        EnsureCube(clipRoot.transform, "LightStrip_Left_02", new Vector3(-5.75f, 3.5f, 0f), new Vector3(0.08f, 0.35f, 40f), log);
        EnsureCube(clipRoot.transform, "LightStrip_Right_02", new Vector3(5.75f, 3.5f, 0f), new Vector3(0.08f, 0.35f, 40f), log);

        Selection.activeGameObject = clipRoot;
        EditorSceneManager.MarkSceneDirty(scene);

        log.AppendLine("Base tunnel setup complete.");
        Debug.Log(log.ToString());
    }

    private static void EnsureCube(Transform parent, string objectName, Vector3 localPosition, Vector3 localScale, StringBuilder log)
    {
        Transform child = parent.Find(objectName);
        if (child != null)
        {
            log.AppendLine($"Skipped existing object: {objectName}");
            return;
        }

        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = objectName;
        Undo.RegisterCreatedObjectUndo(cube, $"Create {objectName}");

        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = localPosition;
        cube.transform.localRotation = Quaternion.identity;
        cube.transform.localScale = localScale;

        log.AppendLine($"Created object: {objectName}");
    }
}
