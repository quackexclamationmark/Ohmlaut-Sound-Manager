using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xenia.ColorPicker;

public class ColorManager : MonoBehaviour
{
    [Serializable]
    private class ConfigData
    {
        public string currentHex;
    }

    public static ColorManager Instance { get; private set; }

    private static readonly HashSet<ColorManager> Registry = new HashSet<ColorManager>();
    private static Color currentColor;
    private static bool hasColor;
    private static bool initialized;

    public static event Action<Color> ThemeColorChanged;
    public static bool HasColor => hasColor;
    public static Color CurrentColor => currentColor;

    [SerializeField] private ColorPicker colorPicker;
    [SerializeField] private bool debugLogs;

    public const string DefaultHex = "#697C8F";

    private Image image;
    private TMP_Text text;
    private bool assigning;

    private static string ConfigPath =>
        Path.Combine(Directory.GetParent(Application.dataPath).FullName, "config.json");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Registry.Clear();
        hasColor = false;
        initialized = false;
        Instance = null;
    }

    private void Awake()
    {
        CacheComponents();

        if (colorPicker != null && Instance == null)
            Instance = this;
    }

    private void OnEnable()
    {
        Registry.Add(this);

        if (hasColor)
            ApplyToSelf(currentColor);
    }

    private void Start()
    {
        if (colorPicker == null) return;

        RegisterAll();

        if (!initialized)
        {
            initialized = true;

            if (!ColorUtility.TryParseHtmlString(LoadHex(), out Color c))
                ColorUtility.TryParseHtmlString(DefaultHex, out c);

            ApplyRGB(c);
        }

        AssignToPicker(currentColor);

        colorPicker.ColorPreview.AddListener(OnPickerColor);
        colorPicker.ColorChanged.AddListener(OnPickerColor);
    }

    private void OnDestroy()
    {
        Registry.Remove(this);

        if (colorPicker != null)
        {
            colorPicker.ColorPreview.RemoveListener(OnPickerColor);
            colorPicker.ColorChanged.RemoveListener(OnPickerColor);
        }

        if (Instance == this)
            Instance = null;
    }

    private void OnApplicationQuit()
    {
        if (Instance == this)
            SaveNow();
    }

    public void SaveNow()
    {
        if (!hasColor) return;

        SaveHex("#" + ColorUtility.ToHtmlStringRGB(currentColor));
    }

    public void ResetToDefault()
    {
        if (!ColorUtility.TryParseHtmlString(DefaultHex, out Color c)) return;

        AssignToPicker(c);
        ApplyRGB(c);
    }

    public void ApplyColorOnly(Color color)
    {
        ApplyToSelf(color);
    }

    private static void RegisterAll()
    {
        ColorManager[] found = FindObjectsByType<ColorManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (ColorManager manager in found)
            Registry.Add(manager);
    }

    private void CacheComponents()
    {
        if (image == null) image = GetComponent<Image>();
        if (text == null) text = GetComponent<TMP_Text>();
    }

    private void AssignToPicker(Color c)
    {
        if (colorPicker == null) return;

        assigning = true;

        try
        {
            colorPicker.AssignColor(c);
        }
        finally
        {
            assigning = false;
        }
    }

    private void OnPickerColor(Color c)
    {
        if (assigning) return;

        ApplyRGB(c);
    }

    private void ApplyRGB(Color newColor)
    {
        if (debugLogs)
            Debug.Log("ApplyRGB : #" + ColorUtility.ToHtmlStringRGB(newColor));

        currentColor = newColor;
        hasColor = true;

        Registry.RemoveWhere(target => target == null);

        foreach (ColorManager target in Registry)
            target.ApplyToSelf(newColor);

        ThemeColorChanged?.Invoke(newColor);
    }

    private void ApplyToSelf(Color color)
    {
        if (image == null && text == null)
            CacheComponents();

        if (image != null)
        {
            color.a = image.color.a;
            image.color = color;
        }
        else if (text != null)
        {
            color.a = text.color.a;
            text.color = color;
        }
    }

    private string LoadHex()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                ConfigData data = JsonUtility.FromJson<ConfigData>(File.ReadAllText(ConfigPath));

                if (data != null && !string.IsNullOrEmpty(data.currentHex))
                    return data.currentHex;
            }
            else
            {
                SaveHex(DefaultHex);
            }
        }
        catch (Exception e)
        {
            if (debugLogs)
                Debug.LogWarning("Lecture de config.json impossible : " + e.Message);
        }

        return DefaultHex;
    }

    private void SaveHex(string hex)
    {
        try
        {
            ConfigData data = new ConfigData { currentHex = hex };
            File.WriteAllText(ConfigPath, JsonUtility.ToJson(data, true));
        }
        catch (Exception e)
        {
            if (debugLogs)
                Debug.LogWarning("Écriture de config.json impossible : " + e.Message);
        }
    }
}