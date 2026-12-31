using UnityEngine;
using UnityEngine.Events;

public class StartButtonProvider : MonoBehaviour, ICustomSettingProvider
{
    [Tooltip("点击开始时触发的事件")]
    public UnityEvent onStartClicked;

    // 1. UI 上显示的选项名字（永远只显示一个“开始”）
    public string[] GetOptions()
    {
        return new string[] { "开始" };
    }

    // 2. 返回当前高亮索引（固定为0即可）
    public int GetCurrentIndex()
    {
        return 0;
    }

    // 3. 当玩家点击“开始”按钮时触发
    public void OnOptionSelected(int index)
    {
        Debug.Log("<color=green>[开始]</color> 按钮被点击，执行事件并关闭面板！");

        // 执行你在 Inspector 里绑定的事件
        onStartClicked?.Invoke();

        // 自动寻找父级面板并隐藏
        var panel = GetComponentInParent<UltimateSettingPanel>();
        if (panel == null) panel = FindFirstObjectByType<UltimateSettingPanel>(); // 如果没挂在面板子物体上，全场景找

        if (panel != null)
        {
            panel.HideUI();
        }
    }
}