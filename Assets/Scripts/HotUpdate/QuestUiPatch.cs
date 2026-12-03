using System;
using System.Collections;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public sealed class QuestUiPatch : MonoBehaviour
{
    public const int ApiVersion = 1;
    public const string Platform = "windows-x64";
    public const string AssetName = "quest-ui.lua.bytes";
    public const string ManifestName = "quest-ui.json";
    public const int MaxBundleSize = 2 * 1024 * 1024;
    private const int MaxManifestSize = 4096;

    [Serializable]
    public sealed class Manifest
    {
        public int apiVersion;
        public string platform;
        public string sha256;
        public int size;

        public bool IsCompatible => apiVersion == ApiVersion && platform == Platform &&
            size > 0 && size <= MaxBundleSize && IsHash(sha256);

        public string BundleName => $"quest-ui-{sha256}.bundle";
    }

    private static QuestUiPatch instance;
    private QuestUiLua builtin;
    private QuestUiLua patch;
    private string activeHash;
    private string cachePath;

    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void StartClient()
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        string[] args = Environment.GetCommandLineArgs();
        if (DedicatedServerOptions.ShouldStart(args))
            return;

        var host = new GameObject(nameof(QuestUiPatch));
        DontDestroyOnLoad(host);
        instance = host.AddComponent<QuestUiPatch>();
        instance.Initialize(args);
#endif
    }

    private void Initialize(string[] args)
    {
        var defaultScript = Resources.Load<TextAsset>("HotUpdate/QuestUiDefault");
        try
        {
            if (defaultScript != null)
                builtin = new QuestUiLua(defaultScript.text);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[HotUpdate] 内置任务脚本加载失败。{exception.Message}");
        }

        int flag = Array.IndexOf(args, "-hot-update-manifest");
        string address = flag >= 0 && flag + 1 < args.Length
            ? args[flag + 1]
            : Resources.Load<TextAsset>("HotUpdate/ManifestUrl")?.text.Trim();
        if (string.IsNullOrEmpty(address))
            return;

        if (!Uri.TryCreate(address, UriKind.Absolute, out Uri manifestUrl) ||
            (manifestUrl.Scheme != Uri.UriSchemeHttps && !(flag >= 0 && manifestUrl.IsFile && manifestUrl.IsLoopback)) ||
            !string.IsNullOrEmpty(manifestUrl.UserInfo))
        {
            Debug.LogWarning("[HotUpdate] 补丁清单地址需要 HTTPS。本机文件地址可通过启动参数测试。");
            return;
        }

        string channel = Hash(Encoding.UTF8.GetBytes($"{Platform}/{ApiVersion}/{manifestUrl.AbsoluteUri}"));
        cachePath = Path.Combine(Application.persistentDataPath, "HotUpdate", channel + ".cache");
        LoadCache();
        StartCoroutine(CheckForUpdate(manifestUrl));
    }

    public static bool TryGetPriority(int questId, QuestStatus? status, out int priority)
    {
        priority = 0;
        QuestUiLua rules = instance?.patch ?? instance?.builtin;
        if (rules == null)
            return false;

        try
        {
            priority = rules.GetPriority(questId, status);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[HotUpdate] 任务排序脚本执行失败，恢复默认排序。{exception.Message}");
            if (instance.patch != null)
            {
                instance.patch.Dispose();
                instance.patch = null;
                instance.activeHash = null;
                instance.DeleteCache();
            }
            else
            {
                instance.builtin.Dispose();
                instance.builtin = null;
            }

            return false;
        }
    }

    private IEnumerator CheckForUpdate(Uri manifestUrl)
    {
        byte[] manifestBytes = null;
        yield return Download(manifestUrl, MaxManifestSize, bytes => manifestBytes = bytes);
        if (manifestBytes == null)
            yield break;

        Manifest manifest = ParseManifest(manifestBytes);
        if (manifest == null || !manifest.IsCompatible)
        {
            Debug.LogWarning("[HotUpdate] 忽略无效或不兼容的任务补丁清单。");
            yield break;
        }

        if (activeHash == manifest.sha256)
            yield break;

        byte[] bundleBytes = null;
        yield return Download(new Uri(manifestUrl, manifest.BundleName), manifest.size, bytes => bundleBytes = bytes);
        if (bundleBytes == null)
            yield break;

        if (bundleBytes.Length != manifest.size || Hash(bundleBytes) != manifest.sha256)
        {
            Debug.LogWarning("[HotUpdate] 任务补丁的大小或 SHA-256 校验失败。");
            yield break;
        }

        if (Activate(bundleBytes, manifest.sha256))
        {
            SaveCache(bundleBytes, manifest.sha256);
            Changed?.Invoke();
        }
    }

    private static Manifest ParseManifest(byte[] bytes)
    {
        try
        {
            return JsonUtility.FromJson<Manifest>(Encoding.UTF8.GetString(bytes));
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static IEnumerator Download(Uri url, int maxSize, Action<byte[]> complete)
    {
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 5;
            request.redirectLimit = 0;
            if (maxSize == MaxManifestSize && url.Scheme == Uri.UriSchemeHttps)
                request.SetRequestHeader("Cache-Control", "no-cache");
            var download = request.SendWebRequest();
            while (!download.isDone && request.downloadedBytes <= (ulong)maxSize)
                yield return null;

            if (request.downloadedBytes > (ulong)maxSize)
            {
                request.Abort();
                Debug.LogWarning("[HotUpdate] 补丁文件超过大小限制。");
                yield break;
            }

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[HotUpdate] 补丁文件读取失败。{request.error}");
                yield break;
            }

            complete(request.downloadHandler.data);
        }
    }

    private bool Activate(byte[] bundleBytes, string hash)
    {
        AssetBundle bundle = null;
        QuestUiLua candidate;
        try
        {
            bundle = AssetBundle.LoadFromMemory(bundleBytes);
            var script = bundle != null ? bundle.LoadAsset<TextAsset>(AssetName) : null;
            if (script == null)
                throw new InvalidDataException("AssetBundle 缺少任务排序脚本。");

            candidate = new QuestUiLua(script.text);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[HotUpdate] 任务补丁加载失败，继续使用当前排序。{exception.Message}");
            return false;
        }
        finally
        {
            if (bundle != null)
                bundle.Unload(true);
        }

        patch?.Dispose();
        patch = candidate;
        activeHash = hash;
        Debug.Log($"[HotUpdate] 已启用任务补丁 {hash.Substring(0, 12)}。");
        return true;
    }

    private void LoadCache()
    {
        if (!File.Exists(cachePath))
            return;

        try
        {
            using (var file = File.OpenRead(cachePath))
            using (var reader = new BinaryReader(file))
            {
                if (file.Length > MaxBundleSize + 64 || file.Length <= 64)
                    throw new InvalidDataException("缓存大小无效。");

                string hash = Encoding.ASCII.GetString(reader.ReadBytes(64));
                byte[] bytes = reader.ReadBytes((int)file.Length - 64);
                if (Hash(bytes) == hash && Activate(bytes, hash))
                    return;
            }
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            Debug.LogWarning($"[HotUpdate] 任务补丁缓存读取失败。{exception.Message}");
        }

        DeleteCache();
    }

    private void SaveCache(byte[] bytes, string hash)
    {
        string tempPath = cachePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(cachePath));
            using (var file = File.Create(tempPath))
            {
                byte[] header = Encoding.ASCII.GetBytes(hash);
                file.Write(header, 0, header.Length);
                file.Write(bytes, 0, bytes.Length);
                file.Flush(true);
            }

            if (File.Exists(cachePath))
                File.Replace(tempPath, cachePath, null);
            else
                File.Move(tempPath, cachePath);
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            Debug.LogWarning($"[HotUpdate] 任务补丁缓存写入失败。{exception.Message}");
        }
        finally
        {
            TryDelete(tempPath);
        }
    }

    private void DeleteCache() => TryDelete(cachePath);

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            Debug.LogWarning($"[HotUpdate] 任务补丁缓存清理失败。{exception.Message}");
        }
    }

    public static string Hash(byte[] data)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", string.Empty).ToLowerInvariant();
    }

    private static bool IsHash(string value)
    {
        if (value == null || value.Length != 64)
            return false;

        foreach (char digit in value)
        {
            if ((digit < '0' || digit > '9') && (digit < 'a' || digit > 'f'))
                return false;
        }

        return true;
    }

    private void OnDestroy()
    {
        patch?.Dispose();
        builtin?.Dispose();
        if (instance == this)
            instance = null;
    }
}
