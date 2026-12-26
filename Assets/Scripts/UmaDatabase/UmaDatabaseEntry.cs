using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Object = UnityEngine.Object;

public class UmaDatabaseEntry
{
    public UmaFileType Type;
    public string Name;
    public string Url;
    public string Checksum;
    public string Prerequisites;
    public long Key;
    private byte[] fKey;

    public bool IsEncrypted => Key != 0;

    [NonSerialized]
    public List<UmaDatabaseEntry> CachedPrerequisites = null;

    public byte[] FKey
    {
        get
        {
            if (fKey == null && IsEncrypted)
            {
                var baseKeys = Config.Instance.ABKey;
                int baseLen = baseKeys.Length;

                var keys = new byte[baseLen * 8];

                byte[] keyBytes = BitConverter.GetBytes(Key);
                if (!BitConverter.IsLittleEndian)
                {
                    Array.Reverse(keyBytes);
                }
                for (int i = 0; i < baseLen; ++i)
                {
                    byte b = baseKeys[i];
                    int baseOffset = i << 3; // i * 8
                    for (int j = 0; j < 8; ++j)
                    {
                        keys[baseOffset + j] = (byte)(b ^ keyBytes[j]);
                    }
                }

                fKey = keys;
            }
            return fKey;
        }
    }

    public string FilePath
    {
        get
        {
            string path = ReadPath;
            if (Config.Instance.DownloadMissingResources && !File.Exists(path))
                DownloadAsset(this);
            return path;
        }
    }

    // Downloads and temporary files always use Path, never the additional source.
    [NonSerialized] internal string LocalCourseFile;
    public string ReadPath
    {
        get
        {
            if (LocalCourseFile != null) return LocalCourseFile;
            string local = Path;
            string root = Config.Instance.LocalAssetRoot;
            if (string.IsNullOrWhiteSpace(root) || File.Exists(local) ||
                Url.Length != 32 || !Url.All(c => (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')))
                return local;
            string source = System.IO.Path.Combine(root, Url.Substring(0, 2), Url);
            return File.Exists(source) ? source : local;
        }
    }

    public string Path
    {
        get
        {
            return $"{Config.Instance.MainPath.Replace("\\", "/")}/dat/{Url.Substring(0, 2)}/{Url}";
        }
    }

    public bool IsAssetBundle
    {
        get
        {
            return string.IsNullOrEmpty(System.IO.Path.GetExtension(Name));
        }
    }

    public T Get<T>(bool withDependencies = true)
    {
        Object asset = UmaAssetManager.LoadAssetBundle(this, isRecursive: withDependencies)
            .LoadAllAssets().FirstOrDefault(a=>a.GetType() == typeof(T));
        return (T)System.Convert.ChangeType(asset, typeof(T));
    }

    public IEnumerable<T> GetAll<T>(bool withDependencies = true)
    {
        IEnumerable<Object> assets = UmaAssetManager.LoadAssetBundle(this, isRecursive: withDependencies)
            .LoadAllAssets().Where(a => a.GetType() == typeof(T));
        return assets.Select(asset => (T)System.Convert.ChangeType(asset, typeof(T)));
    }

    //TODO Make it async
    public static void DownloadAsset(UmaDatabaseEntry entry)
    {
        // 异常诊断与错误提示统一由 UmaErrorManager 进行处理与频控
        UmaViewerDownload.DownloadAssetSync(entry);
    }

}