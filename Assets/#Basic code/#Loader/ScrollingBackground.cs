using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class ScrollingBackground : MonoBehaviour
{
    [Header("背景图片列表（批量拖入）")]
    [SerializeField] private Texture[] textures;

    [Header("切换设置")]
    [SerializeField] private float displayDuration = 3f;   // 每张图片显示时间（秒）
    [SerializeField] private float fadeDuration = 0.5f;    // 黑屏过渡时间（秒）

    private RawImage rawImage;
    private int currentIndex = 0;
    private float timer = 0f;
    private bool isFading = false;

    private void Start()
    {
        rawImage = GetComponent<RawImage>();
        if (rawImage == null)
        {
            Debug.LogError("ScrollingBackground: 需要 RawImage 组件");
            return;
        }

        if (textures == null || textures.Length == 0)
        {
            Debug.LogError("ScrollingBackground: 请至少指定一张图片");
            return;
        }

        // 显示第一张
        rawImage.texture = textures[0];
        rawImage.color = Color.white;   // 确保可见
        currentIndex = 0;
        timer = 0f;
    }

    private void Update()
    {
        if (isFading || textures.Length <= 1) return;

        timer += Time.deltaTime;
        if (timer >= displayDuration)
        {
            timer = 0f;
            // 开始黑屏切换
            StartCoroutine(SwitchWithFade());
        }
    }

    private IEnumerator SwitchWithFade()
    {
        isFading = true;

        // 1. 黑屏（将图片颜色逐渐变黑）
        float elapsed = 0f;
        Color startColor = Color.white;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeDuration;
            rawImage.color = Color.Lerp(startColor, Color.black, t);
            yield return null;
        }
        rawImage.color = Color.black;

        // 2. 切换图片
        currentIndex = (currentIndex + 1) % textures.Length;
        rawImage.texture = textures[currentIndex];

        // 3. 淡入（从黑到正常）
        elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeDuration;
            rawImage.color = Color.Lerp(Color.black, Color.white, t);
            yield return null;
        }
        rawImage.color = Color.white;

        isFading = false;
    }
}