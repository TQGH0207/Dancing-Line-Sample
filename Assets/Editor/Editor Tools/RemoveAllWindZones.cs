using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class RemoveAllWindZones : EditorWindow
{
    [MenuItem("Tools/删除场景中所有 WindZone 组件")]
    static void RemoveAll()
    {
        // 获取场景中所有激活和未激活的 GameObject
        GameObject[] allObjects = Resources.FindObjectsOfTypeAll<GameObject>();

        List<WindZone> windZonesToRemove = new List<WindZone>();

        // 收集所有 WindZone 组件（包括隐藏的）
        foreach (GameObject go in allObjects)
        {
            // 过滤掉预制体资源（避免误删）
            if (EditorUtility.IsPersistent(go))
                continue;

            WindZone[] zones = go.GetComponents<WindZone>();
            if (zones != null && zones.Length > 0)
            {
                windZonesToRemove.AddRange(zones);
            }
        }

        if (windZonesToRemove.Count == 0)
        {
            EditorUtility.DisplayDialog("提示", "场景中没有找到任何 WindZone 组件。", "确定");
            return;
        }

        // 询问确认
        bool confirm = EditorUtility.DisplayDialog(
            "确认删除",
            $"即将删除 {windZonesToRemove.Count} 个 WindZone 组件。\n确定要继续吗？",
            "确定删除",
            "取消"
        );

        if (!confirm)
            return;

        // 开始记录撤销操作（支持 Ctrl+Z 恢复）
        Undo.SetCurrentGroupName("删除所有 WindZone 组件");
        int group = Undo.GetCurrentGroup();

        foreach (WindZone wz in windZonesToRemove)
        {
            if (wz != null)
            {
                Undo.DestroyObjectImmediate(wz);
            }
        }

        Undo.CollapseUndoOperations(group);

        Debug.Log($"已删除 {windZonesToRemove.Count} 个 WindZone 组件。");
        EditorUtility.DisplayDialog("完成", $"已成功删除 {windZonesToRemove.Count} 个 WindZone 组件。", "好的");
    }
}