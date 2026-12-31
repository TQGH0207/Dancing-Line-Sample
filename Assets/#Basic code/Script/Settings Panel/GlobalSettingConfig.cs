using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "GlobalSettingConfig", menuName = "Settings/GlobalSettingConfig")]
public class GlobalSettingConfig : ScriptableObject
{
    [Serializable]
    public class PresetValue
    {
        public SettingType type;
        public int valueIndex;
    }

    [Serializable]
    public class GlobalPreset
    {
        public string presetName = "预设名";
        public List<PresetValue> presetValues = new List<PresetValue>();
    }

    [Header("★ 游戏启动默认应用的综合预设索引 (0代表第一个，如高画质填0)")]
    public int defaultPresetIndex = 0;

    [Header("综合预设列表 (UI 顶部展示)")]
    public List<GlobalPreset> globalPresets = new List<GlobalPreset>();

    // ================= 编辑器一键生成工具 =================

    [ContextMenu("一键生成 高/中/低 预设组合")]
    private void GenerateHighMediumLowPresets()
    {
        globalPresets.Clear();

        var highPreset = new GlobalPreset { presetName = "高" };
        var midPreset = new GlobalPreset { presetName = "中" };
        var lowPreset = new GlobalPreset { presetName = "低" };

        foreach (SettingType type in Enum.GetValues(typeof(SettingType)))
        {
            highPreset.presetValues.Add(new PresetValue { type = type, valueIndex = GetHighIndex(type) });
            midPreset.presetValues.Add(new PresetValue { type = type, valueIndex = GetMidIndex(type) });
            lowPreset.presetValues.Add(new PresetValue { type = type, valueIndex = GetLowIndex(type) });
        }

        globalPresets.Add(highPreset);
        globalPresets.Add(midPreset);
        globalPresets.Add(lowPreset);
        Debug.Log("已自动生成 高/中/低 综合预设！");
    }

    private int GetHighIndex(SettingType type)
    {
        switch (type)
        {
            case SettingType.阴影开关: return 0; // 开
            case SettingType.阴影精度: return 0; // 高
            case SettingType.渲染开关: return 0; // 开
            case SettingType.SSGI开关: return 0; // 开
            case SettingType.SetActive开关: return 0; // 开
            case SettingType.TerrainDetail精度: return 1; // 高
            default: return 0;
        }
    }

    private int GetMidIndex(SettingType type)
    {
        switch (type)
        {
            case SettingType.阴影开关: return 0; // 开
            case SettingType.阴影精度: return 1; // 中
            case SettingType.渲染开关: return 0; // 开
            case SettingType.SSGI开关: return 0; // 开
            case SettingType.SetActive开关: return 0; // 开
            case SettingType.TerrainDetail精度: return 2; // 中
            default: return 0;
        }
    }

    private int GetLowIndex(SettingType type)
    {
        switch (type)
        {
            case SettingType.阴影开关: return 1; // 关
            case SettingType.阴影精度: return 2; // 低
            case SettingType.渲染开关: return 1; // 关
            case SettingType.SSGI开关: return 1; // 关
            case SettingType.SetActive开关: return 1; // 关
            case SettingType.TerrainDetail精度: return 3; // 低
            default: return 0;
        }
    }
}