using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;

public class RemoteTextPopulator : MonoBehaviour
{
    [Header("Texte à remplir")]
    public TextMeshProUGUI targetText;

    [Header("URL du JSON distant (ex: raw.githubusercontent.com/...)")]
    public string remoteJsonUrl;

    [Header("Options")]
    public bool fetchOnStart = true;

    private bool loaded = false;
    private bool isLoading = false;

    [ContextMenu("Fetch And Populate")]
    public void FetchAndPopulate()
    {
        if (!isActiveAndEnabled)
        {
            Debug.LogWarning("[RemoteTextPopulator] Composant inactif.");
            return;
        }
        StartCoroutine(FetchAndPopulateCoroutine());
    }

    private void OnEnable()
    {
        if (fetchOnStart && !loaded && !isLoading)
            StartCoroutine(FetchAndPopulateCoroutine());
    }

    private void OnDisable()
    {
        isLoading = false;
    }

    private IEnumerator FetchAndPopulateCoroutine()
    {
        isLoading = true;

        if (targetText == null || string.IsNullOrWhiteSpace(remoteJsonUrl))
        {
            Debug.LogError("[RemoteTextPopulator] Assigne targetText et remoteJsonUrl.");
            isLoading = false;
            yield break;
        }

        string url = remoteJsonUrl.Trim();

        using (var req = UnityWebRequest.Get(url))
        {
            req.timeout = 10;
            yield return req.SendWebRequest();

#if UNITY_2020_1_OR_NEWER
            if (req.result != UnityWebRequest.Result.Success)
#else
            if (req.isNetworkError || req.isHttpError)
#endif
            {
                Debug.LogError($"[RemoteTextPopulator] Échec du téléchargement de '{url}': {req.error}");
                isLoading = false;
                yield break;
            }

            List<string> items;
            try
            {
                items = ParseJsonStringArray(req.downloadHandler.text);
            }
            catch (Exception e)
            {
                Debug.LogError($"[RemoteTextPopulator] Échec du parsing JSON: {e.Message}");
                isLoading = false;
                yield break;
            }

            targetText.text = string.Join("\n", items);
            loaded = true;
            isLoading = false;
        }
    }

    private List<string> ParseJsonStringArray(string json)
    {
        if (json == null) throw new ArgumentNullException(nameof(json));
        int i = 0;
        int n = json.Length;
        SkipWhitespace();
        if (i >= n || json[i] != '[') throw new FormatException("Le JSON doit commencer par '['.");
        i++;
        var list = new List<string>();
        while (true)
        {
            SkipWhitespace();
            if (i >= n) throw new FormatException("Fin inattendue du tableau JSON.");
            if (json[i] == ']')
            {
                i++;
                break;
            }

            if (json[i] == ',')
            {
                i++;
                SkipWhitespace();
                continue;
            }

            if (json[i] != '"') throw new FormatException($"Guillemet attendu à la position {i}.");
            i++;
            StringBuilder sb = new StringBuilder();
            while (i < n)
            {
                char c = json[i++];
                if (c == '\\')
                {
                    if (i >= n) throw new FormatException("Échappement invalide en fin de chaîne.");
                    char esc = json[i++];
                    switch (esc)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (i + 4 > n) throw new FormatException("Échappement \\u invalide.");
                            string hex = json.Substring(i, 4);
                            if (!int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out int codePoint))
                                throw new FormatException("Valeur \\uXXXX invalide.");
                            sb.Append((char)codePoint);
                            i += 4;
                            break;
                        default:
                            sb.Append(esc);
                            break;
                    }
                }
                else if (c == '"')
                {
                    break;
                }
                else
                {
                    sb.Append(c);
                }
            }

            list.Add(sb.ToString());
            SkipWhitespace();
            if (i < n && json[i] == ',') i++;
            SkipWhitespace();
        }

        return list;

        void SkipWhitespace()
        {
            while (i < n && char.IsWhiteSpace(json[i])) i++;
        }
    }
}