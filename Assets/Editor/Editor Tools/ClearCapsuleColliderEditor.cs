using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// 编辑器工具 - 清除选中物体下所有子物体的 Capsule Collider 组件
/// </summary>
public static class ClearCapsuleColliderEditor
{
    [MenuItem("GameObject/清除子物体 Capsule Collider", false, 30)]
    [MenuItem("Tools/清除子物体 Capsule Collider", false, 200)]
    private static void ClearCapsuleCollidersOnChildren()
    {
        GameObject[] selectedObjects = Selection.gameObjects;

        if (selectedObjects == null || selectedObjects.Length == 0)
        {
            EditorUtility.DisplayDialog("提示", "请先在场景中选中一个或多个游戏对象。", "确定");
            return;
        }

        HashSet<CapsuleCollider> collidersToDelete = new HashSet<CapsuleCollider>();

        foreach (GameObject obj in selectedObjects)
        {
            if (obj == null) continue;

            CapsuleCollider[] childColliders = obj.GetComponentsInChildren<CapsuleCollider>(true);

            foreach (CapsuleCollider collider in childColliders)
            {
                // 排除选中物体自身的 CapsuleCollider
                if (collider.gameObject != obj)
                {
                    collidersToDelete.Add(collider);
                }
            }
        }

        if (collidersToDelete.Count == 0)
        {
            EditorUtility.DisplayDialog("提示", "选中的物体下没有找到任何子物体上的 Capsule Collider 组件。", "确定");
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("清除子物体 Capsule Collider");

        int deletedCount = 0;
        foreach (CapsuleCollider collider in collidersToDelete)
        {
            if (collider != null)
            {
                Undo.DestroyObjectImmediate(collider);
                deletedCount++;
            }
        }

        SceneView.RepaintAll();
        EditorUtility.SetDirty(Selection.activeObject);

        EditorUtility.DisplayDialog("完成", $"已成功清除 {deletedCount} 个 Capsule Collider 组件。", "确定");
        Debug.Log($"[清除子物体 Capsule Collider] 共清除 {deletedCount} 个组件。");
    }

    [MenuItem("GameObject/清除子物体 Capsule Collider", true)]
    [MenuItem("Tools/清除子物体 Capsule Collider", true)]
    private static bool ValidateClearCapsuleColliders()
    {
        return Selection.gameObjects != null && Selection.gameObjects.Length > 0;
    }
}