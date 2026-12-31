using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// 编辑器工具 - 清除选中物体下所有子物体的 Audio Listener 组件
/// </summary>
public static class ClearAudioListenerEditor
{
    [MenuItem("GameObject/清除子物体 Audio Listener", false, 30)]
    [MenuItem("Tools/清除子物体 Audio Listener", false, 200)]
    private static void ClearAudioListenersOnChildren()
    {
        GameObject[] selectedObjects = Selection.gameObjects;

        if (selectedObjects == null || selectedObjects.Length == 0)
        {
            EditorUtility.DisplayDialog("提示", "请先在场景中选中一个或多个游戏对象。", "确定");
            return;
        }

        HashSet<AudioListener> listenersToDelete = new HashSet<AudioListener>();

        foreach (GameObject obj in selectedObjects)
        {
            if (obj == null) continue;

            AudioListener[] childListeners = obj.GetComponentsInChildren<AudioListener>(true);

            foreach (AudioListener listener in childListeners)
            {
                // 排除选中物体自身的 AudioListener
                if (listener.gameObject != obj)
                {
                    listenersToDelete.Add(listener);
                }
            }
        }

        if (listenersToDelete.Count == 0)
        {
            EditorUtility.DisplayDialog("提示", "选中的物体下没有找到任何子物体上的 Audio Listener 组件。", "确定");
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("清除子物体 Audio Listener");

        int deletedCount = 0;
        foreach (AudioListener listener in listenersToDelete)
        {
            if (listener != null)
            {
                Undo.DestroyObjectImmediate(listener);
                deletedCount++;
            }
        }

        SceneView.RepaintAll();
        EditorUtility.SetDirty(Selection.activeObject);

        EditorUtility.DisplayDialog("完成", $"已成功清除 {deletedCount} 个 Audio Listener 组件。", "确定");
        Debug.Log($"[清除子物体 Audio Listener] 共清除 {deletedCount} 个组件。");
    }

    [MenuItem("GameObject/清除子物体 Audio Listener", true)]
    [MenuItem("Tools/清除子物体 Audio Listener", true)]
    private static bool ValidateClearAudioListeners()
    {
        return Selection.gameObjects != null && Selection.gameObjects.Length > 0;
    }
}