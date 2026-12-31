using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.Events;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public enum SettingType
{
    阴影开关,
    阴影精度,
    渲染开关,
    SSGI开关,
    SetActive开关,
    TerrainDetail精度,
    自定义按钮,
    DLSS开关,
    FSR2开关,
    光线追踪
}

public interface ICustomSettingProvider
{
    string[] GetOptions();
    int GetCurrentIndex();
    void OnOptionSelected(int index);
}

[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class UltimateSettingPanel : MonoBehaviour
{
    [Serializable]
    public class SettingItem
    {
        public string itemText = "Setting";
        public SettingType type;
        [Tooltip("Target object for SSGI, SetActive, or Ray Tracing")]
        public GameObject targetObject;

        [Header("Custom Button Settings")]
        [Tooltip("Leave empty to use item text as button name")]
        public string customButtonText = "";
        [Tooltip("Event triggered if no provider is attached")]
        public UnityEvent customEvent;
        [Tooltip("Script implementing ICustomSettingProvider")]
        public MonoBehaviour customProvider;

        [HideInInspector] public int currentIndex = 0;
    }

    [Header("Global Config")]
    public GlobalSettingConfig globalConfig;

    [Header("Settings List")]
    public List<SettingItem> items = new List<SettingItem>()
    {
        new SettingItem { itemText = "Shadows", type = SettingType.阴影开关 },
        new SettingItem { itemText = "Shadow Quality", type = SettingType.阴影精度 },
        new SettingItem { itemText = "Render", type = SettingType.渲染开关 },
        new SettingItem { itemText = "SSGI", type = SettingType.SSGI开关 },
        new SettingItem { itemText = "Terrain Detail", type = SettingType.TerrainDetail精度 },
        new SettingItem { itemText = "Custom Object", type = SettingType.SetActive开关 },
        new SettingItem { itemText = "", type = SettingType.自定义按钮 },
        new SettingItem { itemText = "DLSS", type = SettingType.DLSS开关 },
        new SettingItem { itemText = "FSR2", type = SettingType.FSR2开关 },
        new SettingItem { itemText = "Ray Tracing", type = SettingType.光线追踪 }
    };

    [Header("Debug Simulation")]
    [Tooltip("Enable to override hardware detection with manual values")]
    public bool enableDebugSimulation = false;
    [Tooltip("Simulated DLSS support when debug simulation is enabled")]
    public bool simulateDlssSupport = false;
    [Tooltip("Simulated FSR2 support when debug simulation is enabled")]
    public bool simulateFsr2Support = false;
    [Tooltip("Simulated Ray Tracing support when debug simulation is enabled")]
    public bool simulateRayTracingSupport = false;

    [Header("UI Layout")]
    [Tooltip("Width and height of the main panel")]
    public Vector2 panelSize = new Vector2(800, 600);
    [Tooltip("Position offset of the panel relative to screen center")]
    public Vector2 uiOffset = Vector2.zero;

    [Header("UI Style")]
    public float rowSpacing = 10f;
    public float rowHeight = 60f;
    public float buttonSpacing = 5f;
    public Vector2 buttonSize = new Vector2(80, 40);
    public int fontSize = 24;

    [Header("Global Button Style")]
    [Tooltip("Global sprite for all buttons. If assigned, it overrides default colors.")]
    public Sprite globalButtonSprite;

    [Header("Global Sprite Colors")]
    [Tooltip("Background color when selected")]
    public Color spriteSelectedColor = Color.white;
    [Tooltip("Text color when selected")]
    public Color spriteSelectedTextColor = Color.black;
    [Tooltip("Background color when not selected")]
    public Color spriteNormalColor = new Color(0.6f, 0.6f, 0.6f, 1f);
    [Tooltip("Text color when not selected")]
    public Color spriteNormalTextColor = new Color(0.2f, 0.2f, 0.2f, 1f);

    [Header("Font Settings")]
    public TMP_FontAsset customFont;

    [Header("Scrollbar Style")]
    [Tooltip("Color of the generated vertical scrollbar handle")]
    public Color scrollbarColor = Color.white;

    private GameObject _uiRoot;
    private Transform _contentTransform;
    private Transform _presetRow;
    private List<GameObject> _rowPool = new List<GameObject>();
    private bool _defaultsApplied = false;

    private bool _dlssSupported = false;
    private bool _fsr2Supported = false;
    private bool _supportChecked = false;

    private void Start()
    {
        if (Application.isPlaying)
        {
            GenerateUI();
            if (!_defaultsApplied)
            {
                ApplyStartupConfig();
                _defaultsApplied = true;
            }
        }
    }

    private void OnEnable()
    {
        if (!Application.isPlaying) GenerateUI();
    }

    private void OnValidate()
    {
        _supportChecked = false;

        if (!Application.isPlaying)
        {
            CancelInvoke(nameof(GenerateUI));
            Invoke(nameof(GenerateUI), 0.1f);
        }
        else if (_contentTransform != null)
        {
            RefreshRowsPool();
        }
    }

    public void HideUI()
    {
        if (_uiRoot != null) _uiRoot.SetActive(false);
    }

    public void ShowUI()
    {
        if (_uiRoot != null)
        {
            _uiRoot.SetActive(true);
            RefreshRowsPool();
        }
        else
        {
            GenerateUI();
        }
    }

    [ContextMenu("Refresh Setting Visibility")]
    public void RefreshSettingVisibility()
    {
        _supportChecked = false;
        if (_contentTransform != null)
        {
            RefreshRowsPool();
        }
    }

    [ContextMenu("Regenerate UI")]
    public void GenerateUI()
    {
        if (this == null || gameObject == null) return;

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            var prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
            if (prefabStage != null && prefabStage.IsPartOfPrefabContents(gameObject)) return; 
            if (PrefabUtility.IsPartOfPrefabAsset(this)) return;
        }
#endif

        if (!Application.isPlaying)
        {
            Transform existing = transform.Find("AutoGeneratedSettingCanvas");
            if (existing != null) DestroyImmediate(existing.gameObject);
            _uiRoot = null;
        }
        else
        {
            if (_uiRoot == null)
            {
                if (transform.childCount > 0)
                {
                    Transform existing = transform.Find("AutoGeneratedSettingCanvas");
                    if (existing == null)
                    {
                        for (int i = 0; i < transform.childCount; i++)
                        {
                            if (transform.GetChild(i).GetComponent<Canvas>() != null)
                            {
                                existing = transform.GetChild(i);
                                break;
                            }
                        }
                    }

                    if (existing != null)
                    {
                        var content = existing.Find("MainPanel/ScrollView/Viewport/Content");
                        var presetBar = existing.Find("MainPanel/TopPresetBar");
                        if (content != null && presetBar != null)
                        {
                            _uiRoot = existing.gameObject;
                            _contentTransform = content;
                            _presetRow = presetBar;
                            _rowPool.Clear();
                        }
                    }
                }
            }
        }

        if (_uiRoot == null) CreateBaseUI();

        RefreshPresets();
        RefreshRowsPool();
    }

    private void CreateBaseUI()
    {
        _uiRoot = new GameObject("AutoGeneratedSettingCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        _uiRoot.transform.SetParent(this.transform, false);

        var canvasRect = _uiRoot.GetComponent<RectTransform>();
        canvasRect.anchorMin = Vector2.zero;
        canvasRect.anchorMax = Vector2.one;
        canvasRect.offsetMin = Vector2.zero;
        canvasRect.offsetMax = Vector2.zero;

        var canvasLE = _uiRoot.AddComponent<LayoutElement>();
        canvasLE.ignoreLayout = true;
        canvasLE.minWidth = 0; canvasLE.minHeight = 0;

        var canvas = _uiRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = _uiRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var mainPanel = CreateUIObject("MainPanel", _uiRoot.transform);
        var mainPanelRect = mainPanel.GetComponent<RectTransform>();
        mainPanelRect.sizeDelta = panelSize;
        mainPanelRect.anchoredPosition = uiOffset;

        var bgImg = mainPanel.AddComponent<Image>();
        bgImg.color = new Color(0.15f, 0.15f, 0.15f, 0.95f);

        var mainVlg = mainPanel.AddComponent<VerticalLayoutGroup>();
        mainVlg.childControlWidth = true;
        mainVlg.childControlHeight = true;
        mainVlg.childForceExpandWidth = true;
        mainVlg.childForceExpandHeight = false;
        mainVlg.padding = new RectOffset(10, 10, 10, 10);
        mainVlg.spacing = 10f;

        var topPresetObj = CreateUIObject("TopPresetBar", mainPanel.transform);
        topPresetObj.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 70);

        var topLE = topPresetObj.AddComponent<LayoutElement>();
        topLE.minHeight = 70;
        topLE.preferredHeight = 70;
        topLE.flexibleHeight = 0;

        var topHlg = topPresetObj.AddComponent<HorizontalLayoutGroup>();
        topHlg.childAlignment = TextAnchor.MiddleCenter;
        topHlg.spacing = 15f;
        topHlg.childControlWidth = false;
        topHlg.childControlHeight = false;
        _presetRow = topPresetObj.transform;

        var scrollView = CreateUIObject("ScrollView", mainPanel.transform);
        scrollView.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 0);

        var scrollLE = scrollView.AddComponent<LayoutElement>();
        scrollLE.flexibleHeight = 1;

        var scrollRect = scrollView.AddComponent<ScrollRect>();

        var viewport = CreateUIObject("Viewport", scrollView.transform);
        var viewportRt = viewport.GetComponent<RectTransform>();
        viewportRt.anchorMin = Vector2.zero;
        viewportRt.anchorMax = Vector2.one;
        viewportRt.offsetMin = Vector2.zero;
        viewportRt.offsetMax = new Vector2(-18f, 0f);

        var viewportImg = viewport.AddComponent<Image>();
        viewportImg.color = new Color(0, 0, 0, 0.05f);
        viewport.AddComponent<Mask>().showMaskGraphic = false;
        scrollRect.viewport = viewportRt;

        var content = CreateUIObject("Content", viewport.transform);
        var contentRt = content.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0, 1);
        contentRt.anchorMax = new Vector2(1, 1);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.anchoredPosition = Vector2.zero;
        contentRt.sizeDelta = new Vector2(0, 0);

        var vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = rowSpacing;
        vlg.padding = new RectOffset(10, 10, 10, 10);
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;

        var fitter = content.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scrollRect.content = contentRt;

        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.scrollSensitivity = 30f;

        // Generated vertical scrollbar
        var scrollbarObj = CreateUIObject("Scrollbar", scrollView.transform);
        var scrollbarRt = scrollbarObj.GetComponent<RectTransform>();
        scrollbarRt.anchorMin = new Vector2(1f, 0f);
        scrollbarRt.anchorMax = new Vector2(1f, 1f);
        scrollbarRt.pivot = new Vector2(1f, 0.5f);
        scrollbarRt.anchoredPosition = new Vector2(-2f, 0f);
        scrollbarRt.sizeDelta = new Vector2(12f, 0f);

        var scrollbarBg = scrollbarObj.AddComponent<Image>();
        scrollbarBg.color = new Color(0f, 0f, 0f, 0.25f);

        var scrollbar = scrollbarObj.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.transition = Selectable.Transition.None;

        var handleObj = CreateUIObject("Handle", scrollbarObj.transform);
        var handleRt = handleObj.GetComponent<RectTransform>();
        handleRt.anchorMin = Vector2.zero;
        handleRt.anchorMax = Vector2.one;
        handleRt.offsetMin = Vector2.zero;
        handleRt.offsetMax = Vector2.zero;

        var handleImg = handleObj.AddComponent<Image>();
        handleImg.color = scrollbarColor;
        scrollbar.targetGraphic = scrollbarBg;
        scrollbar.handleRect = handleRt;
        scrollbar.interactable = true;

        scrollRect.verticalScrollbar = scrollbar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        scrollRect.verticalScrollbarSpacing = 2f;

        _contentTransform = content.transform;
        _rowPool.Clear();
    }

    private void RefreshPresets()
    {
        if (_presetRow == null) return;

        for (int i = _presetRow.childCount - 1; i >= 0; i--)
        {
            if (Application.isPlaying) Destroy(_presetRow.GetChild(i).gameObject);
            else DestroyImmediate(_presetRow.GetChild(i).gameObject);
        }

        if (globalConfig == null || globalConfig.globalPresets == null || globalConfig.globalPresets.Count == 0) return;

        foreach (var preset in globalConfig.globalPresets)
        {
            var btnObj = CreateUIObject($"Preset_{preset.presetName}", _presetRow);
            btnObj.GetComponent<RectTransform>().sizeDelta = new Vector2(120, 50);

            var img = btnObj.AddComponent<Image>();
            var txtObj = CreateUIObject("Text", btnObj.transform);
            var txt = txtObj.AddComponent<TextMeshProUGUI>();
            txt.raycastTarget = false;

            if (globalButtonSprite != null)
            {
                img.sprite = globalButtonSprite;
                img.type = Image.Type.Sliced;
                img.color = spriteNormalColor;
                txt.color = spriteNormalTextColor;
            }
            else
            {
                img.color = new Color(0.2f, 0.45f, 0.7f);
                txt.color = Color.white;
            }

            var btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.8f, 0.8f, 0.8f);
            btn.colors = colors;

            txt.text = preset.presetName;
            txt.fontSize = fontSize - 2;
            txt.alignment = TextAlignmentOptions.Center;
            if (customFont != null) txt.font = customFont;

            var p = preset;
            btn.onClick.AddListener(() => OnPresetClicked(p));
        }
    }

    private void RefreshRowsPool()
    {
        if (_contentTransform == null) return;

        if (_rowPool.Count == 0)
        {
            for (int i = 0; i < _contentTransform.childCount; i++)
            {
                _rowPool.Add(_contentTransform.GetChild(i).gameObject);
            }
        }

        while (_rowPool.Count < items.Count)
        {
            _rowPool.Add(CreateEmptyRow());
        }

        int visibleIndex = 0;
        for (int i = 0; i < _rowPool.Count; i++)
        {
            GameObject rowObj = _rowPool[i];

            if (i < items.Count && IsSettingVisible(items[i]))
            {
                rowObj.SetActive(true);
                rowObj.transform.SetSiblingIndex(visibleIndex++);
                UpdateRowData(rowObj, items[i], i);
            }
            else
            {
                rowObj.SetActive(false);
            }
        }

        var vlg = _contentTransform.GetComponent<VerticalLayoutGroup>();
        if (vlg != null) vlg.spacing = rowSpacing;
    }

    private GameObject CreateEmptyRow()
    {
        var row = CreateUIObject("PooledRow", _contentTransform);
        row.GetComponent<RectTransform>().sizeDelta = new Vector2(0, rowHeight);

        var hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        var labelObj = CreateUIObject("Label", row.transform);
        var label = labelObj.AddComponent<TextMeshProUGUI>();
        label.raycastTarget = false;
        label.fontSize = fontSize;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Left;
        if (customFont != null) label.font = customFont;
        labelObj.AddComponent<LayoutElement>().flexibleWidth = 1;

        var btnGroup = CreateUIObject("ButtonGroup", row.transform);
        var btnHlg = btnGroup.AddComponent<HorizontalLayoutGroup>();
        btnHlg.childAlignment = TextAnchor.MiddleRight;
        btnHlg.spacing = buttonSpacing;
        btnHlg.childControlWidth = false;
        btnHlg.childControlHeight = false;
        btnHlg.childForceExpandWidth = false;

        var btnGroupLE = btnGroup.AddComponent<LayoutElement>();
        btnGroupLE.minWidth = 50;
        btnGroupLE.minHeight = 40;

        return row;
    }

    private void UpdateRowData(GameObject rowObj, SettingItem item, int rowIndex)
    {
        rowObj.name = $"Row_{item.itemText}";

        var label = rowObj.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
        {
            label.text = item.itemText;
            label.fontSize = fontSize;
            if (customFont != null) label.font = customFont;
        }

        Transform btnGroup = rowObj.transform.Find("ButtonGroup");
        if (btnGroup == null) return;

        bool hasProvider = (item.type == SettingType.自定义按钮 && item.customProvider != null && item.customProvider is ICustomSettingProvider);
        ICustomSettingProvider provider = item.customProvider as ICustomSettingProvider;

        string[] options;
        if (hasProvider)
        {
            options = provider.GetOptions();
            item.currentIndex = provider.GetCurrentIndex();
        }
        else if (item.type == SettingType.自定义按钮)
        {
            string btnName = string.IsNullOrEmpty(item.customButtonText) ? item.itemText : item.customButtonText;
            options = new string[] { btnName };
        }
        else
        {
            options = GetOptionsByType(item.type);
        }

        while (btnGroup.childCount < options.Length)
        {
            var btnObj = CreateUIObject("Btn", btnGroup);
            btnObj.GetComponent<RectTransform>().sizeDelta = buttonSize;

            var img = btnObj.AddComponent<Image>();
            var btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;

            var btnTextObj = CreateUIObject("Text", btnObj.transform);
            var btnText = btnTextObj.AddComponent<TextMeshProUGUI>();
            btnText.raycastTarget = false;
            btnText.fontSize = fontSize - 4;
            btnText.alignment = TextAlignmentOptions.Center;
            btnText.rectTransform.anchorMin = Vector2.zero;
            btnText.rectTransform.anchorMax = Vector2.one;
            btnText.rectTransform.sizeDelta = Vector2.zero;

            // ★ 修复 Unity 6 中的 TMP API 变更
            btnText.textWrappingMode = TextWrappingModes.NoWrap;

            btnText.overflowMode = TextOverflowModes.Overflow;
        }

        for (int j = 0; j < btnGroup.childCount; j++)
        {
            var btnObj = btnGroup.GetChild(j).gameObject;

            if (j < options.Length)
            {
                btnObj.SetActive(true);
                btnObj.name = $"Btn_{options[j]}";
                btnObj.GetComponent<RectTransform>().sizeDelta = buttonSize;

                bool isCrazy = (options[j] == "疯狂");
                bool isSelected = (j == item.currentIndex);

                var btnText = btnObj.GetComponentInChildren<TextMeshProUGUI>(true);
                btnText.text = options[j];
                btnText.fontSize = fontSize - 4;

                var btn = btnObj.GetComponent<Button>();
                btn.onClick.RemoveAllListeners();

                int optIndex = j;
                var img = btnObj.GetComponent<Image>();

                if (globalButtonSprite != null)
                {
                    img.sprite = globalButtonSprite;
                    img.type = Image.Type.Sliced;
                    img.color = isSelected ? spriteSelectedColor : spriteNormalColor;
                    btnText.color = isSelected ? spriteSelectedTextColor : spriteNormalTextColor;
                }
                else
                {
                    img.sprite = null;

                    if (item.type == SettingType.自定义按钮)
                    {
                        btnText.color = Color.white;
                        if (hasProvider)
                        {
                            img.color = isSelected ? new Color(0.2f, 0.7f, 0.5f) : new Color(0.4f, 0.4f, 0.4f);
                        }
                        else
                        {
                            img.color = new Color(0.2f, 0.6f, 0.8f);
                        }
                    }
                    else
                    {
                        btnText.color = isCrazy ? Color.white : Color.black;
                        img.color = isCrazy
                            ? (isSelected ? new Color(1f, 0.2f, 0.2f) : new Color(0.6f, 0.1f, 0.1f))
                            : (isSelected ? new Color(0.3f, 0.7f, 1f) : new Color(0.8f, 0.8f, 0.8f));
                    }
                }

                if (item.type == SettingType.自定义按钮)
                {
                    if (hasProvider)
                    {
                        btn.onClick.AddListener(() => {
                            provider.OnOptionSelected(optIndex);
                            if (this != null && gameObject.activeInHierarchy)
                            {
                                item.currentIndex = provider.GetCurrentIndex();
                                RefreshRowsPool();
                            }
                        });
                    }
                    else
                    {
                        btn.onClick.AddListener(() => item.customEvent?.Invoke());
                    }
                }
                else
                {
                    btn.onClick.AddListener(() => OnSettingChanged(item, optIndex));
                }

                if (customFont != null) btnText.font = customFont;
            }
            else
            {
                btnObj.SetActive(false);
            }
        }
    }

    private string[] GetOptionsByType(SettingType type)
    {
        switch (type)
        {
            case SettingType.阴影开关:
            case SettingType.渲染开关:
            case SettingType.SSGI开关:
            case SettingType.SetActive开关:
            case SettingType.DLSS开关:
            case SettingType.FSR2开关:
            case SettingType.光线追踪:
                return new[] { "开", "关" };

            case SettingType.阴影精度:
                return new[] { "高", "中", "低" };

            case SettingType.TerrainDetail精度:
                return new[] { "疯狂", "高", "中", "低" };

            default:
                return new[] { "默认" };
        }
    }

    private void OnSettingChanged(SettingItem item, int selectedIndex)
    {
        item.currentIndex = selectedIndex;
        ApplySettingLogic(item, selectedIndex);
        RefreshRowsPool();
    }

    private void OnPresetClicked(GlobalSettingConfig.GlobalPreset preset)
    {
        ApplyPreset(preset);
        RefreshRowsPool();
    }

    private void ApplyPreset(GlobalSettingConfig.GlobalPreset preset)
    {
        if (preset == null || preset.presetValues == null) return;

        foreach (var item in items)
        {
            if (item.type == SettingType.自定义按钮) continue;

            var targetVal = preset.presetValues.Find(v => v.type == item.type);
            if (targetVal != null)
            {
                string[] options = GetOptionsByType(item.type);
                if (targetVal.valueIndex >= 0 && targetVal.valueIndex < options.Length)
                {
                    item.currentIndex = targetVal.valueIndex;
                    ApplySettingLogic(item, item.currentIndex);
                }
            }
        }
    }

    private void ApplyStartupConfig()
    {
        if (globalConfig == null || globalConfig.globalPresets == null || globalConfig.globalPresets.Count == 0) return;

        int index = Mathf.Clamp(globalConfig.defaultPresetIndex, 0, globalConfig.globalPresets.Count - 1);
        var startupPreset = globalConfig.globalPresets[index];

        if (startupPreset != null)
        {
            ApplyPreset(startupPreset);
        }
    }

    private void ApplySettingLogic(SettingItem item, int selectedIndex)
    {
        string value = GetOptionsByType(item.type)[selectedIndex];

        switch (item.type)
        {
            case SettingType.阴影开关:
                var lightsForShadow = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var lightComp in lightsForShadow)
                {
                    lightComp.shadows = (selectedIndex == 0) ? LightShadows.Soft : LightShadows.None;
                }
                break;

            case SettingType.阴影精度:
                var lightsForRes = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var lightComp in lightsForRes)
                {
                    var hdLight = lightComp.GetComponent<HDAdditionalLightData>();
                    if (hdLight != null)
                    {
                        hdLight.SetShadowResolutionOverride(true);
                        hdLight.SetShadowResolution(selectedIndex switch
                        {
                            0 => 2048,
                            1 => 1024,
                            _ => 512
                        });
                    }
                }
                break;

            case SettingType.渲染开关:
                var volumes = FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var vol in volumes)
                {
                    vol.enabled = (selectedIndex == 0);
                }
                break;

            case SettingType.SSGI开关:
            case SettingType.SetActive开关:
            case SettingType.光线追踪:
                if (item.targetObject != null)
                {
                    item.targetObject.SetActive(selectedIndex == 0);
                }
                break;

            case SettingType.TerrainDetail精度:
                var terrains = FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (terrains != null && terrains.Length > 0)
                {
                    float density = selectedIndex switch
                    {
                        0 => 1.0f,
                        1 => 0.5f,
                        2 => 0.2f,
                        _ => 0f
                    };

                    foreach (var terrain in terrains)
                    {
                        terrain.detailObjectDensity = density;
                    }
                }

                if (value == "疯狂" && Application.isPlaying)
                {
                    StartCoroutine(FlashRedOnce());
                }
                break;

            case SettingType.DLSS开关:
                SetCameraUpscaling(true, selectedIndex == 0);
                break;

            case SettingType.FSR2开关:
                SetCameraUpscaling(false, selectedIndex == 0);
                break;
        }
    }

    private void CheckUpscalerSupport()
    {
        if (_supportChecked) return;
        _supportChecked = true;

        if (enableDebugSimulation)
        {
            _dlssSupported = simulateDlssSupport;
            _fsr2Supported = simulateFsr2Support;
        }
        else
        {
            _dlssSupported = HDDynamicResolutionPlatformCapabilities.DLSSDetected;
            _fsr2Supported = HDDynamicResolutionPlatformCapabilities.FSR2Detected;
        }
    }

    private bool IsSettingVisible(SettingItem item)
    {
        CheckUpscalerSupport();

        if (item.type == SettingType.DLSS开关)
            return _dlssSupported;

        if (item.type == SettingType.FSR2开关)
            return _fsr2Supported;

        if (item.type == SettingType.光线追踪)
            return enableDebugSimulation ? simulateRayTracingSupport : SystemInfo.supportsRayTracing;

        return true;
    }

    private void SetCameraUpscaling(bool dlss, bool enabled)
    {
        var cameras = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var cam in cameras)
        {
            var hdCam = cam.GetComponent<HDAdditionalCameraData>();
            if (hdCam == null) continue;

            if (dlss)
            {
                hdCam.allowDeepLearningSuperSampling = enabled;
                if (enabled) hdCam.allowFidelityFX2SuperResolution = false;
            }
            else
            {
                hdCam.allowFidelityFX2SuperResolution = enabled;
                if (enabled) hdCam.allowDeepLearningSuperSampling = false;
            }
        }
    }

    private IEnumerator FlashRedOnce()
    {
        if (_uiRoot == null) yield break;

        var overlayObj = new GameObject("TempRedFlash", typeof(RectTransform), typeof(Image));
        overlayObj.transform.SetParent(_uiRoot.transform, false);
        overlayObj.transform.SetAsLastSibling();

        var rt = overlayObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var img = overlayObj.GetComponent<Image>();
        img.color = new Color(1f, 0f, 0f, 0.4f);
        img.raycastTarget = false;

        float duration = 0.3f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(0.4f, 0f, elapsed / duration);
            img.color = new Color(1f, 0f, 0f, alpha);
            yield return null;
        }

        Destroy(overlayObj);
    }

    private GameObject CreateUIObject(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        return go;
    }
}

