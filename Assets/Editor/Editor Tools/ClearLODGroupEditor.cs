using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// 编辑器工具 - 清除选中物体下所有子物体的 LOD Group 组件
/// </summary>
public static class ClearLODGroupEditor
{
    [MenuItem("GameObject/清除子物体 LOD Group", false, 30)]
    [MenuItem("Tools/清除子物体 LOD Group", false, 200)]
    private static void ClearLODGroupsOnChildren()
    {
        GameObject[] selectedObjects = Selection.gameObjects;

        if (selectedObjects == null || selectedObjects.Length == 0)
        {
            EditorUtility.DisplayDialog("提示", "请先在场景中选中一个或多个游戏对象。", "确定");
            return;
        }

        HashSet<LODGroup> groupsToDelete = new HashSet<LODGroup>();

        foreach (GameObject obj in selectedObjects)
        {
            if (obj == null) continue;

            LODGroup[] childGroups = obj.GetComponentsInChildren<LODGroup>(true);

            foreach (LODGroup group in childGroups)
            {
                // 排除选中物体自身的 LOD Group
                if (group.gameObject != obj)
                {
                    groupsToDelete.Add(group);
                }
            }
        }

        if (groupsToDelete.Count == 0)
        {
            EditorUtility.DisplayDialog("提示", "选中的物体下没有找到任何子物体上的 LOD Group 组件。", "确定");
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("清除子物体 LOD Group");

        int deletedCount = 0;
        foreach (LODGroup group in groupsToDelete)
        {
            if (group != null)
            {
                Undo.DestroyObjectImmediate(group);
                deletedCount++;
            }
        }

        SceneView.RepaintAll();
        EditorUtility.SetDirty(Selection.activeObject);

        EditorUtility.DisplayDialog("完成", $"已成功清除 {deletedCount} 个 LOD Group 组件。", "确定");
        Debug.Log($"[清除子物体 LOD Group] 共清除 {deletedCount} 个组件。");
    }

    [MenuItem("GameObject/清除子物体 LOD Group", true)]
    [MenuItem("Tools/清除子物体 LOD Group", true)]
    private static bool ValidateClearLODGroups()
    {
        return Selection.gameObjects != null && Selection.gameObjects.Length > 0;
    }
}