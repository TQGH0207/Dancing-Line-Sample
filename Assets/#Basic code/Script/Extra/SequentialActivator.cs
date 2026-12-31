using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SequentialActivateDeactivate : MonoBehaviour
{
    [Header("要依次处理的物体列表")]
    public GameObject[] objectsToProcess;   // 这些物体初始状态应为未激活

    [Header("每个物体保持激活的时间（秒）")]
    public float activeDuration = 5f;

    [Header("UI 引用")]
    public Text progressText;               // 显示 "Scene Preheating (x%)"
    public GameObject loadingPanel;         // 整个加载界面（可选）

    [Header("完成后场景切换（可选）")]
    public string nextSceneName;            // 预热完成后要加载的下一个场景名称（留空则不切换）

    private void Start()
    {
        // 显示加载界面
        if (loadingPanel != null)
            loadingPanel.SetActive(true);

        // 确保所有物体初始为未激活（可选，你也可以手动保证）
        foreach (var obj in objectsToProcess)
        {
            if (obj != null) obj.SetActive(false);
        }

        StartCoroutine(ProcessSequence());
    }

    private IEnumerator ProcessSequence()
    {
        int total = objectsToProcess.Length;
        GameObject previous = null;

        for (int i = 0; i < total; i++)
        {
            GameObject current = objectsToProcess[i];
            if (current == null) continue;

            // 激活当前物体
            current.SetActive(true);
            Debug.Log($"激活: {current.name} ({i + 1}/{total})");

            // 更新百分比文字（基于已激活+即将激活的计数？这里按已处理数量算）
            int percent = (i + 1) * 100 / total;
            if (progressText != null)
                progressText.text = $"场景预热中，请不要点击 ({percent}%)";

            // 等待指定时长
            yield return new WaitForSecondsRealtime(activeDuration);

            // 在激活下一个之前，把上一个物体 inactive 掉（第一个没有上一个）
            if (previous != null && previous != current)
            {
                previous.SetActive(false);
                Debug.Log($"未激活: {previous.name}");
            }

            previous = current;
        }

        // 最后一个物体在等待结束后也 inactive（可选，根据需求）
        if (previous != null)
        {
            previous.SetActive(false);
            Debug.Log($"最终未激活: {previous.name}");
        }

        // 全部处理完成，隐藏加载界面
        if (loadingPanel != null)
            loadingPanel.SetActive(false);
        if (progressText != null)
            progressText.text = "";

        Debug.Log("预热流程完成");

        // 如果需要切换场景
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            Scene currentScene = SceneManager.GetActiveScene();
            AsyncOperation loadOp = SceneManager.LoadSceneAsync(nextSceneName);
            yield return loadOp;
            if (currentScene.IsValid())
                SceneManager.UnloadSceneAsync(currentScene);
        }
    }
}