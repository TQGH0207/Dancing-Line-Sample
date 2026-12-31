using UnityEngine;

// 改名并实现我们面板的接口
public class AutoTurnToggleProvider : MonoBehaviour, ICustomSettingProvider
{
    [Header("目标脚本")]
    public LineScript lineScript;

    [Header("显示文字")]
    public string onText = "ON";
    public string offText = "OFF";

    private void Awake()
    {
        if (lineScript == null)
            lineScript = FindObjectOfType<LineScript>();

        if (lineScript == null)
            Debug.LogError("AutoTurnToggleProvider: 场景中未找到 LineScript 组件！");
    }

    // ================= 适配面板的接口实现 =================

    // 1. 告诉 UI 显示什么选项
    public string[] GetOptions()
    {
        return new string[] { onText, offText };
    }

    // 2. 告诉 UI 当前应该高亮哪一个选项 (0为开，1为关)
    public int GetCurrentIndex()
    {
        if (lineScript == null) return 0;
        return lineScript.UseAutoTurn ? 0 : 1;
    }

    // 3. 接收 UI 的点击事件
    public void OnOptionSelected(int index)
    {
        if (lineScript == null) return;

        // index == 0 代表点了 ON，否则是 OFF
        lineScript.UseAutoTurn = (index == 0);
    }
}