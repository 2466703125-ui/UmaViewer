using System;
using System.Collections;
using System.Collections.Generic;
using Mono.Data.Sqlite;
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

        public bool Available => !string.IsNullOrWhiteSpace(database) &&
            File.Exists(Path.Combine(database, "meta")) && File.Exists(Path.Combine(database, "master", "master.mdb")) &&
            Directory.Exists(assets);

        public void Resolve(string root)
        {
            if (string.IsNullOrWhiteSpace(database)) return;
            database = Path.GetFullPath(Path.Combine(root, database));
            assets = string.IsNullOrWhiteSpace(assets) ? Path.Combine(database, "dat") :
                Path.GetFullPath(Path.Combine(root, assets));
        }
    }
    [Serializable] sealed class Sources
    {
        public Source tw = new Source();
        public Source jp = new Source();
        public Source At(int index) => index == 1 ? jp : tw;
        public void Set(int index, Source source)
        {
            if (index == 1) jp = source;
            else tw = source;
        }
    }

    static Sources profiles;
    static string profilesFile;
    internal static bool NeedsSetup => Enabled && Selected < 0;
    internal static bool Available(int index) => Enabled && index >= 0 && Get(index)?.Available == true;
    internal static string Folder(int index) => Enabled ? Get(index)?.database ?? "" : Config.Instance.MainPath;

    // Identify the catalogue from several stable names, independent of folder names and UI language.
    static int Detect(Source source)
    {
        var options = new SqliteConnectionStringBuilder {
            DataSource = Path.Combine(source.database, "master", "master.mdb"), ReadOnly = true, FailIfMissing = true };
        using (var db = new SqliteConnection(options.ConnectionString))
        using (var query = db.CreateCommand())
        {
            db.Open();
            query.CommandText = "SELECT text FROM text_data WHERE id = 6 AND [index] IN (1001,1002,1003)";
            int jp = 0, tw = 0;
            using (var rows = query.ExecuteReader())
                while (rows.Read())
                {
                    var name = rows.GetString(0);
                    if (name == "スペシャルウィーク" || name == "サイレンススズカ" || name == "トウカイテイオー") jp++;
                    if (name == "特別週" || name == "無聲鈴鹿" || name == "東海帝皇") tw++;
                }
            return jp >= 2 ? 1 : tw >= 2 ? 0 : -1;
        }
    }

    // Some JP installations have no Fuchu day prefab. Resolve the same named
    // local geometry from the user's configured TW catalogue without changing
    // active profile, character assets, settings or the primary asset index.
    internal static UmaDatabaseEntry TokyoGeometry(UmaDatabaseEntry original)
    {
        const string prefix = "3d/env/race/race10006/race10006_0000/pfb_env_race10006_";
        if (Selected != 1 || !Available(0) ||
            (original.Name != prefix + "0000_002" && original.Name != prefix + "0001_002"))
            return original;
        var source = Get(0);
        var options = new SqliteConnectionStringBuilder {
            DataSource = Path.Combine(source.database, "meta"), ReadOnly = true, FailIfMissing = true };
        using (var db = new SqliteConnection(options.ConnectionString))
        {
            db.Open();
            var matches = UmaDatabaseController.ReadMeta(db, original.Name);
            if (!matches.TryGetValue(original.Name, out var local) || local.Type != original.Type ||
                local.Url == null || !System.Text.RegularExpressions.Regex.IsMatch(local.Url, @"\A[A-Z0-9]{32}\z"))
                return original;
            string suffix = Path.Combine(local.Url.Substring(0, 2), local.Url);
            foreach (var root in new[] { source.assets, Path.Combine(source.database, "dat") })
            {
                string file = Path.Combine(root, suffix);
                if (!File.Exists(file)) continue;
                local.LocalCourseFile = file;
                Debug.Log("[TokyoLocal] using locally installed TW geometry with JP characters " + local.Name);
                return local;
            }
        }
        return original;
    }

    static Source Locate(string path)
    {
        var root = new DirectoryInfo(path);
        if (root.Name.Equals("dat", StringComparison.OrdinalIgnoreCase) ||
            root.Name.Equals("master", StringComparison.OrdinalIgnoreCase)) root = root.Parent ?? root;
        foreach (var sub in new[] { "", "Persistent", "umamusume_Data/Persistent" })
        {
            var dir = Path.Combine(root.FullName, sub);
            if (!File.Exists(Path.Combine(dir, "master", "master.mdb"))) continue;
            return new Source { database = Path.GetFullPath(dir), assets = Path.GetFullPath(Path.Combine(dir, "dat")) };
        }
        return null;
    }

    static void Save(int index, Source source)
    {
        // Do not persist another user's example paths or turn blank slots into the program directory.
        var data = new Sources { tw = profiles?.tw, jp = profiles?.jp };
        data.Set(index, source);
        var tmp = profilesFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
        File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
        if (File.Exists(profilesFile)) File.Replace(tmp, profilesFile, null);
        else File.Move(tmp, profilesFile);
        profiles = data;
        japaneseNames = null;
    }
    static bool initialized;
    static bool changing;
    public static bool Enabled => profiles != null;
    public static int Selected { get; private set; }
    static Source Get(int value) => profiles.At(value);
    static string startupWarning;

    // TW's own name column is Traditional Chinese. Read only the two JP name
    // tables on demand, without switching active profiles or keeping a DB open.
    static Dictionary<int,string>[] japaneseNames;
    static Dictionary<int,Dictionary<int,string>> offlineNames;
    internal static string JapaneseName(int id, bool mob, string fallback)
    {
        if (!Enabled || Selected != 0) return fallback;
        if (offlineNames == null)
            offlineNames = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<int,Dictionary<int,string>>>(
                Resources.Load<TextAsset>("Localization/names-ja").text);
        if (offlineNames[mob ? 59 : 6].TryGetValue(id, out var local)) fallback = local;
        if (string.IsNullOrWhiteSpace(profiles.jp?.database)) return fallback;
        if (japaneseNames == null)
        {
            japaneseNames = new[] { new Dictionary<int,string>(), new Dictionary<int,string>() };
            var file = Path.Combine(profiles.jp.database, "master", "master.mdb");
            if (!File.Exists(file)) return fallback;
            try
            {
                var options = new SqliteConnectionStringBuilder { DataSource = file, ReadOnly = true, FailIfMissing = true };
                using (var db = new SqliteConnection(options.ConnectionString))
                using (var query = db.CreateCommand())
                {
                    db.Open();
                    query.CommandText = "SELECT id, [index], text FROM text_data WHERE id IN (6,59) AND text <> ''";
                    using (var rows = query.ExecuteReader())
                        while (rows.Read())
                            japaneseNames[rows.GetInt32(0) == 6 ? 0 : 1][rows.GetInt32(1)] = rows.GetString(2);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("Japanese names unavailable. Using current names. " + e.Message);
            }
        }
        return japaneseNames[mob ? 1 : 0].TryGetValue(id, out var name) ? name : fallback;
    }

    public static void Initialize(Config cfg)
    {
        if (!initialized)
        {
            initialized = true;
            Selected = -1;
            var dir = Path.GetDirectoryName(Config.configPath);
            profilesFile = Path.Combine(dir, "ResourceProfiles.json");
            var data = new Sources();
            if (File.Exists(profilesFile))
            {
                try
                {
                    var saved = JsonUtility.FromJson<Sources>(File.ReadAllText(profilesFile));
                    for (int i = 0; i < 2; i++)
                    {
                        try
                        {
                            var source = saved?.At(i);
                            source?.Resolve(dir);
                            if (source?.Available != true) continue;
                            int detected = Detect(source);
                            if (detected >= 0) data.Set(detected, source);
                        }
                        catch (Exception e) { Debug.LogWarning("Invalid profile: " + e.Message); }
                    }
                }
                catch (Exception e) { startupWarning = UiLocale.Get("profileRead") + e.Message; }
            }
            else
            {
                if (cfg.Region != Region.Jp || cfg.WorkMode != WorkMode.Default) return;
                var legacy = new Source { database = cfg.MainPath, assets = cfg.LocalAssetRoot };
                try
                {
                    legacy.Resolve(dir);
                    if (legacy.Available)
                    {
                        int slot = Detect(legacy);
                        if (slot < 0) return; // retain the upstream global client workflow
                        data.Set(slot, legacy);
                    }
                }
                catch (Exception e) { Debug.LogWarning("Legacy path unavailable: " + e.Message); }
            }
            profiles = data;
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-resource-server");
            string requested = index >= 0 && index+1 < args.Length ? args[index+1] : cfg.ResourceServer;
            int preferred = string.Equals(requested, "jp", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            Selected = Available(preferred) ? preferred : Available(1-preferred) ? 1-preferred : -1;
        }
        if (Enabled && Selected >= 0) Apply(cfg, Selected, Get(Selected));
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

    static void Apply(Config cfg, int value, Source source)
    {
        cfg.ResourceServer = value == 1 ? "jp" : "tw";
        cfg.MainPath = source.database;
        cfg.LocalAssetRoot = source.assets;
        cfg.DownloadMissingResources = false;
        cfg.RegionDetectionPassed = true;
        cfg.WorkMode = WorkMode.Default;
        cfg.Region = Region.Jp;
    }

    public static IEnumerator Switch(int value, TMP_Dropdown dropdown)
    {
        if (value != Selected && Available(value)) yield return Load(value, dropdown, Get(value), false);
    }

    internal static IEnumerator Choose(int value, string path, TMP_Dropdown dropdown)
    {
        if (changing || string.IsNullOrWhiteSpace(path)) yield break;
        var ui = UmaViewerUI.Instance;
        Source source;
        try
        {
            source = Locate(path);
            if (source?.Available != true) throw new InvalidDataException(UiLocale.Get("data.invalid"));
            int detected = Detect(source);
            if (detected < 0) throw new InvalidDataException(UiLocale.Get("data.unknown"));
            if (detected != value)
                throw new InvalidDataException(UiLocale.Get(detected == 1 ? "data.foundJP" : "data.foundTW"));
        }
        catch (Exception e)
        {
            ui.ShowMessage(e.Message, UIMessageType.Error);
            yield break;
        }
        if (value == Selected && Get(value).database == source.database && Get(value).assets == source.assets && UmaViewerMain.Instance.AbList != null && File.Exists(profilesFile))
        {
            ui.ShowMessage(UiLocale.Get("profileOk"), UIMessageType.Success);
            yield break;
        }
        yield return Load(value, dropdown, source, true);
    }

    static IEnumerator Load(int value, TMP_Dropdown dropdown, Source source, bool save)
    {
        var ui = UmaViewerUI.Instance;
        var progress = UmaSceneController.instance;
        if (changing) yield break;
        if (ui.LiveTime || UmaAssetManager.LoadCoroutine != null || progress.LoadingProgressPanel.activeInHierarchy)
        {
            ui.ShowMessage(UiLocale.Get("profileWait"), UIMessageType.Warning);
            yield break;
        }
        if (source?.Available != true)
        {
            ui.ShowMessage(UiLocale.Get("data.invalid"), UIMessageType.Error);
            yield break;
        }
        changing = true;
        dropdown.interactable = false;
        progress.LoadingProgressChange(0, 1, value == 1 ? "Loading JP..." : "Loading TW...");
        yield return null;
        var cfg = Config.Instance;
        var snapshot = JsonUtility.ToJson(cfg);
        bool activate = NeedsSetup || !save || value == Selected || UmaViewerMain.Instance.AbList == null;
        UmaDatabaseController next = null;
        try
        {
            Apply(cfg, value, source);
            next = new UmaDatabaseController();
            if (next.MetaEntries == null || next.CharaData == null || next.LiveData == null ||
                next.JukeboxMusicData == null || next.CharaData.Count == 0)
                throw new InvalidDataException(UiLocale.Get("data.invalid"));
            foreach (var name in new[]{"shader", "livesettings"})
                if (!next.MetaEntries.TryGetValue(name, out var entry) || !File.Exists(entry.ReadPath))
                    throw new FileNotFoundException(UiLocale.Get("data.invalid") + " " + name);
            if (save) Save(value, source);
            if (activate)
            {
                try { cfg.UpdateConfig(false); }
                catch (IOException e) { Debug.LogWarning("Cannot save preferred region: " + e.Message); }
            }
        }
        catch (Exception ex)
        {
            JsonUtility.FromJsonOverwrite(snapshot, cfg);
            if (next?.JukeboxMusicData != null) next.CloseAllConnection();
            dropdown.interactable = Available(0) && Available(1);
            changing = false;
            progress.LoadingProgressChange(-1, -1);
            ui.ShowMessage(UiLocale.Get("msg.switch") + ex.Message, UIMessageType.Error);
            yield break;
        }
        if (!activate)
        {
            JsonUtility.FromJsonOverwrite(snapshot, cfg);
            next.CloseAllConnection();
            changing = false;
            progress.LoadingProgressChange(-1, -1);
            ui.OtherSettings.RefreshServers();
            UmaViewerMain.Instance.RefreshNames();
            ui.ShowMessage(UiLocale.Get("profileOk"), UIMessageType.Success);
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
