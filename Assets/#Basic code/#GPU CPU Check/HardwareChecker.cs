using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class HardwareChecker : MonoBehaviour
{
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private Text resultText;

    [SerializeField] private float animDuration = 0.35f;

    [SerializeField] private TextAsset hardwareListFile;

    [SerializeField] private string nextSceneName = "GameScene";
    [SerializeField] private float startDelay = 1f;
    [SerializeField] private float checkDelay = 1f;
    [SerializeField] private float passDelay = 1f;
    [SerializeField] private float failExitDelay = 3f;

    [SerializeField] private bool debugMode = false;
    [SerializeField] private bool forcePass = false;
    [SerializeField] private bool forceFail = false;
    [SerializeField] private bool logDetails = true;

    private readonly List<string> gpuList = new List<string>();
    private readonly List<string> cpuList = new List<string>();

    private const string CHECKING_MSG = "正在检查您的设备...";
    private const string PASS_MSG = "检测通过，即将进入关卡";
    private const string FAIL_MSG = "经检测，您的电脑性能可能不足以运行本关，请尝试更换设备";

    private const float MIN_RAM_MB = 15500f;

    private void Awake()
    {
        if (resultPanel != null)
        {
            resultPanel.transform.localScale = Vector3.zero;
            resultPanel.SetActive(false);
        }
    }

    private void Start()
    {
        ClearLingeringFadePanel();
        LoadHardwareList();
        StartCoroutine(CheckRoutine());
    }

    private void ClearLingeringFadePanel()
    {
        var stray = GameObject.Find("FadePanel");
        if (stray == null) return;

        var cg = stray.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;
        }
        stray.SetActive(false);
    }

    private void LoadHardwareList()
    {
        gpuList.Clear();
        cpuList.Clear();

        if (hardwareListFile == null)
        {
            Debug.LogError("[HW] hardwareListFile not assigned.");
            return;
        }

        List<string> current = null;
        foreach (var raw in hardwareListFile.text.Split('\n'))
        {
            string line = raw.Trim();
            if (string.IsNullOrEmpty(line)) continue;

            if (line.Equals("GPU", System.StringComparison.OrdinalIgnoreCase)) { current = gpuList; continue; }
            if (line.Equals("CPU", System.StringComparison.OrdinalIgnoreCase)) { current = cpuList; continue; }

            if (current != null) current.Add(line);
        }

        if (!gpuList.Any(x => x.Equals("RTX PRO 6000", System.StringComparison.OrdinalIgnoreCase)))
            gpuList.Add("RTX PRO 6000");

        if (logDetails)
            Debug.Log($"[HW] Loaded {gpuList.Count} GPUs, {cpuList.Count} CPUs (RTX PRO 6000 included).");
    }

    private IEnumerator CheckRoutine()
    {
        // 1. Wait 1s with no UI visible.
        yield return new WaitForSeconds(startDelay);

        // 2. Show panel with "checking" text (plays scale animation).
        yield return ShowPanelRoutine(CHECKING_MSG);

        // 3. Keep "checking" text on screen for 1s.
        yield return new WaitForSeconds(checkDelay);

        // 4. Run the actual check.
        bool pass;
        if (debugMode && (forcePass || forceFail))
        {
            pass = forcePass;
            Debug.Log($"[HW] DEBUG: forced {(pass ? "PASS" : "FAIL")}");
        }
        else
        {
            pass = RunCheck();
        }

        // 5. Swap text to the result.
        SetPanelText(pass ? PASS_MSG : FAIL_MSG);

        if (pass)
        {
            yield return new WaitForSeconds(passDelay);
            DoSceneTransition();
        }
        else
        {
            yield return new WaitForSeconds(failExitDelay);

#if UNITY_EDITOR
            Debug.Log("已退出");
#else
            Application.Quit();
#endif
        }
    }

    private bool RunCheck()
    {
        string gpu = SystemInfo.graphicsDeviceName ?? "";
        string cpu = SystemInfo.processorType ?? "";
        int ramMB = SystemInfo.systemMemorySize;

        bool gpuOK = MatchAny(gpu, gpuList);
        bool cpuOK = MatchAny(cpu, cpuList);
        bool ramOK = ramMB >= MIN_RAM_MB;

        if (logDetails)
        {
            Debug.Log($"[HW] GPU: \"{gpu}\" -> {(gpuOK ? "OK" : "MISS")}");
            Debug.Log($"[HW] CPU: \"{cpu}\" -> {(cpuOK ? "OK" : "MISS")}");
            Debug.Log($"[HW] RAM: {ramMB} MB ({ramMB / 1024f:F1} GB) -> {(ramOK ? "OK" : "MISS")}");
        }

        return gpuOK && cpuOK && ramOK;
    }

    // Longest-first, whole-word match. "RTX 3080 Ti" beats "RTX 3080"; "i7-9700K" does not match "i7-9700".
    private bool MatchAny(string detected, List<string> list)
    {
        if (string.IsNullOrEmpty(detected) || list.Count == 0) return false;
        string upper = detected.ToUpperInvariant();

        foreach (var entry in list.OrderByDescending(s => s.Length))
        {
            string e = entry.ToUpperInvariant();
            int idx = 0;
            while ((idx = upper.IndexOf(e, idx, System.StringComparison.Ordinal)) >= 0)
            {
                bool startOK = idx == 0 || !char.IsLetterOrDigit(upper[idx - 1]);
                int endIdx = idx + e.Length;
                bool endOK = endIdx >= upper.Length || !char.IsLetterOrDigit(upper[endIdx]);
                if (startOK && endOK) return true;
                idx++;
            }
        }
        return false;
    }

    private void SetPanelText(string msg)
    {
        if (resultText != null) resultText.text = msg;
    }

    private IEnumerator ShowPanelRoutine(string msg)
    {
        SetPanelText(msg);

        if (resultPanel == null)
        {
            Debug.LogWarning("[HW] resultPanel not assigned, skipping UI.");
            yield break;
        }

        resultPanel.transform.localScale = Vector3.zero;
        resultPanel.SetActive(true);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, animDuration);
            float k = Mathf.Clamp01(t);
            float s = EaseOutCubic(k);
            resultPanel.transform.localScale = Vector3.one * s;
            yield return null;
        }
        resultPanel.transform.localScale = Vector3.one;
    }

    // 0 -> 1, monotonic, no overshoot.
    private static float EaseOutCubic(float t)
    {
        float f = 1f - t;
        return 1f - f * f * f;
    }

    private void DoSceneTransition()
    {
        if (SceneTransitionManager.Instance != null)
        {
            Debug.Log($"[HW] Passed, transitioning to {nextSceneName}.");
            SceneTransitionManager.Instance.StartSceneTransition(nextSceneName);
        }
        else
        {
            Debug.LogError("[HW] SceneTransitionManager instance not found.");
        }
    }
}