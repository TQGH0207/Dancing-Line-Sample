using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("过渡设置")]
    [SerializeField] private float fadeDuration = 1.0f;
    [SerializeField] private string loadingSceneName = "Loading";  // 请确保与Build Settings一致

    private GameObject fadePanel;
    private CanvasGroup fadeCanvasGroup;
    private string targetScene;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void StartSceneTransition(string targetSceneName)
    {
        targetScene = targetSceneName;
        Debug.Log($"[SceneTransition] 开始加载目标场景: {targetSceneName}");
        StartCoroutine(TransitionRoutine());
    }

    private IEnumerator TransitionRoutine()
    {
        // 1. 黑屏淡出（遮住当前画面）
        Debug.Log("[SceneTransition] 步骤1: 黑屏淡出");
        yield return StartCoroutine(FadeOut());

        // 2. 检查过渡场景是否存在
        if (!Application.CanStreamedLevelBeLoaded(loadingSceneName))
        {
            Debug.LogError($"[SceneTransition] 错误：过渡场景 '{loadingSceneName}' 不存在或未添加到 Build Settings！");
            // 如果过渡场景不存在，直接黑屏加载目标场景（避免卡死）
            yield return StartCoroutine(LoadTargetSceneDirectly());
            yield break;
        }

        // 3. 同步加载过渡场景（很小，瞬间完成）
        Debug.Log($"[SceneTransition] 步骤2: 同步加载过渡场景: {loadingSceneName}");
        SceneManager.LoadScene(loadingSceneName);
        // 等待一帧让场景完全加载
        yield return null;

        // 4. 黑屏淡入（露出进度条UI）
        Debug.Log("[SceneTransition] 步骤3: 黑屏淡入（露出进度条）");
        yield return StartCoroutine(FadeIn());

        // 5. 查找加载UI
        LoadingScreenUI loadingUI = FindObjectOfType<LoadingScreenUI>();
        if (loadingUI == null)
            Debug.LogError("[SceneTransition] 警告：未在过渡场景中找到 LoadingScreenUI 组件！");
        else
            Debug.Log("[SceneTransition] 成功找到 LoadingScreenUI");

        // 6. 开始异步加载目标场景
        Debug.Log("[SceneTransition] 步骤4: 开始异步加载目标场景");
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(targetScene);
        if (asyncLoad == null)
        {
            Debug.LogError($"[SceneTransition] 无法加载目标场景 '{targetScene}'，请检查场景名和Build Settings");
            yield break;
        }
        asyncLoad.allowSceneActivation = false;

        // ----- 平滑进度条更新 -----
        float displayProgress = 0f;           // 当前显示的进度（0~1）
        float smoothSpeed = 0.8f;            // 增长速度（越大跟踪越快）

        // 只要真实进度没到0.9（代表加载还没完成）
        while (asyncLoad.progress < 0.9f)
        {
            // 真实进度（0~0.9映射到0~1）
            float realProgress = Mathf.Clamp01(asyncLoad.progress / 0.9f);
            // 平滑逼近真实进度
            displayProgress = Mathf.Lerp(displayProgress, realProgress, Time.deltaTime * smoothSpeed);
            // 确保显示不低于真实进度（避免卡住）
            if (displayProgress < realProgress)
                displayProgress = realProgress;

            if (loadingUI != null)
                loadingUI.UpdateProgress(displayProgress);

            yield return null;
        }

        // 真实进度已到0.9，代表资源加载完毕，现在平滑补到100%
        Debug.Log("[SceneTransition] 加载达到90%，平滑补全到100%");
        while (displayProgress < 1f)
        {
            displayProgress += Time.deltaTime * 0.4f; // 大约2.5秒走完，可调节
            if (displayProgress > 1f)
                displayProgress = 1f;
            if (loadingUI != null)
                loadingUI.UpdateProgress(displayProgress);
            yield return null;
        }

        // 让玩家看到100%停留一下
        yield return new WaitForSeconds(0.3f);

        // 7. 再次黑屏淡出（遮住加载场景，准备切到目标）
        Debug.Log("[SceneTransition] 步骤5: 再次黑屏淡出");
        yield return StartCoroutine(FadeOut());

        // 8. 允许切换到目标场景
        Debug.Log($"[SceneTransition] 步骤6: 允许切换到目标场景: {targetScene}");
        asyncLoad.allowSceneActivation = true;

        // 等待场景切换完成
        while (!asyncLoad.isDone)
            yield return null;

        // 9. 目标场景加载完成，黑屏淡入（显示目标场景）
        Debug.Log("[SceneTransition] 步骤7: 目标场景加载完成，黑屏淡入");
        yield return StartCoroutine(FadeIn());

        Debug.Log("[SceneTransition] 全部完成！");
    }

    // 备用方案：如果过渡场景不存在，直接加载目标场景（带黑屏）
    private IEnumerator LoadTargetSceneDirectly()
    {
        Debug.Log($"[SceneTransition] 备用方案：直接加载目标场景 {targetScene}");
        AsyncOperation async = SceneManager.LoadSceneAsync(targetScene);
        if (async == null)
        {
            Debug.LogError($"无法加载场景 {targetScene}，请检查！");
            yield break;
        }
        async.allowSceneActivation = false;
        // 等待加载完成（进度到0.9）
        while (async.progress < 0.9f)
            yield return null;
        // 激活
        async.allowSceneActivation = true;
        while (!async.isDone)
            yield return null;
        // 淡入
        yield return StartCoroutine(FadeIn());
    }

    // ---------- 黑屏遮罩控制 ----------
    private IEnumerator FadeOut()
    {
        CreateFadePanel();
        fadeCanvasGroup.alpha = 0;
        while (fadeCanvasGroup.alpha < 1)
        {
            fadeCanvasGroup.alpha += Time.deltaTime / fadeDuration;
            yield return null;
        }
        fadeCanvasGroup.alpha = 1;
        Debug.Log($"[Fade] 淡出完成");
    }

    public IEnumerator FadeIn()
    {
        // 如果引用丢失，尝试重新获取
        if (fadeCanvasGroup == null)
        {
            Debug.LogWarning("[Fade] fadeCanvasGroup 为 null，重新获取");
            fadePanel = GameObject.Find("FadePanel");
            if (fadePanel != null)
                fadeCanvasGroup = fadePanel.GetComponent<CanvasGroup>();
            else
            {
                Debug.LogError("[Fade] 无法找到 FadePanel，放弃淡入");
                yield break;
            }
        }

        while (fadeCanvasGroup.alpha > 0)
        {
            fadeCanvasGroup.alpha -= Time.deltaTime / fadeDuration;
            yield return null;
        }
        fadeCanvasGroup.alpha = 0;
        Debug.Log($"[Fade] 淡入完成");
    }

    private void CreateFadePanel()
    {
        if (fadePanel != null) return;

        fadePanel = new GameObject("FadePanel");
        DontDestroyOnLoad(fadePanel);

        Canvas canvas = fadePanel.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        fadeCanvasGroup = fadePanel.AddComponent<CanvasGroup>();

        Image image = fadePanel.AddComponent<Image>();
        image.color = Color.black;

        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;

        Debug.Log("[Fade] 创建黑屏遮罩");
    }
}