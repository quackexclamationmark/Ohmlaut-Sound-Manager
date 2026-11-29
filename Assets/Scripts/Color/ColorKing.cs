using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public class ColorKing : MonoBehaviour
{
    [SerializeField] private bool includeInactive = true;
    [SerializeField] private bool debugLogs;

    [ContextMenu("Apply Color")]
    private void ApplyColor()
    {
#if UNITY_EDITOR
        if (Application.isPlaying)
        {
            Debug.LogWarning("ColorKing : utilisable uniquement en edit mode.");
            return;
        }

        if (!ColorUtility.TryParseHtmlString(ColorManager.DefaultHex, out Color color))
        {
            Debug.LogWarning("ColorKing : couleur invalide (" + ColorManager.DefaultHex + ").");
            return;
        }

        FindObjectsInactive inactive = includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude;
        ColorManager[] managers = FindObjectsByType<ColorManager>(inactive, FindObjectsSortMode.None);

        int count = 0;

        foreach (ColorManager manager in managers)
        {
            Image image = manager.GetComponent<Image>();

            if (image == null) continue;

            Undo.RecordObject(image, "Apply Color");

            Color applied = color;
            applied.a = image.color.a;
            image.color = applied;

            EditorUtility.SetDirty(image);
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);

            count++;
        }

        if (debugLogs)
            Debug.Log("ColorKing : " + ColorManager.DefaultHex + " appliquée à " + count + " élément(s).");
#endif
    }
}