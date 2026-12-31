using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.UIElements;

public class BuildVersionTool : EditorWindow, IPreprocessBuildWithReport
{
    [Serializable]
    private class ToolSettings
    {
        public string companyName = "";
        public string levelName = "";
        public bool isDevelopment = false;
        public string versionNumber = "";
    }

    private static ToolSettings _settings = new ToolSettings();
    private const string SettingsAssetPath = "Assets/BuildVersionToolSettings.txt";

    private static readonly Color BgColor = new Color(0.10f, 0.11f, 0.13f);
    private static readonly Color CardColor = new Color(0.155f, 0.165f, 0.19f);
    private static readonly Color FieldColor = new Color(0.10f, 0.11f, 0.13f);
    private static readonly Color BorderColor = new Color(0.24f, 0.25f, 0.29f);
    private static readonly Color TextPrimary = new Color(0.92f, 0.93f, 0.95f);
    private static readonly Color TextSecondary = new Color(0.60f, 0.63f, 0.68f);
    private static readonly Color AccentColor = new Color(0.35f, 0.55f, 0.95f);
    private static readonly Color AccentHover = new Color(0.45f, 0.64f, 1.00f);
    private static readonly Color SwitchOff = new Color(0.30f, 0.31f, 0.35f);
    private static readonly Color FooterColor = new Color(0.12f, 0.13f, 0.155f);

    [MenuItem("Tools/Build Version Tool")]
    public static void ShowWindow() => GetWindow<BuildVersionTool>("Build Version Tool");

    [InitializeOnLoadMethod]
    private static void OnEditorLoad()
    {
        LoadSettings();
        RefreshVersionNumber();
        SaveSettings();
    }

