using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Globalization;

public class OsuTimingExtractor : EditorWindow
{
    private TextAsset osuFileText;
    private HitTimingPositionConfig targetConfig;

    // 参数
    private Vector3 startPos = new Vector3(2, 0, 0);
    private Vector3 forward1 = new Vector3(1, 0, 0);
    private Vector3 forward2 = new Vector3(0, 0, 1);
    private float speed = 12f;        // 改为 12，与 LineScript.moveSpeed 匹配
    private bool computePositions = true;

    [MenuItem("Tools/提取 Osu Hit 时间与位置")]
    public static void ShowWindow() => GetWindow<OsuTimingExtractor>("提取时间&位置");

    private void OnGUI()
    {
        GUILayout.Label("配置与数据", EditorStyles.boldLabel);
        targetConfig = (HitTimingPositionConfig)EditorGUILayout.ObjectField("目标 Config", targetConfig, typeof(HitTimingPositionConfig), false);
        osuFileText = (TextAsset)EditorGUILayout.ObjectField("osu 谱面文件", osuFileText, typeof(TextAsset), false);

        EditorGUILayout.Space();
        GUILayout.Label("路径计算参数", EditorStyles.boldLabel);
        computePositions = EditorGUILayout.Toggle("计算位置", computePositions);
        if (computePositions)
        {
            startPos = EditorGUILayout.Vector3Field("起点位置", startPos);
            forward1 = EditorGUILayout.Vector3Field("方向 1", forward1);
            forward2 = EditorGUILayout.Vector3Field("方向 2", forward2);
            speed = EditorGUILayout.FloatField("速度 (应与 LineScript.moveSpeed 一致)", speed);
        }

        if (GUILayout.Button("解析并写入 Config", GUILayout.Height(30)))
        {
            if (targetConfig == null)
            {
                targetConfig = CreateInstance<HitTimingPositionConfig>();
                string path = AssetDatabase.GenerateUniqueAssetPath("Assets/NewHitTimingPositionConfig.asset");
                AssetDatabase.CreateAsset(targetConfig, path);
                AssetDatabase.SaveAssets();
                EditorGUIUtility.PingObject(targetConfig);
            }
            ExtractAndSave();
        }
    }

    private void ExtractAndSave()
    {
        if (osuFileText == null)
        {
            Debug.LogError("请先拖入 osu 文件！");
            return;
        }

        string[] lines = osuFileText.text.Split('\n');
        List<float> times = new List<float>();
        bool isInHitObjects = false;

        foreach (string rawLine in lines)
        {
            string line = rawLine.Trim();
            if (string.IsNullOrEmpty(line)) continue;

            if (line.StartsWith("[HitObjects]"))
            {
                isInHitObjects = true;
                continue;
            }
            if (isInHitObjects && line.StartsWith("[") && !line.StartsWith("[HitObjects]"))
                break;

            if (!isInHitObjects) continue;

            string[] parts = line.Split(',');
            if (parts.Length >= 3)
            {
                if (float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float timeMs))
                {
                    times.Add(timeMs);
                }
            }
        }

        if (times.Count == 0)
        {
            Debug.LogWarning("未提取到任何 Hit 时间。");
            return;
        }

        times.Sort();

        List<Vector3> positions = new List<Vector3>();
        if (computePositions)
        {
            Vector3 lastPos = startPos;
            float lastTime = 0f;
            Vector3 currentForward = forward1;
            float speedFactor = speed;   // ★ 取消乘以 5

            for (int i = 0; i < times.Count; i++)
            {
                float t = times[i];
                float deltaSec = (t - lastTime) / 1000f;
                Vector3 newPos = lastPos + currentForward * speedFactor * deltaSec;
                positions.Add(newPos);

                // 切换方向
                currentForward = (currentForward == forward1) ? forward2 : forward1;
                lastTime = t;
                lastPos = newPos;
            }
        }

        // 写入 Config
        Undo.RecordObject(targetConfig, "Extract Times & Positions");
        targetConfig.times = times;
        targetConfig.positions = positions;
        EditorUtility.SetDirty(targetConfig);
        AssetDatabase.SaveAssets();

        Debug.Log($"✅ 提取成功！共 {times.Count} 个时间点" + (computePositions ? $"，位置已计算" : ""));
    }
}