#if UNITY_EDITOR
[CustomPropertyDrawer(typeof(UltimateSettingPanel.SettingItem))]
public class SettingItemDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        var textProp = property.FindPropertyRelative("itemText");
        var typeProp = property.FindPropertyRelative("type");
        var targetProp = property.FindPropertyRelative("targetObject");
        var btnTextProp = property.FindPropertyRelative("customButtonText");
        var eventProp = property.FindPropertyRelative("customEvent");
        var providerProp = property.FindPropertyRelative("customProvider");

        float singleLineHeight = EditorGUIUtility.singleLineHeight;
        float spacing = EditorGUIUtility.standardVerticalSpacing;
        position.height = singleLineHeight;

        Rect textRect = new Rect(position.x, position.y, position.width * 0.5f - 2, singleLineHeight);
        Rect typeRect = new Rect(position.x + position.width * 0.5f, position.y, position.width * 0.5f, singleLineHeight);

        EditorGUI.PropertyField(textRect, textProp, GUIContent.none);
        EditorGUI.PropertyField(typeRect, typeProp, GUIContent.none);

        SettingType currentType = (SettingType)typeProp.enumValueIndex;
        
        if (currentType == SettingType.SetActive开关 || currentType == SettingType.SSGI开关 || currentType == SettingType.光线追踪)
        {
            position.y += singleLineHeight + spacing;
            EditorGUI.PropertyField(position, targetProp, new GUIContent("Target Object"));
        }
        
        if (currentType == SettingType.自定义按钮)
        {
            position.y += singleLineHeight + spacing;
            EditorGUI.PropertyField(position, providerProp, new GUIContent("Provider Script (Optional)"));
            
            bool hasProvider = providerProp.objectReferenceValue != null;
            
            if (!hasProvider)
            {
                position.y += singleLineHeight + spacing;
                EditorGUI.PropertyField(position, btnTextProp, new GUIContent("Button Text"));
            }
            
            position.y += singleLineHeight + spacing;
            float eventHeight = EditorGUI.GetPropertyHeight(eventProp, true);
            position.height = eventHeight;
            EditorGUI.PropertyField(position, eventProp, new GUIContent("On Click Event"), true);
        }

        EditorGUI.EndProperty();
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        var typeProp = property.FindPropertyRelative("type");
        var eventProp = property.FindPropertyRelative("customEvent");
        var providerProp = property.FindPropertyRelative("customProvider");
        float height = EditorGUIUtility.singleLineHeight;
        float spacing = EditorGUIUtility.standardVerticalSpacing;
        
        SettingType currentType = (SettingType)typeProp.enumValueIndex;
        
        if (currentType == SettingType.SetActive开关 || currentType == SettingType.SSGI开关 || currentType == SettingType.光线追踪)
        {
            height += EditorGUIUtility.singleLineHeight + spacing;
        }
        
        if (currentType == SettingType.自定义按钮)
        {
            height += EditorGUIUtility.singleLineHeight + spacing; 
            bool hasProvider = providerProp.objectReferenceValue != null;
            if (!hasProvider)
            {
                height += EditorGUIUtility.singleLineHeight + spacing; 
            }
            height += EditorGUI.GetPropertyHeight(eventProp, true) + spacing; 
        }
        
        return height;
    }
}
#endif