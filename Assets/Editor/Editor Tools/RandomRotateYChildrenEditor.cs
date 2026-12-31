using UnityEngine;
using UnityEditor;

/// <summary>
/// 编辑器工具 - 随机旋转选中物体下所有直接子物体的 Y 轴
/// </summary>
public static class RandomRotateYChildrenEditor
{
    [MenuItem("GameObject/随机旋转子物体 (仅Y轴)", false, 31)]
    [MenuItem("Tools/随机旋转子物体 (仅Y轴)", false, 201)]
    private static void RandomRotateYChildren()
    {
        GameObject[] selectedObjects = Selection.gameObjects;

        if (selectedObjects == null || selectedObjects.Length == 0)
        {
            EditorUtility.DisplayDialog("提示", "请先在场景中选中一个或多个游戏对象。", "确定");
            return;
        }

        int totalRotated = 0;

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("随机旋转子物体 Y 轴");

        foreach (GameObject obj in selectedObjects)
        {
            if (obj == null) continue;

            Transform parentTransform = obj.transform;
            int childCount = parentTransform.childCount;

            if (childCount == 0)
            {
                Debug.Log($"{obj.name} 没有子物体，跳过。");
                continue;
            }

            for (int i = 0; i < childCount; i++)
            {
                Transform child = parentTransform.GetChild(i);
                Undo.RecordObject(child, "随机旋转子物体 Y 轴");

                // 获取当前本地旋转，仅修改 Y 轴
                Vector3 currentEuler = child.localEulerAngles;
                currentEuler.y = Random.Range(0f, 360f);
                child.localEulerAngles = currentEuler;
                totalRotated++;
            }
        }

        SceneView.RepaintAll();
        EditorUtility.SetDirty(Selection.activeObject);

        EditorUtility.DisplayDialog("完成", $"已随机旋转 {totalRotated} 个子物体的 Y 轴。", "确定");
        Debug.Log($"[随机旋转子物体 Y 轴] 共旋转 {totalRotated} 个子物体。");
    }

    [MenuItem("GameObject/随机旋转子物体 (仅Y轴)", true)]
    [MenuItem("Tools/随机旋转子物体 (仅Y轴)", true)]
    private static bool ValidateRandomRotateYChildren()
    {
        return Selection.gameObjects != null && Selection.gameObjects.Length > 0;
    }
}