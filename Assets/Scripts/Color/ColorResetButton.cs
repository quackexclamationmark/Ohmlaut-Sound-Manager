using UnityEngine;
using UnityEngine.UI;

public class ColorResetButton : MonoBehaviour
{
    [SerializeField] private Button resetButton;
    [SerializeField] private Graphic label;

    [Header("Couleurs du texte")]
    [SerializeField] private Color lightTextColor = Color.white;
    [SerializeField] private Color darkTextColor = new Color(0.1f, 0.1f, 0.1f, 1f);

    [Header("Seuil")]
    [Tooltip("Distance au blanc en dessous de laquelle le texte passe en sombre. Plus c'est grand, plus il bascule tôt.")]
    [SerializeField] private float nearWhiteDistance = 0.45f;

    [Header("Transition")]
    [SerializeField] private float fadeSpeed = 12f;

    private Color targetTextColor;
    private bool hasTarget;

    // THE PART OF THE SCRIPT THAT CHANGES THE COLOR OF THE TEXT BASED ON THE SELECTED COLOR WAS WRITTEN BY AN AI

    private void OnEnable()
    {
        if (resetButton == null) return;

        resetButton.transition = Selectable.Transition.ColorTint;
        resetButton.onClick.AddListener(OnResetClicked);

        ColorManager.ThemeColorChanged += OnThemeColorChanged;

        if (ColorManager.HasColor)
            OnThemeColorChanged(ColorManager.CurrentColor);
    }

    private void OnDisable()
    {
        ColorManager.ThemeColorChanged -= OnThemeColorChanged;

        if (resetButton != null)
            resetButton.onClick.RemoveListener(OnResetClicked);
    }

    private void Update()
    {
        if (label == null || !hasTarget) return;

        label.color = Color.Lerp(label.color, targetTextColor, fadeSpeed * Time.unscaledDeltaTime);
    }

    private void OnResetClicked()
    {
        if (ColorManager.Instance != null)
            ColorManager.Instance.ResetToDefault();
    }

    private void OnThemeColorChanged(Color selected)
    {
        SetHighlight(selected);
        ChooseTextColor(selected);
    }

    private void SetHighlight(Color color)
    {
        if (resetButton == null) return;

        ColorBlock block = resetButton.colors;

        color.a = block.highlightedColor.a;
        block.highlightedColor = color;

        resetButton.colors = block;
    }

    private void ChooseTextColor(Color selected)
    {
        if (label == null) return;

        float distanceToWhite = Vector3.Distance(
            new Vector3(selected.r, selected.g, selected.b),
            Vector3.one);

        bool nearWhite = distanceToWhite < nearWhiteDistance;

        targetTextColor = nearWhite ? darkTextColor : lightTextColor;
        targetTextColor.a = label.color.a;

        if (!hasTarget)
            label.color = targetTextColor;

        hasTarget = true;
    }
}