    private void OnEnable()
    {
        LoadSettings();
        RefreshVersionNumber();
        minSize = new Vector2(380, 420);
    }

    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        IncrementBuildCountForToday();
        SaveSettings();
        ApplyToPlayerSettings(silent: true);
    }

    public void CreateGUI()
    {
        var root = rootVisualElement;
        root.Clear();
        root.style.flexGrow = 1;
        root.style.flexDirection = FlexDirection.Column;
        root.style.backgroundColor = BgColor;

        var scroll = new ScrollView(ScrollViewMode.Vertical);
        scroll.style.flexGrow = 1;
        scroll.style.paddingTop = 22;
        scroll.style.paddingBottom = 16;
        scroll.style.paddingLeft = 22;
        scroll.style.paddingRight = 22;
        root.Add(scroll);

        var title = new Label("Build Configuration");
        title.style.fontSize = 19;
        title.style.unityFontStyleAndWeight = FontStyle.Bold;
        title.style.color = TextPrimary;
        title.style.opacity = 0;
        title.style.translate = new Translate(0, 8, 0);
        SetTransition(title, 360, "opacity", "translate");
        scroll.Add(title);
        title.schedule.Execute(() =>
        {
            title.style.opacity = 1;
            title.style.translate = new Translate(0, 0, 0);
        }).StartingIn(30);

        var subtitle = new Label("Set company, level name and version before building.");
        subtitle.style.fontSize = 11;
        subtitle.style.color = TextSecondary;
        subtitle.style.marginTop = 3;
        subtitle.style.marginBottom = 16;
        subtitle.style.opacity = 0;
        subtitle.style.translate = new Translate(0, 6, 0);
        SetTransition(subtitle, 420, "opacity", "translate");
        scroll.Add(subtitle);
        subtitle.schedule.Execute(() =>
        {
            subtitle.style.opacity = 1;
            subtitle.style.translate = new Translate(0, 0, 0);
        }).StartingIn(90);

        var card = new VisualElement();
        card.style.backgroundColor = CardColor;
        SetRadius(card, 10);
        SetBorder(card, 1, BorderColor);
        card.style.paddingTop = 16;
        card.style.paddingBottom = 16;
        card.style.paddingLeft = 16;
        card.style.paddingRight = 16;
        card.style.opacity = 0;
        card.style.translate = new Translate(0, 14, 0);
        SetTransition(card, 460, "opacity", "translate");
        scroll.Add(card);
        card.schedule.Execute(() =>
        {
            card.style.opacity = 1;
            card.style.translate = new Translate(0, 0, 0);
        }).StartingIn(150);

        AddTextField(card, "Company Name", _settings.companyName, v => _settings.companyName = v);
        AddTextField(card, "Level Name", _settings.levelName, v => _settings.levelName = v);
        AddVersionField(card);
        AddSwitchRow(card, "Development Version", _settings.isDevelopment, v => _settings.isDevelopment = v);

        var footer = new VisualElement();
        footer.style.flexShrink = 0;
        footer.style.backgroundColor = FooterColor;
        footer.style.paddingTop = 12;
        footer.style.paddingBottom = 12;
        footer.style.paddingLeft = 22;
        footer.style.paddingRight = 22;
        footer.style.borderTopWidth = 1;
        footer.style.borderTopColor = BorderColor;
        root.Add(footer);

        var apply = new Button(() => ApplyToPlayerSettings(silent: false)) { text = "Apply" };
        apply.style.height = 38;
        apply.style.backgroundColor = AccentColor;
        apply.style.color = Color.white;
        apply.style.fontSize = 13;
        apply.style.unityFontStyleAndWeight = FontStyle.Bold;
        apply.style.scale = new Scale(Vector2.one);
        SetRadius(apply, 8);
        apply.style.borderLeftWidth = 0;
        apply.style.borderRightWidth = 0;
        apply.style.borderTopWidth = 0;
        apply.style.borderBottomWidth = 0;
        SetTransition(apply, 150, "background-color", "scale");
        apply.RegisterCallback<PointerEnterEvent>(_ =>
        {
            apply.style.backgroundColor = AccentHover;
            apply.style.scale = new Scale(new Vector2(1.02f, 1.02f));
        });
        apply.RegisterCallback<PointerLeaveEvent>(_ =>
        {
            apply.style.backgroundColor = AccentColor;
            apply.style.scale = new Scale(Vector2.one);
        });
        apply.RegisterCallback<PointerDownEvent>(_ =>
        {
            apply.style.scale = new Scale(new Vector2(0.97f, 0.97f));
        });
        apply.RegisterCallback<PointerUpEvent>(_ =>
        {
            apply.style.scale = new Scale(new Vector2(1.02f, 1.02f));
        });
        footer.Add(apply);
    }

    private void AddTextField(VisualElement parent, string labelText, string initialValue, Action<string> onChange)
    {
        var group = new VisualElement();
        group.style.marginBottom = 14;

        var label = new Label(labelText);
        label.style.fontSize = 12;
        label.style.color = TextSecondary;
        label.style.marginBottom = 6;
        group.Add(label);

        var tf = new TextField();
        tf.value = initialValue ?? "";
        tf.style.height = 32;
        tf.style.backgroundColor = FieldColor;
        SetRadius(tf, 6);
        SetBorder(tf, 1, BorderColor);
        tf.style.paddingLeft = 10;
        tf.style.paddingRight = 10;
        tf.style.fontSize = 13;
        tf.style.color = TextPrimary;

        var input = tf.Q<VisualElement>("unity-text-input");
        if (input != null)
        {
            input.style.backgroundColor = Color.clear;
            input.style.borderLeftWidth = 0;
            input.style.borderRightWidth = 0;
            input.style.borderTopWidth = 0;
            input.style.borderBottomWidth = 0;
            input.style.color = TextPrimary;
            input.style.unityFontStyleAndWeight = FontStyle.Normal;
        }

        SetTransition(tf, 160, "border-color");
        tf.RegisterCallback<FocusInEvent>(_ => SetBorderColor(tf, AccentColor));
        tf.RegisterCallback<FocusOutEvent>(_ => SetBorderColor(tf, BorderColor));

        tf.RegisterValueChangedCallback(evt => onChange(evt.newValue));
        group.Add(tf);
        parent.Add(group);
    }

    private void AddVersionField(VisualElement parent)
    {
        var group = new VisualElement();
        group.style.marginBottom = 14;

        var labelRow = new VisualElement();
        labelRow.style.flexDirection = FlexDirection.Row;
        labelRow.style.justifyContent = Justify.SpaceBetween;
        labelRow.style.marginBottom = 6;

        var label = new Label("Version Number");
        label.style.fontSize = 12;
        label.style.color = TextSecondary;
        labelRow.Add(label);

        var hint = new Label("Auto-updates on open / build");
        hint.style.fontSize = 10;
        hint.style.color = TextSecondary;
        hint.style.unityFontStyleAndWeight = FontStyle.Italic;
        labelRow.Add(hint);

        group.Add(labelRow);

        var tf = new TextField();
        tf.value = _settings.versionNumber ?? "";
        tf.style.height = 32;
        tf.style.backgroundColor = FieldColor;
        SetRadius(tf, 6);
        SetBorder(tf, 1, BorderColor);
        tf.style.paddingLeft = 10;
        tf.style.paddingRight = 10;
        tf.style.fontSize = 13;
        tf.style.color = TextPrimary;

        var input = tf.Q<VisualElement>("unity-text-input");
        if (input != null)
        {
            input.style.backgroundColor = Color.clear;
            input.style.borderLeftWidth = 0;
            input.style.borderRightWidth = 0;
            input.style.borderTopWidth = 0;
            input.style.borderBottomWidth = 0;
            input.style.color = TextPrimary;
            input.style.unityFontStyleAndWeight = FontStyle.Bold;
        }

        SetTransition(tf, 160, "border-color");
        tf.RegisterCallback<FocusInEvent>(_ => SetBorderColor(tf, AccentColor));
        tf.RegisterCallback<FocusOutEvent>(_ => SetBorderColor(tf, BorderColor));

        tf.RegisterValueChangedCallback(evt => _settings.versionNumber = evt.newValue);

        group.Add(tf);
        parent.Add(group);
    }

    private void AddSwitchRow(VisualElement parent, string labelText, bool initial, Action<bool> onChange)
    {
        var row = new VisualElement();
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;
        row.style.justifyContent = Justify.SpaceBetween;
        row.style.marginTop = 2;
        row.style.marginBottom = 4;

        var label = new Label(labelText);
        label.style.fontSize = 12;
        label.style.color = TextSecondary;
        row.Add(label);

        var track = new VisualElement();
        track.style.width = 40;
        track.style.height = 22;
        SetRadius(track, 11);
        track.style.flexDirection = FlexDirection.Row;
        track.style.alignItems = Align.Center;
        track.style.paddingLeft = 2;
        track.style.paddingRight = 2;
        track.style.backgroundColor = initial ? AccentColor : SwitchOff;
        SetTransition(track, 220, "background-color");

        var knob = new VisualElement();
        knob.style.width = 18;
        knob.style.height = 18;
        SetRadius(knob, 9);
        knob.style.backgroundColor = Color.white;
        knob.style.translate = new Translate(initial ? 18 : 0, 0, 0);
        SetTransition(knob, 220, "translate");
        track.Add(knob);

        bool state = initial;
        track.RegisterCallback<ClickEvent>(_ =>
        {
            state = !state;
            track.style.backgroundColor = state ? AccentColor : SwitchOff;
            knob.style.translate = new Translate(state ? 18 : 0, 0, 0);
            onChange(state);
        });

        row.Add(track);
        parent.Add(row);
    }

    private static void SetTransition(VisualElement el, int ms, params string[] props)
    {
        if (props == null || props.Length == 0) return;

        var propList = new List<StylePropertyName>(props.Length);
        var durList = new List<TimeValue>(props.Length);
        var easeList = new List<EasingFunction>(props.Length);

        foreach (var p in props)
        {
            propList.Add(new StylePropertyName(p));
            durList.Add(new TimeValue(ms, TimeUnit.Millisecond));
            easeList.Add(new EasingFunction(EasingMode.EaseOutCubic));
        }

        el.style.transitionProperty = propList;
        el.style.transitionDuration = durList;
        el.style.transitionTimingFunction = easeList;
    }

    private static void SetRadius(VisualElement el, float r)
    {
        el.style.borderTopLeftRadius = r;
        el.style.borderTopRightRadius = r;
        el.style.borderBottomLeftRadius = r;
        el.style.borderBottomRightRadius = r;
    }

    private static void SetBorder(VisualElement el, float width, Color color)
    {
        el.style.borderLeftWidth = width;
        el.style.borderRightWidth = width;
        el.style.borderTopWidth = width;
        el.style.borderBottomWidth = width;
        SetBorderColor(el, color);
    }

    private static void SetBorderColor(VisualElement el, Color color)
    {
        el.style.borderLeftColor = color;
        el.style.borderRightColor = color;
        el.style.borderTopColor = color;
        el.style.borderBottomColor = color;
    }

    private void ApplyToPlayerSettings(bool silent)
    {
        PlayerSettings.companyName = _settings.companyName;

        string devTag = _settings.isDevelopment ? "DEV " : "";
        string productName = $"{_settings.levelName} {devTag}{_settings.versionNumber}".Trim();

        PlayerSettings.productName = productName;
        PlayerSettings.bundleVersion = _settings.versionNumber;
        EditorUserBuildSettings.development = _settings.isDevelopment;

        if (!silent)
        {
            SaveSettings();
            Debug.Log($"[BuildVersionTool] Applied: Company = \"{_settings.companyName}\", ProductName = \"{productName}\", Version = \"{_settings.versionNumber}\", Dev = {_settings.isDevelopment}");
        }
    }

    private static void RefreshVersionNumber()
    {
        string today = DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        bool sameDay = !string.IsNullOrEmpty(_settings.versionNumber)
                    && _settings.versionNumber.Length == 10
                    && _settings.versionNumber.StartsWith(today);
        if (!sameDay) _settings.versionNumber = today + "01";
    }

    private static void IncrementBuildCountForToday()
    {
        string today = DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

        if (string.IsNullOrEmpty(_settings.versionNumber)
            || _settings.versionNumber.Length != 10
            || !_settings.versionNumber.StartsWith(today))
        {
            _settings.versionNumber = today + "01";
            return;
        }

        if (!int.TryParse(_settings.versionNumber.Substring(8, 2), out int count))
            count = 0;

        count = Mathf.Min(count + 1, 99);
        _settings.versionNumber = today + count.ToString("D2");
    }

    private static void SaveSettings()
    {
        string json = JsonUtility.ToJson(_settings, prettyPrint: true);
        string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", SettingsAssetPath));
        File.WriteAllText(fullPath, json);
        AssetDatabase.Refresh();
    }

    private static void LoadSettings()
    {
        string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", SettingsAssetPath));
        if (!File.Exists(fullPath))
        {
            _settings = new ToolSettings();
            return;
        }

        try
        {
            ToolSettings loaded = JsonUtility.FromJson<ToolSettings>(File.ReadAllText(fullPath));
            _settings = loaded ?? new ToolSettings();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[BuildVersionTool] Failed to load settings: {e.Message}");
            _settings = new ToolSettings();
        }
    }
}