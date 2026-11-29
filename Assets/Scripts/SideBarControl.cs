using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class SideBarControl : MonoBehaviour
{
    [Header("Bouton")]
    [SerializeField] private Button toggleButton;

    [Header("Sidebar (Pos X)")]
    [FormerlySerializedAs("rightTarget")]
    [SerializeField] private RectTransform sidebarTarget;
    [SerializeField] private float sidebarClosedX = -237.75f;
    [SerializeField] private float sidebarOpenX = 10f;

    [Header("Objet Left")]
    [SerializeField] private RectTransform leftTarget;
    [SerializeField] private float leftClosed = 10f;
    [SerializeField] private float leftOpen = 247.48f;

    [Header("Animation")]
    [Tooltip("0 = changement instantané")]
    [SerializeField] private float speed = 12f;

    [SerializeField, HideInInspector] private bool isOpen;

    private float currentSidebarX;
    private float currentLeft;

    public bool IsOpen => isOpen;

    private void OnEnable()
    {
        if (toggleButton != null)
            toggleButton.onClick.AddListener(Toggle);
    }

    private void OnDisable()
    {
        if (toggleButton != null)
            toggleButton.onClick.RemoveListener(Toggle);
    }

    private void Start()
    {
        isOpen = true;
        currentSidebarX = sidebarOpenX;
        currentLeft = leftOpen;
        Apply();
    }

    private void Update()
    {
        float targetSidebarX = isOpen ? sidebarOpenX : sidebarClosedX;
        float targetLeft = isOpen ? leftOpen : leftClosed;

        if (Mathf.Approximately(currentSidebarX, targetSidebarX) && Mathf.Approximately(currentLeft, targetLeft))
            return;

        if (speed <= 0f)
        {
            currentSidebarX = targetSidebarX;
            currentLeft = targetLeft;
        }
        else
        {
            float t = speed * Time.unscaledDeltaTime;
            currentSidebarX = Mathf.Lerp(currentSidebarX, targetSidebarX, t);
            currentLeft = Mathf.Lerp(currentLeft, targetLeft, t);

            if (Mathf.Abs(currentSidebarX - targetSidebarX) < 0.01f) currentSidebarX = targetSidebarX;
            if (Mathf.Abs(currentLeft - targetLeft) < 0.01f) currentLeft = targetLeft;
        }

        Apply();
    }

    public void Toggle()
    {
        isOpen = !isOpen;
    }

    [ContextMenu("Toggle Open")]
    private void ToggleFromInspector()
    {
        if (Application.isPlaying)
        {
            Toggle();
            return;
        }

#if UNITY_EDITOR
        Undo.RecordObject(this, "Toggle SideBar");
        if (sidebarTarget != null) Undo.RecordObject(sidebarTarget, "Toggle SideBar");
        if (leftTarget != null) Undo.RecordObject(leftTarget, "Toggle SideBar");
#endif

        isOpen = !isOpen;
        currentSidebarX = isOpen ? sidebarOpenX : sidebarClosedX;
        currentLeft = isOpen ? leftOpen : leftClosed;
        Apply();

#if UNITY_EDITOR
        EditorUtility.SetDirty(this);
        if (sidebarTarget != null) EditorUtility.SetDirty(sidebarTarget);
        if (leftTarget != null) EditorUtility.SetDirty(leftTarget);
#endif
    }

    private void Apply()
    {
        if (sidebarTarget != null)
        {
            Vector2 pos = sidebarTarget.anchoredPosition;
            pos.x = currentSidebarX;
            sidebarTarget.anchoredPosition = pos;
        }

        if (leftTarget != null)
        {
            Vector2 min = leftTarget.offsetMin;
            min.x = currentLeft;
            leftTarget.offsetMin = min;
        }
    }
}