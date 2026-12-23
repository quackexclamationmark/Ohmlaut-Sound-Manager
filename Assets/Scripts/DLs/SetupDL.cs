using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

public class SetupDL : MonoBehaviour
{
    [Header("REMOTE CONFIG")]
    [Tooltip("URL raw du config.json")]
    public string remoteConfigUrl;

    [Header("CONFIRMATION PANEL")]
    public GameObject confirmationPanel;
    public TextMeshProUGUI confirmationMessage;
    public Button confirmButton;
    public Button cancelButton;

    [Header("INFO PANEL")]
    public GameObject infoPanel;
    public TextMeshProUGUI infoText;
    public Button infoOkButton;

    private const string EqualizerInstallerName = "EqualizerAPO-x64.exe";
    private const string KhsInstallerName = "Kilohearts Installer.exe";

    private Func<IEnumerator> pendingAction;
    private RemoteConfig remoteConfig;
    private bool isBusy;
    private bool lastDownloadSuccess;

    [Serializable]
    public class RemoteConfig
    {
        public string equalizerAPO;
        public string khs;
        public string preloaded;
    }

    void Start()
    {
        if (infoPanel != null)
            infoPanel.SetActive(false);

        if (confirmationPanel != null)
            confirmationPanel.SetActive(false);

        if (infoOkButton != null)
            infoOkButton.onClick.AddListener(CloseInfoPanel);

        if (confirmButton != null)
            confirmButton.onClick.AddListener(OnConfirm);

        if (cancelButton != null)
            cancelButton.onClick.AddListener(OnCancel);
    }

    public void InstallEqualizerAPO()
    {
        ShowConfirmation("Install Equalizer APO?",
            () => InstallerFlow("Equalizer APO Installer", c => c.equalizerAPO, EqualizerInstallerName));
    }

    public void InstallKHS()
    {
        ShowConfirmation("Install Kilohearts?",
            () => InstallerFlow("Kilohearts Installer", c => c.khs, KhsInstallerName));
    }

    public void InstallPreloaded()
    {
        ShowConfirmation("Install the preloaded files?", PreloadedFlow);
    }

    void ShowConfirmation(string message, Func<IEnumerator> action)
    {
        if (isBusy)
        {
            ShowInfo("Please wait, an installation is already running.");
            return;
        }

        pendingAction = action;
        confirmationMessage.text = message;
        confirmationPanel.SetActive(true);
    }

    void OnConfirm()
    {
        confirmationPanel.SetActive(false);

        Func<IEnumerator> action = pendingAction;
        pendingAction = null;

        if (action != null && !isBusy)
            StartCoroutine(RunExclusive(action()));
    }

    void OnCancel()
    {
        confirmationPanel.SetActive(false);
        pendingAction = null;
    }

    IEnumerator RunExclusive(IEnumerator flow)
    {
        isBusy = true;
        yield return flow;
        isBusy = false;
    }

    void ShowInfo(string message)
    {
        if (infoPanel == null || infoText == null)
            return;

        infoText.text = message;
        infoPanel.SetActive(true);
    }

    void CloseInfoPanel()
    {
        if (infoPanel != null)
            infoPanel.SetActive(false);
    }

    IEnumerator InstallerFlow(string label, Func<RemoteConfig, string> getUrl, string fileName)
    {
        ShowInfo("Preparing " + label + "...");
        yield return LoadRemoteConfig();

        string url = remoteConfig != null ? getUrl(remoteConfig) : null;

        if (string.IsNullOrEmpty(url))
        {
            ShowInfo("ERROR: " + label + " URL not found in remote config!");
            yield break;
        }

        string downloadsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

        if (!Directory.Exists(downloadsPath))
        {
            ShowInfo("Downloads folder not found.");
            yield break;
        }

        string installerPath = Path.Combine(downloadsPath, fileName);
        string tempPath = installerPath + ".part";

        ShowInfo("Downloading " + label + "...");
        yield return DownloadFile(url, tempPath);

        if (!lastDownloadSuccess)
        {
            DeleteFile(tempPath);
            ShowInfo("ERROR: " + label + " download failed!");
            yield break;
        }

        try
        {
            DeleteFile(installerPath);
            File.Move(tempPath, installerPath);
        }
        catch (Exception e)
        {
            Debug.LogError("Rename failed: " + e);
            ShowInfo("ERROR: Could not save " + fileName + "\n" + e.Message);
            yield break;
        }

        LaunchInstaller(installerPath, label);
    }

