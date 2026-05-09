using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public class CrosshairHud : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform crosshairRoot;
    [SerializeField] private Image topLine;
    [SerializeField] private Image bottomLine;
    [SerializeField] private Image leftLine;
    [SerializeField] private Image rightLine;

    [Header("Armed")]
    [SerializeField] private Color armedColor = new Color(1f, 1f, 1f, 0.9f);
    [SerializeField] private float armedLength = 14f;
    [SerializeField] private float armedThickness = 2f;
    [SerializeField] private float armedGap = 6f;

    [Header("Unarmed")]
    [SerializeField] private Color unarmedColor = new Color(1f, 1f, 1f, 0.35f);
    [SerializeField] private float unarmedLength = 9f;
    [SerializeField] private float unarmedThickness = 1.5f;
    [SerializeField] private float unarmedGap = 5f;

    private bool isArmed;

    private void Awake()
    {
        EnsureElements();
        ApplyState();
    }

    public void SetArmed(bool armed)
    {
        if (isArmed == armed)
            return;

        isArmed = armed;
        ApplyState();
    }

    public void Refresh()
    {
        EnsureElements();
        ApplyState();
    }

    public void SetVisible(bool visible)
    {
        EnsureElements();

        if (crosshairRoot != null)
            crosshairRoot.gameObject.SetActive(visible);
    }

    private void EnsureElements()
    {
        if (crosshairRoot == null)
            crosshairRoot = CreateCrosshairRoot();

        SetupRoot(crosshairRoot);

        topLine = EnsureLine(topLine, "Top");
        bottomLine = EnsureLine(bottomLine, "Bottom");
        leftLine = EnsureLine(leftLine, "Left");
        rightLine = EnsureLine(rightLine, "Right");
    }

    private RectTransform CreateCrosshairRoot()
    {
        Transform existing = transform.Find("Crosshair");
        if (existing != null && existing.TryGetComponent(out RectTransform existingRoot))
            return existingRoot;

        GameObject root = new GameObject("Crosshair", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        return root.GetComponent<RectTransform>();
    }

    private static void SetupRoot(RectTransform root)
    {
        root.anchorMin = new Vector2(0.5f, 0.5f);
        root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0.5f, 0.5f);
        root.anchoredPosition = Vector2.zero;
        root.sizeDelta = Vector2.zero;
    }

    private Image EnsureLine(Image current, string lineName)
    {
        if (current != null)
            return current;

        Transform existing = crosshairRoot.Find(lineName);
        if (existing != null && existing.TryGetComponent(out Image existingImage))
            return existingImage;

        GameObject line = new GameObject(lineName, typeof(RectTransform), typeof(Image));
        line.transform.SetParent(crosshairRoot, false);

        Image image = line.GetComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    private void ApplyState()
    {
        if (topLine == null || bottomLine == null || leftLine == null || rightLine == null)
            return;

        Color color = isArmed ? armedColor : unarmedColor;
        float length = Mathf.Max(0f, isArmed ? armedLength : unarmedLength);
        float thickness = Mathf.Max(0f, isArmed ? armedThickness : unarmedThickness);
        float gap = Mathf.Max(0f, isArmed ? armedGap : unarmedGap);

        ConfigureLine(topLine, new Vector2(thickness, length), new Vector2(0f, gap + length * 0.5f), color);
        ConfigureLine(bottomLine, new Vector2(thickness, length), new Vector2(0f, -gap - length * 0.5f), color);
        ConfigureLine(leftLine, new Vector2(length, thickness), new Vector2(-gap - length * 0.5f, 0f), color);
        ConfigureLine(rightLine, new Vector2(length, thickness), new Vector2(gap + length * 0.5f, 0f), color);
    }

    private static void ConfigureLine(Image image, Vector2 size, Vector2 position, Color color)
    {
        RectTransform rectTransform = image.rectTransform;
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.sizeDelta = size;
        rectTransform.anchoredPosition = position;

        image.color = color;
    }
}
