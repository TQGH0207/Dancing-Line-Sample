using UnityEngine;

public class SceneLoaderButton : MonoBehaviour
{
    [SerializeField] private string targetSceneName = "GameScene";

    // 由按钮 OnClick 调用
    public void LoadTargetScene()
    {
        if (SceneTransitionManager.Instance != null)
            SceneTransitionManager.Instance.StartSceneTransition(targetSceneName);
        else
            Debug.LogError("SceneTransitionManager 实例不存在！");
    }
}