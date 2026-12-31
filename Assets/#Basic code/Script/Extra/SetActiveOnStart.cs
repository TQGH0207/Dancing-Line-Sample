
using UnityEngine;

[System.Serializable]
public class ObjectActiveSetting
{
    public GameObject targetObject;   
    public bool activeOnStart;        
}

public class SetActiveOnStart : MonoBehaviour
{
    [Header("Object List")]
    [SerializeField] private ObjectActiveSetting[] settings;

    private void Start()
    {
        if (settings == null || settings.Length == 0)
        {
            Debug.LogWarning("None Object!");
            return;
        }

        foreach (var setting in settings)
        {
            if (setting.targetObject != null)
            {
                setting.targetObject.SetActive(setting.activeOnStart);
            }
            else
            {
                Debug.LogWarning("Null Object!");
            }
        }
    }
}