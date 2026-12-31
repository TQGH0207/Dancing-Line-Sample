using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Recorder;
#endif

public class RecorderStopper : MonoBehaviour
{
    // 被调用
    public void StopRecorder()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying) return;

        //需要有Recorder窗口
        var windows = Resources.FindObjectsOfTypeAll<RecorderWindow>();
        foreach (var window in windows)
        {
            if (window != null && window.IsRecording())
            {
                window.StopRecording();
                Debug.Log("[RecorderStopper] Recorder 已停止。");
                // 如果只想停止第一个 可以在这里 break
            }
        }
#endif
    }
}