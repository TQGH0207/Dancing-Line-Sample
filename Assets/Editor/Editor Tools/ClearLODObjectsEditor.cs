using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Text.RegularExpressions;

/// <summary>
/// 编辑器工具 - 清除选中物体下所有子物体中名字包含 LOD1/LOD2/LOD3/LOD4 的物体
/// </summary>
public static class ClearLODObjectsEditor
{
    // 定义需要匹配的 LOD 关键词列表
    private static readonly string[] LOD_PATTERNS = new string[] { "LOD1", "LOD2", "LOD3", "LOD4" , "LOD5" , "LOD6"};

    [MenuItem("GameObject/清除子物体 LOD1-LOD4 物体", false, 30)]
    [MenuItem("Tools/清除子物体 LOD1-LOD4 物体", false, 200)]
    private static void ClearLODObjects()
    {
        GameObject[] selectedObjects = Selection.gameObjects;

        if (selectedObjects == null || selectedObjects.Length == 0)
        {
            EditorUtility.DisplayDialog("提示", "请先在场景中选中一个或多个游戏对象。", "确定");
            return;
        }

        // 收集所有需要删除的物体（去重）
        HashSet<GameObject> objectsToDelete = new HashSet<GameObject>();

        foreach (GameObject obj in selectedObjects)
        {
            if (obj == null) continue;

            // 获取所有子物体（包括非激活状态），不包含自身
            Transform[] allTransforms = obj.GetComponentsInChildren<Transform>(true);

            foreach (Transform childTransform in allTransforms)
            {
                GameObject child = childTransform.gameObject;
                // 排除选中物体自身
                if (child == obj) continue;

                string name = child.name;
                // 检查名字是否包含任一 LOD 模式（区分大小写）
                foreach (string pattern in LOD_PATTERNS)
                {
                    if (name.Contains(pattern))
                    {
                        objectsToDelete.Add(child);
                        break; // 匹配一个即可，跳出内层循环
                    }
                }
            }
        }

        if (objectsToDelete.Count == 0)
        {
            EditorUtility.DisplayDialog("提示", "选中的物体下没有找到任何名字包含 LOD1/LOD2/LOD3/LOD4 的子物体。", "确定");
            return;
        }

        // 开始撤销组
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("清除 LOD1-LOD4 子物体");

        int deletedCount = 0;
        foreach (GameObject go in objectsToDelete)
        {
            if (go != null)
            {
                Undo.DestroyObjectImmediate(go);
                deletedCount++;
            }
        }

        SceneView.RepaintAll();
        EditorUtility.SetDirty(Selection.activeObject);

        EditorUtility.DisplayDialog("完成", $"已成功清除 {deletedCount} 个 LOD 物体。", "确定");
        Debug.Log($"[清除 LOD 物体] 共清除 {deletedCount} 个物体。");
    }

    [MenuItem("GameObject/清除子物体 LOD1-LOD4 物体", true)]
    [MenuItem("Tools/清除子物体 LOD1-LOD4 物体", true)]
    private static bool ValidateClearLODObjects()
    {
        return Selection.gameObjects != null && Selection.gameObjects.Length > 0;
    }
}