    void LaunchInstaller(string installerPath, string label)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = installerPath,
                WorkingDirectory = Path.GetDirectoryName(installerPath),
                UseShellExecute = true
            });
            ShowInfo(label + " launched!");
        }
        catch (System.ComponentModel.Win32Exception e) when (e.NativeErrorCode == 1223)
        {
            ShowInfo("Installation cancelled: administrator rights are required.");
        }
        catch (Exception e)
        {
            Debug.LogError("Launch error: " + e);
            ShowInfo("Error launching " + label + ".");
        }
    }

    IEnumerator PreloadedFlow()
    {
        string targetDir = Path.Combine(
            Environment.GetEnvironmentVariable("ProgramW6432") ??
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "EqualizerAPO");

        if (!Directory.Exists(targetDir))
        {
            ShowInfo("Equalizer APO not found.\nPlease install it first.");
            yield break;
        }

        ShowInfo("Preparing preloaded files...");
        yield return LoadRemoteConfig();

        if (remoteConfig == null || string.IsNullOrEmpty(remoteConfig.preloaded))
        {
            ShowInfo("ERROR: Preloaded URL not found in remote config!");
            yield break;
        }

        string zipPath = Path.Combine(Application.temporaryCachePath, "preloaded.zip");

        ShowInfo("Downloading preloaded files...");
        yield return DownloadFile(remoteConfig.preloaded, zipPath);

        if (!lastDownloadSuccess)
        {
            DeleteFile(zipPath);
            ShowInfo("ERROR: Preloaded download failed!");
            yield break;
        }

        string script =
            "$ErrorActionPreference='Stop'; " +
            "try { Expand-Archive -LiteralPath " + Quote(zipPath) +
            " -DestinationPath " + Quote(targetDir) + " -Force; exit 0 } " +
            "catch { exit 1 }";

        Process process = null;

        try
        {
            process = Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"" + script + "\"",
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden
            });
        }
        catch (Exception e)
        {
            Debug.LogError("Elevation failed: " + e);
        }

        if (process == null)
        {
            DeleteFile(zipPath);
            ShowInfo("Installation cancelled: administrator rights are required.");
            yield break;
        }

        ShowInfo("Installing preloaded files...");

        while (!process.HasExited)
            yield return null;

        bool success = process.ExitCode == 0;
        process.Dispose();
        DeleteFile(zipPath);

        ShowInfo(success
            ? "Preloaded files installed!"
            : "ERROR: Failed to extract the files.\nClose Equalizer APO and try again.");
    }

    static string Quote(string value)
    {
        return "'" + value.Replace("'", "''") + "'";
    }

    IEnumerator LoadRemoteConfig()
    {
        if (remoteConfig != null)
            yield break;

        using (UnityWebRequest request = UnityWebRequest.Get(remoteConfigUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Config load failed: " + request.error);
                yield break;
            }

            try
            {
                remoteConfig = JsonUtility.FromJson<RemoteConfig>(request.downloadHandler.text);
            }
            catch (Exception e)
            {
                Debug.LogError("Failed to parse config: " + e.Message);
            }
        }
    }

    IEnumerator DownloadFile(string url, string savePath)
    {
        lastDownloadSuccess = false;
        Debug.Log("Downloading " + url + " to " + savePath);

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.downloadHandler = new DownloadHandlerFile(savePath) { removeFileOnAbort = true };

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
                lastDownloadSuccess = true;
            else
                Debug.LogError("Download error: " + request.error + " (" + request.responseCode + ")");
        }
    }

    void DeleteFile(string path)
    {
        try
        {
            if (!File.Exists(path))
                return;

            File.SetAttributes(path, FileAttributes.Normal);
            File.Delete(path);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Could not delete " + path + ": " + e.Message);
        }
    }
}