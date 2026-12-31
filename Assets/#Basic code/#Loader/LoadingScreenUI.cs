using UnityEngine;
using UnityEngine.UI;

public class LoadingScreenUI : MonoBehaviour
{
    [SerializeField] private Slider progressSlider;
    [SerializeField] private Text progressText;

    private void Awake()
    {
        // 自动查找（如果未拖拽）
        if (progressSlider == null)
            progressSlider = GetComponentInChildren<Slider>();
        if (progressText == null)
            progressText = GetComponentInChildren<Text>();

        if (progressSlider == null || progressText == null)
            Debug.LogError("LoadingScreenUI 缺少 Slider 或 Text 引用！");
    }

    /// <summary>
    /// 由 SceneTransitionManager 调用更新进度
    /// </summary>
    public void UpdateProgress(float progress)
    {
        if (progressSlider != null)
            progressSlider.value = progress;
        if (progressText != null)
            progressText.text = (progress * 100).ToString("F0") + "%";
    }
}