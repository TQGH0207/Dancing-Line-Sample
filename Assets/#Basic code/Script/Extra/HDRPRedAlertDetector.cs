using System.Collections;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class HDRPRenderAnomalyDetector : MonoBehaviour
{
    [Header("Capture")]
    [Tooltip("Capture size. 64x64 is enough for ratio checks.")]
    [SerializeField] private int captureSize = 64;

    [Header("Timing")]
    [Tooltip("Seconds after entering the scene before the single check.")]
    [SerializeField] private float delayBeforeCheck = 1f;

    [Header("Red Detection (hue-based, same source as black)")]
    [Tooltip("Reddish pixel ratio above this value triggers the warning.")]
    [Range(0.01f, 1f)]
    [SerializeField] private float redPixelRatioThreshold = 0.10f;
    [Tooltip("Hue half-range around 0 deg. 0.08 ~= +/-29 deg.")]
    [Range(0f, 0.2f)]
    [SerializeField] private float hueHalfRange = 0.08f;
    [Tooltip("Saturation lower bound.")]
    [Range(0f, 1f)]
    [SerializeField] private float minSaturation = 0.45f;
    [Tooltip("Value (brightness) lower bound.")]
    [Range(0f, 1f)]
    [SerializeField] private float minValue = 0.20f;

    [Header("Black Detection (achromatic)")]
    [Tooltip("Saturation must be below this to count as achromatic (gray/black).")]
    [Range(0f, 0.5f)]
    [SerializeField] private float blackMaxSaturation = 0.10f;
    [Tooltip("Value (brightness) must be below this to count as black-ish gray.")]
    [Range(0f, 0.5f)]
    [SerializeField] private float blackMaxValue = 0.15f;
    [Tooltip("Black-ish pixel ratio above this value triggers the warning.")]
    [Range(0.5f, 1f)]
    [SerializeField] private float blackPixelRatioThreshold = 0.95f;

    [Header("Warning UI")]
    [Tooltip("Background color of the warning screen. Default: Windows BSOD blue #0078D7.")]
    [SerializeField] private Color warningBackgroundColor = new Color(0f, 0.4705882f, 0.8431373f, 1f);
    [SerializeField] private Color warningTextColor = Color.white;
    [Tooltip("Left margin in reference-resolution pixels.")]
    [SerializeField] private float textLeftMargin = 120f;
    [Tooltip("Top margin in reference-resolution pixels.")]
    [SerializeField] private float textTopMargin = 100f;
    [Tooltip("Font size in reference-resolution pixels.")]
    [SerializeField] private int textFontSize = 34;

    [Header("Message")]
    [SerializeField]
    [TextArea]
    private string warningMessage =
        ":(\n" +
        "视频卡已损坏。\n" +
        "请尝试重启计算机。如果问题仍然存在，请尝试更换显卡，或更换一台设备后重新运行。\n" +
        "如需协助，请携带本机配置信息加入群（815039625）进行反馈。";

    private GameObject _warningRoot;

    private void Start()
    {
        StartCoroutine(CheckOnceRoutine());
    }

    private void OnDestroy()
    {
        if (_warningRoot != null) Destroy(_warningRoot);
    }

    private IEnumerator CheckOnceRoutine()
    {
        yield return new WaitForSecondsRealtime(delayBeforeCheck);

        yield return new WaitForEndOfFrame();

        var rt = new RenderTexture(captureSize, captureSize, 24, RenderTextureFormat.ARGBFloat);
        rt.Create();

        ScreenCapture.CaptureScreenshotIntoRenderTexture(rt);

        var request = AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBAFloat);
        yield return new WaitUntil(() => request.done);

        if (request.hasError)
        {
            Debug.LogWarning("[RenderCheck] AsyncGPUReadback error, skip.");
            rt.Release();
            Destroy(rt);
            yield break;
        }

        var data = request.GetData<Color>();
        int total = data.Length;
        if (total == 0)
        {
            rt.Release();
            Destroy(rt);
            yield break;
        }

        int redCount = 0;
        int blackCount = 0;
        for (int i = 0; i < total; i++)
        {
            Color c = data[i];
            if (IsReddish(c)) redCount++;
            if (IsBlackish(c)) blackCount++;
        }

        float redRatio = (float)redCount / total;
        float blackRatio = (float)blackCount / total;

        Debug.Log($"[RenderCheck] red = {redRatio:P2} ({redCount}/{total}), black = {blackRatio:P2} ({blackCount}/{total})");

        rt.Release();
        Destroy(rt);

        bool redBlast = redRatio > redPixelRatioThreshold;
        bool blackBlast = blackRatio > blackPixelRatioThreshold;

        if (redBlast || blackBlast)
        {
            Debug.Log($"[RenderCheck] anomaly. red={redBlast}, black={blackBlast}");
            BuildWarningUI();
        }
    }

    private bool IsReddish(Color c)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        if (s < minSaturation || v < minValue) return false;
        return h <= hueHalfRange || h >= 1f - hueHalfRange;
    }

    private bool IsBlackish(Color c)
    {
        Color.RGBToHSV(c, out _, out float s, out float v);
        return s < blackMaxSaturation && v < blackMaxValue;
    }

    private void BuildWarningUI()
    {
        if (_warningRoot != null) return;

        _warningRoot = new GameObject("RenderWarningCanvas");
        DontDestroyOnLoad(_warningRoot);

        var canvas = _warningRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;

        var scaler = _warningRoot.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        _warningRoot.AddComponent<GraphicRaycaster>();

        var bg = new GameObject("BlueScreenBG", typeof(RectTransform));
        bg.transform.SetParent(_warningRoot.transform, false);
        var bgImg = bg.AddComponent<Image>();
        bgImg.color = warningBackgroundColor;
        var bgRT = bgImg.rectTransform;
        bgRT.anchorMin = Vector2.zero;
        bgRT.anchorMax = Vector2.one;
        bgRT.offsetMin = Vector2.zero;
        bgRT.offsetMax = Vector2.zero;

        var txtGO = new GameObject("WarningText", typeof(RectTransform));
        txtGO.transform.SetParent(bg.transform, false);

        var txt = txtGO.AddComponent<Text>();
        txt.text = warningMessage;
        txt.color = warningTextColor;
        txt.font = GetBuiltinFont();
        txt.alignment = TextAnchor.UpperLeft;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Truncate;
        txt.resizeTextForBestFit = false;
        txt.fontSize = textFontSize;
        txt.lineSpacing = 1.2f;

        // Anchor to top-left, keep a margin, and let width stretch to the right edge.
        var trt = txt.rectTransform;
        trt.anchorMin = new Vector2(0f, 1f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0f, 1f);
        trt.anchoredPosition = new Vector2(textLeftMargin, -textTopMargin);
        trt.sizeDelta = new Vector2(-textLeftMargin * 2f, 800f);
    }

    private static Font GetBuiltinFont()
    {
#if UNITY_2022_2_OR_NEWER
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        return Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
    }
}