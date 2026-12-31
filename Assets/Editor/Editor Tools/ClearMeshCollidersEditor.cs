using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// 编辑器工具 - 清除选中物体下所有子物体的Mesh Collider组件
/// </summary>
public static class ClearMeshCollidersEditor
{
    [MenuItem("GameObject/清除子物体 Mesh Collider", false, 30)]
    [MenuItem("Tools/清除子物体 Mesh Collider", false, 200)]
    private static void ClearMeshCollidersOnChildren()
    {
        // 获取当前选中的游戏对象
        GameObject[] selectedObjects = Selection.gameObjects;

        if (selectedObjects == null || selectedObjects.Length == 0)
        {
            EditorUtility.DisplayDialog("提示", "请先在场景中选中一个或多个游戏对象。", "确定");
            return;
        }

        // 用于存储所有待删除的MeshCollider组件（去重）
        HashSet<MeshCollider> collidersToDelete = new HashSet<MeshCollider>();

        // 遍历每个选中的物体，收集其子物体（不包括自身）上的MeshCollider组件
        foreach (GameObject obj in selectedObjects)
        {
            if (obj == null) continue;

            // 获取该物体下所有子物体（包括非激活状态）的MeshCollider组件
            MeshCollider[] childColliders = obj.GetComponentsInChildren<MeshCollider>(true);

            foreach (MeshCollider collider in childColliders)
            {
                // 排除选中物体自身的MeshCollider（只清除子物体）
                if (collider.gameObject != obj)
                {
                    collidersToDelete.Add(collider);
                }
            }
        }

        // 如果没有找到任何需要删除的组件
        if (collidersToDelete.Count == 0)
        {
            EditorUtility.DisplayDialog("提示", "选中的物体下没有找到任何子物体上的Mesh Collider组件。", "确定");
            return;
        }

        // 开始一个Undo组，便于一次性撤销所有删除操作
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("清除子物体 Mesh Collider");

        int deletedCount = 0;
        // 逐个删除组件并记录Undo
        foreach (MeshCollider collider in collidersToDelete)
        {
            if (collider != null)
            {
                // 使用Undo.DestroyObjectImmediate来记录删除，支持撤销
                Undo.DestroyObjectImmediate(collider);
                deletedCount++;
            }
        }

        // 刷新场景视图和Inspector面板
        SceneView.RepaintAll();
        EditorUtility.SetDirty(Selection.activeObject);

        // 显示操作结果
        EditorUtility.DisplayDialog("完成", $"已成功清除 {deletedCount} 个Mesh Collider组件。", "确定");
        Debug.Log($"[清除子物体 Mesh Collider] 共清除 {deletedCount} 个组件。");
    }

    // 验证菜单项是否可用（仅当有选中物体时启用）
    [MenuItem("GameObject/清除子物体 Mesh Collider", true)]
    [MenuItem("Tools/清除子物体 Mesh Collider", true)]
    private static bool ValidateClearMeshColliders()
    {
        return Selection.gameObjects != null && Selection.gameObjects.Length > 0;
    }
}