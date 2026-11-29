using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(RectTransform))]
public class RectScaleOnHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private float increaseX = 0.1f;
    [SerializeField] private float increaseY = 0.1f;
    [SerializeField] private float speed = 12f;

    private RectTransform rectTransform;
    private Vector3 initialScale;
    private Vector3 targetScale;
    private bool hovered;
    private bool locked;

    public bool Locked => locked;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        initialScale = rectTransform.localScale;
        targetScale = initialScale;
    }

    private void OnDisable()
    {
        if (rectTransform == null) return;

        hovered = false;
        targetScale = initialScale;
        rectTransform.localScale = initialScale;
    }

    private void Update()
    {
        if (speed <= 0f)
        {
            rectTransform.localScale = targetScale;
            return;
        }

        rectTransform.localScale = Vector3.Lerp(
            rectTransform.localScale,
            targetScale,
            speed * Time.unscaledDeltaTime);
    }

    public void SetLocked(bool value)
    {
        locked = value;

        if (rectTransform != null)
            RefreshTarget();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        RefreshTarget();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        RefreshTarget();
    }

    private void RefreshTarget()
    {
        bool grow = hovered && !locked;

        targetScale = grow
            ? new Vector3(initialScale.x + increaseX, initialScale.y + increaseY, initialScale.z)
            : initialScale;
    }
}