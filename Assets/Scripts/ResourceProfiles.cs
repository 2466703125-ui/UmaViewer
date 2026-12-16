using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// The region enum controls the client format, not the local catalogue.
// Both local clients use Region.Jp. Each database has its own read-only dat root.
internal static class ResourceProfiles
{
    [Serializable] sealed class Source
    {
        public string database = "";
        public string assets = "";

        public bool Available => File.Exists(Path.Combine(database, "meta")) &&
            File.Exists(Path.Combine(database, "master", "master.mdb")) && Directory.Exists(assets);

        public void Resolve(string root)
        {
            database = Path.GetFullPath(Path.Combine(root, database));
            assets = Path.GetFullPath(Path.Combine(root, assets));
        }
    }
    [Serializable] sealed class Sources
    {
        public Source tw = new Source();
        public Source jp = new Source();
    }

    static Sources profiles;
    static string profilesFile;
    public static string AssetRoot => Get(Selected).assets;

    internal static void SetAssetRoot(string path)
    {
        var ui = UmaViewerUI.Instance;
        if (!string.Equals(Path.GetFileName(path), "dat", StringComparison.OrdinalIgnoreCase) &&
            Directory.Exists(Path.Combine(path, "dat"))) path = Path.Combine(path, "dat");
        foreach (var name in new[]{"shader", "livesettings"})
        {
            if (!UmaViewerMain.Instance.AbList.TryGetValue(name, out var entry) ||
                !File.Exists(Path.Combine(path, entry.Url.Substring(0, 2), entry.Url)))
            {
                ui.ShowMessage("该目录与当前服的数据库不匹配，请选择对应的 dat 文件夹。", UIMessageType.Error);
                return;
            }
        }
        // Keep the other server and the relative database paths exactly as configured.
        try
        {
            var saved = JsonUtility.FromJson<Sources>(File.ReadAllText(profilesFile));
            (Selected == 1 ? saved.jp : saved.tw).assets = path;
            var temp = profilesFile + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(saved, true));
            File.Replace(temp, profilesFile, null);
            Get(Selected).assets = path;
            Config.Instance.LocalAssetRoot = path;
            ui.ShowMessage("已更新当前服的资源目录，已加载的内容保持不变。", UIMessageType.Success);
        }
        catch (Exception ex)
        {
            ui.ShowMessage("保存资源目录失败，" + ex.Message, UIMessageType.Error);
        }
    }
    static bool initialized;
    static bool changing;
    public static bool Enabled => profiles != null;
    public static int Selected { get; private set; }
    static Source Get(int value) => value == 1 ? profiles.jp : profiles.tw;
    static string startupWarning;

    public static void Initialize(Config cfg)
    {
        if (!initialized)
        {
            initialized = true;
            var dir = Path.GetDirectoryName(Config.configPath);
            var file = profilesFile = Path.Combine(dir, "ResourceProfiles.json");
            if (!File.Exists(file)) return;
            try
            {
                var data = JsonUtility.FromJson<Sources>(File.ReadAllText(file));
                data.tw.Resolve(dir);
                data.jp.Resolve(dir);
                var args = Environment.GetCommandLineArgs();
                var index = Array.IndexOf(args, "-resource-server");
                string requested = index >= 0 && index+1 < args.Length ? args[index+1] : cfg.ResourceServer;
                Selected = string.Equals(requested, "jp", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
                profiles = data;
                if (!Get(Selected).Available && Get(1-Selected).Available)
                {
                    Selected = 1-Selected;
                    startupWarning = "所选资源目录不可用，已切换至" + (Selected == 1 ? "日服" : "台服");
                }
            }
            catch (Exception ex)
            {
                profiles = null;
                startupWarning = "资源配置读取失败，" + ex.Message;
            }
        }
        if (Enabled) Apply(cfg, Selected);
    }

    internal static void Ready()
    {
        changing = false;
        if (!string.IsNullOrEmpty(startupWarning))
        {
            UmaViewerUI.Instance.ShowMessage(startupWarning, UIMessageType.Warning);
            startupWarning = null;
        }
    }

    static void Apply(Config cfg, int value)
    {
        cfg.ResourceServer = value == 1 ? "jp" : "tw";
        cfg.MainPath = Get(value).database;
        cfg.LocalAssetRoot = Get(value).assets;
        cfg.DownloadMissingResources = false;
        cfg.RegionDetectionPassed = true;
        cfg.WorkMode = WorkMode.Default;
        cfg.Region = Region.Jp;
    }

    public static IEnumerator Switch(int value, TMP_Dropdown dropdown)
    {
        var ui = UmaViewerUI.Instance;
        var progress = UmaSceneController.instance;
        if (changing || value == Selected) yield break;
        if (ui.LiveTime || UmaAssetManager.LoadCoroutine != null || progress.LoadingProgressPanel.activeInHierarchy)
        {
            ui.ShowMessage("请等待当前资源加载完成再切换。", UIMessageType.Warning);
            yield break;
        }
        if (!Get(value).Available)
        {
            ui.ShowMessage("资源目录不可用，已保留当前服务器。请检查 ResourceProfiles.json 中的数据库和 dat 路径。", UIMessageType.Error);
            yield break;
        }
        changing = true;
        dropdown.interactable = false;
        progress.LoadingProgressChange(0, 1, value == 1 ? "Loading JP..." : "Loading TW...");
        yield return null;
        var cfg = Config.Instance;
        UmaDatabaseController next = null;
        try
        {
            // Validate the next catalogue before releasing the currently working one.
            Apply(cfg, value);
            next = new UmaDatabaseController();
            if (next.MetaEntries == null || next.CharaData == null || next.LiveData == null ||
                next.JukeboxMusicData == null || next.CharaData.Count == 0)
                throw new InvalidDataException("数据库读取失败");
            foreach (var name in new[]{"shader", "livesettings"})
                if (!next.MetaEntries.TryGetValue(name, out var entry) || !File.Exists(entry.ReadPath))
                    throw new FileNotFoundException("缺少资源 " + name);
            cfg.UpdateConfig(false);
        }
        catch (Exception ex)
        {
            Apply(cfg, Selected);
            if (next?.JukeboxMusicData != null) next.CloseAllConnection();
            dropdown.interactable = true;
            changing = false;
            progress.LoadingProgressChange(-1, -1);
            ui.ShowMessage("切换失败，已保留当前服务器。" + ex.Message, UIMessageType.Error);
            yield break;
        }
        Selected = value;
        ui.StopAudio();
        var jukebox = UnityEngine.Object.FindObjectOfType<Gallop.HomeJukeboxController>();
        if (jukebox) UnityEngine.Object.Destroy(jukebox.gameObject);
        UmaViewerMain.Instance.GetComponent<CourseScene>()?.ExitCourse();
        UmaAssetManager.instance.ReleaseProfile();
        UmaDatabaseController.ReplaceDatabase(next);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
