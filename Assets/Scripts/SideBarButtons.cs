using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class SideBarButtons : MonoBehaviour
{
    [Serializable]
    private class Entry
    {
        public string name;
        public Button button;
        public GameObject panel;
        public float indicatorY;
        public bool hideColorPicker;
        [NonSerialized] public RectScaleOnHover hover;
    }

    [SerializeField] private List<Entry> entries = new List<Entry>();

    [Header("Color Picker")]
    [SerializeField] private GameObject colorPicker;

    [Header("Indicateur")]
    [SerializeField] private RectTransform indicator;
    [Tooltip("0 = changement instantané")]
    [SerializeField] private float speed = 12f;

    [Header("Démarrage")]
    [SerializeField] private int startIndex;

    private UnityAction[] actions;
    private CanvasGroup pickerGroup;
    private int activeIndex = -1;
    private float targetY;

    public int ActiveIndex => activeIndex;

    private void Reset()
    {
        entries = new List<Entry>
        {
            new Entry { name = "Menu", indicatorY = 240f },
            new Entry { name = "Headphones", indicatorY = 185f },
            new Entry { name = "Microphone", indicatorY = 130f },
            new Entry { name = "Setup", indicatorY = -120f },
            new Entry { name = "Settings", indicatorY = -175f },
            new Entry { name = "About", indicatorY = -230f }
        };
    }

    private void Awake()
    {
        foreach (Entry entry in entries)
        {
            if (entry.button != null)
                entry.hover = entry.button.GetComponentInChildren<RectScaleOnHover>(true);
        }

        if (colorPicker != null)
        {
            if (!colorPicker.activeSelf)
                colorPicker.SetActive(true);

            pickerGroup = colorPicker.GetComponent<CanvasGroup>();

            if (pickerGroup == null)
                pickerGroup = colorPicker.AddComponent<CanvasGroup>();
        }
    }

    private void OnEnable()
    {
        actions = new UnityAction[entries.Count];

        for (int i = 0; i < entries.Count; i++)
        {
            int index = i;
            actions[i] = () => Select(index);

            if (entries[i].button != null)
                entries[i].button.onClick.AddListener(actions[i]);
        }
    }

    private void OnDisable()
    {
        if (actions == null) return;

        for (int i = 0; i < entries.Count && i < actions.Length; i++)
        {
            if (entries[i].button != null)
                entries[i].button.onClick.RemoveListener(actions[i]);
        }

        actions = null;
    }

    private void Start()
    {
        if (entries.Count == 0) return;

        Select(Mathf.Clamp(startIndex, 0, entries.Count - 1));

        if (indicator != null)
        {
            Vector2 pos = indicator.anchoredPosition;
            pos.y = targetY;
            indicator.anchoredPosition = pos;
        }
    }

    private void Update()
    {
        if (indicator == null) return;

        Vector2 pos = indicator.anchoredPosition;

        if (Mathf.Approximately(pos.y, targetY)) return;

        if (speed <= 0f)
        {
            pos.y = targetY;
        }
        else
        {
            pos.y = Mathf.Lerp(pos.y, targetY, speed * Time.unscaledDeltaTime);

            if (Mathf.Abs(pos.y - targetY) < 0.01f)
                pos.y = targetY;
        }

        indicator.anchoredPosition = pos;
    }

    public void Select(int index)
    {
        if (index < 0 || index >= entries.Count || index == activeIndex) return;

        activeIndex = index;
        targetY = entries[index].indicatorY;

        for (int i = 0; i < entries.Count; i++)
        {
            Entry entry = entries[i];
            bool active = i == index;

            if (entry.panel != null)
                entry.panel.SetActive(active);

            if (entry.hover != null)
                entry.hover.SetLocked(active);
        }

        SetPickerVisible(!entries[index].hideColorPicker);
    }

    private void SetPickerVisible(bool visible)
    {
        if (pickerGroup == null) return;

        pickerGroup.alpha = visible ? 1f : 0f;
        pickerGroup.interactable = visible;
        pickerGroup.blocksRaycasts = visible;
    }
}