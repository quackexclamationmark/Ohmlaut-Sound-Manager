using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;

namespace Xenia.ColorPicker.Core.Parts.LowerPanel
{
    internal class HexadecimalInputField : MonoBehaviour, IColorChangeSubscriber, IInputValidator<string>
    {
        [SerializeField] ColorPicker colorPicker;

        private TMP_InputField inputField;
        private IEnumerator currentCoroutine = null;

        private void Awake()
        {
            inputField = GetComponent<TMP_InputField>();

            inputField.contentType = TMP_InputField.ContentType.Alphanumeric;
            inputField.characterLimit = 6;
            inputField.onValueChanged.AddListener(Validate);
            inputField.onEndEdit.AddListener(OnEndEdit);
            colorPicker.ColorChangedInternal += ColorChanged;
        }

        private void OnEnable()
        {
            RefreshText();
        }

        private void OnDisable()
        {
            currentCoroutine = null;
        }

        private void OnDestroy()
        {
            if (inputField != null)
            {
                inputField.onValueChanged.RemoveListener(Validate);
                inputField.onEndEdit.RemoveListener(OnEndEdit);
            }

            if (colorPicker != null)
                colorPicker.ColorChangedInternal -= ColorChanged;
        }

        public void Validate(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                SetTextOnLoseFocus();
                return;
            }

            string hex = Filter(input);

            if (hex != input)
                inputField.SetTextWithoutNotify(hex);

            if (hex.Length != 6)
                return;

            if (ColorUtility.TryParseHtmlString("#" + hex, out Color color))
                colorPicker.CurrentColorHSV = color;

            SetTextOnLoseFocus();
        }

        private void OnEndEdit(string input)
        {
            string hex = Filter(input);

            if (hex.Length == 3 && ColorUtility.TryParseHtmlString("#" + hex, out Color color))
                colorPicker.CurrentColorHSV = color;

            SetTextOnLoseFocus();
        }

        private static string Filter(string input)
        {
            StringBuilder builder = new StringBuilder(6);

            foreach (char ch in input)
            {
                char c = char.ToUpperInvariant(ch);

                if ((c >= '0' && c <= '9') || (c >= 'A' && c <= 'F'))
                    builder.Append(c);

                if (builder.Length == 6)
                    break;
            }

            return builder.ToString();
        }

        private void RefreshText()
        {
            if (inputField == null || colorPicker == null) return;

            inputField.SetTextWithoutNotify(ColorUtility.ToHtmlStringRGB(colorPicker.CurrentColor));
        }

        private void SetTextOnLoseFocus()
        {
            CancelCoroutine();

            if (!isActiveAndEnabled)
            {
                RefreshText();
                return;
            }

            currentCoroutine = SetText();
            StartCoroutine(currentCoroutine);
        }

        private IEnumerator SetText()
        {
            while (inputField.isFocused)
                yield return null;

            currentCoroutine = null;
            RefreshText();
        }

        private void CancelCoroutine()
        {
            if (currentCoroutine is not null)
            {
                StopCoroutine(currentCoroutine);
                currentCoroutine = null;
            }
        }

        public void ColorChanged(object sender, ColorChangedEventArgs e)
        {
            SetTextOnLoseFocus();
        }
    }
}