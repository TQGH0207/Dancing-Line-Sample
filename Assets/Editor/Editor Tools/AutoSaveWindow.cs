using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class AutoSaveWindow : EditorWindow
{
    private bool autoSaveEnabled;
    private float autoSaveIntervalMinutes = 5f;
    private DateTime lastSaveTime = DateTime.MinValue;
    private DateTime nextSaveTime;

    private const string PREFS_ENABLED = "AutoSaveEnabled";
    private const string PREFS_INTERVAL = "AutoSaveInterval";
    private const string PREFS_LAST_SAVE = "AutoSaveLastSave";

    [MenuItem("Tools/Auto Save")]
    public static void ShowWindow()
    {
        GetWindow<AutoSaveWindow>("Auto Save");
    }

    private void OnEnable()
    {
        autoSaveEnabled = EditorPrefs.GetBool(PREFS_ENABLED, false);
        autoSaveIntervalMinutes = EditorPrefs.GetFloat(PREFS_INTERVAL, 5f);

        // 读取上次保存时间（UTC）
        string lastSaveStr = EditorPrefs.GetString(PREFS_LAST_SAVE, "");
        if (!string.IsNullOrEmpty(lastSaveStr))
        {
            try
            {
                lastSaveTime = DateTime.Parse(lastSaveStr);
            }
            catch
            {
                lastSaveTime = DateTime.UtcNow;
            }
        }
        else
        {
            lastSaveTime = DateTime.UtcNow;
        }

        // 确保 lastSaveTime 不会在未来（防止系统时间被修改）
        if (lastSaveTime > DateTime.UtcNow)
            lastSaveTime = DateTime.UtcNow;

        UpdateNextSaveTime();
        EditorApplication.update += OnEditorUpdate;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private void OnDisable()
    {
        EditorApplication.update -= OnEditorUpdate;
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        SaveSettings();
    }

    private void SaveSettings()
    {
        EditorPrefs.SetBool(PREFS_ENABLED, autoSaveEnabled);
        EditorPrefs.SetFloat(PREFS_INTERVAL, autoSaveIntervalMinutes);
        EditorPrefs.SetString(PREFS_LAST_SAVE, lastSaveTime.ToString("o"));
    }

    private void UpdateNextSaveTime()
    {
        nextSaveTime = lastSaveTime.AddMinutes(autoSaveIntervalMinutes);
    }

    private void OnEditorUpdate()
    {
        // 如果处于Play mode，不处理计时，仅刷新窗口显示提示
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Repaint();
            return;
        }

        if (!autoSaveEnabled)
            return;

        if (DateTime.UtcNow >= nextSaveTime)
        {
            PerformAutoSave();
        }

        // 让窗口倒计时实时刷新
        Repaint();
    }

    private void PerformAutoSave()
    {
        bool scenesSaved = EditorSceneManager.SaveOpenScenes();
        if (scenesSaved)
            Debug.Log("AutoSave: Scenes saved.");

        AssetDatabase.SaveAssets();
        Debug.Log("AutoSave: All assets saved.");

        lastSaveTime = DateTime.UtcNow;
        UpdateNextSaveTime();
        SaveSettings();

        ShowNotification(new GUIContent($"AutoSave completed at {lastSaveTime.ToLocalTime():HH:mm:ss}"));
    }

    private void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        // 退出Play模式时重新计算倒计时，避免因暂停导致剩余时间计算错误
        if (state == PlayModeStateChange.ExitingPlayMode)
        {
            // 重新基于当前时间计算下次保存时间（确保计时器正确继续）
            UpdateNextSaveTime();
            SaveSettings();
        }

        // 当进入/退出Play mode时刷新窗口，确保UI状态更新
        Repaint();
    }

    private void OnGUI()
    {
        bool isPlaying = EditorApplication.isPlayingOrWillChangePlaymode;

        // 如果在Play mode，显示黄色提示条
        if (isPlaying)
        {
            EditorGUILayout.HelpBox("Auto Save is paused during Play Mode.", MessageType.Warning);
            EditorGUILayout.Space();
        }

        GUILayout.Label("Auto Save Settings", EditorStyles.boldLabel);

        EditorGUI.BeginDisabledGroup(isPlaying);
        EditorGUI.BeginChangeCheck();
        autoSaveEnabled = EditorGUILayout.Toggle("Enable Auto Save", autoSaveEnabled);
        if (EditorGUI.EndChangeCheck())
            SaveSettings();

        EditorGUI.BeginChangeCheck();
        autoSaveIntervalMinutes = EditorGUILayout.FloatField("Interval (minutes)", autoSaveIntervalMinutes);
        if (autoSaveIntervalMinutes < 0.1f) autoSaveIntervalMinutes = 0.1f;
        if (EditorGUI.EndChangeCheck())
        {
            UpdateNextSaveTime();
            SaveSettings();
        }
        EditorGUI.EndDisabledGroup();

        string lastSaveText = lastSaveTime == DateTime.MinValue
            ? "Never"
            : lastSaveTime.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
        EditorGUILayout.LabelField("Last Save:", lastSaveText);

        // 根据是否在Play mode显示不同的倒计时文案
        if (isPlaying)
        {
            EditorGUILayout.LabelField("Next Save In:", "Paused");
        }
        else
        {
            TimeSpan timeUntilNext = nextSaveTime - DateTime.UtcNow;
            string nextSaveText = timeUntilNext.TotalSeconds > 0
                ? timeUntilNext.ToString(@"hh\:mm\:ss")
                : "Now";
            EditorGUILayout.LabelField("Next Save In:", nextSaveText);
        }

        EditorGUI.BeginDisabledGroup(isPlaying);
        if (GUILayout.Button("Save Now"))
        {
            PerformAutoSave();
        }

        if (GUILayout.Button("Reset Timer"))
        {
            lastSaveTime = DateTime.UtcNow;
            UpdateNextSaveTime();
            SaveSettings();
        }
        EditorGUI.EndDisabledGroup();
    }
}