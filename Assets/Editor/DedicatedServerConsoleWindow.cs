using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

public sealed class DedicatedServerConsoleWindow : EditorWindow
{
    private static readonly string[] LogFilters = { "全部", "连接与装备", "攻击", "错误" };
    [SerializeField] private int processId;
    [SerializeField] private long startTicks;
    [SerializeField] private string logPath;

    private readonly ServerLog log = new ServerLog();
    private Process server;
    private string message;
    private string displayLog = string.Empty;
    private int visibleLines;
    private int logFilter;
    private bool followLog = true;
    private Vector2 scroll;
    private GUIStyle logStyle;
    private double nextPoll;

    private static string Executable => Path.GetFullPath(
        Path.Combine(Application.dataPath, "..", DedicatedServerBuild.ExecutablePath));

    private void OnEnable()
    {
        log.SelectFile(logPath);
        RestoreProcess();
        if (server == null)
            DiscoverServer();
        EditorApplication.update += Poll;
    }

    private void OnDisable()
    {
        EditorApplication.update -= Poll;
        server?.Dispose();
        server = null;
    }

    private void OnGUI()
    {
        DrawStatus();
        EditorGUILayout.Space(6);
        EditorGUILayout.HelpBox("请运行项目根目录的 Start-JavaServer.bat，在 CMD 中管理联机服务。", MessageType.Info);

        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUI.DisabledScope(server == null))
                if (GUILayout.Button("停止旧 Unity 服务端")) StopServer();
        }
        if (!string.IsNullOrEmpty(message))
            EditorGUILayout.HelpBox(message, MessageType.Warning);

        EditorGUILayout.Space(6);
        DrawLog();
    }

    private void DrawStatus()
    {
        string status = server == null ? "已停止" : log.Endpoint == null ? "等待服务端就绪" : "运行中";
        EditorGUILayout.LabelField(status, EditorStyles.boldLabel);
        if (server != null)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"{log.Endpoint ?? "等待监听地址"}  ·  PID {processId}");
                using (new EditorGUI.DisabledScope(log.Endpoint == null))
                    if (GUILayout.Button("复制地址", GUILayout.Width(75))) EditorGUIUtility.systemCopyBuffer = log.Endpoint;
            }
        }
        if (log.Endpoint != null)
        {
            int connectedClients = server == null ? 0 : log.ConnectedClients.Count;
            EditorGUILayout.LabelField($"在线 {connectedClients}  ·  武器 {log.WeaponId}  ·  出招 {log.StartedAttacks}  ·  过期 {log.ExpiredAttacks}");
        }
    }

    private void DrawLog()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            int selected = GUILayout.Toolbar(logFilter, LogFilters);
            if (selected != logFilter)
            {
                logFilter = selected;
                UpdateLogView();
            }
            followLog = GUILayout.Toggle(followLog, "跟随最新", GUILayout.Width(76));
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(logPath) || !File.Exists(logPath)))
                if (GUILayout.Button("打开日志", GUILayout.Width(72))) EditorUtility.OpenWithDefaultApp(logPath);
        }
        if (!string.IsNullOrEmpty(logPath))
            EditorGUILayout.LabelField(Path.GetFileName(logPath), EditorStyles.miniLabel);

        if (logStyle == null)
            logStyle = new GUIStyle(EditorStyles.textArea) { wordWrap = false, fontSize = 11 };
        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));
        EditorGUILayout.SelectableLabel(displayLog, logStyle,
            GUILayout.Height(Mathf.Max(42f, visibleLines * (logStyle.lineHeight + 2f) + 8f)),
            GUILayout.MinWidth(logStyle.CalcSize(new GUIContent(displayLog)).x + 12f));
        EditorGUILayout.EndScrollView();
    }

    private void Poll()
    {
        double now = EditorApplication.timeSinceStartup;
        if (now < nextPoll)
            return;
        nextPoll = now + 0.4;

        if (server != null && server.HasExited)
        {
            int exitCode = server.ExitCode;
            ForgetProcess();
            if (exitCode != 0)
                message = $"服务端已退出，退出码 {exitCode}。";
            Repaint();
        }

        try
        {
            if (log.Refresh())
                UpdateLogView();
        }
        catch (IOException)
        {
            // A log can briefly be unavailable while the Unity player opens it.
        }
        catch (UnauthorizedAccessException error)
        {
            message = error.Message;
            Repaint();
        }
    }

    private void UpdateLogView()
    {
        displayLog = log.Format(logFilter, out visibleLines);
        if (followLog)
            scroll.y = visibleLines * 30f;
        Repaint();
    }

    private void RestoreProcess()
    {
        if (processId == 0)
            return;
        Process candidate = null;
        try
        {
            candidate = Process.GetProcessById(processId);
            if (IsProjectServer(candidate) && candidate.StartTime.ToUniversalTime().Ticks == startTicks)
            {
                server = candidate;
                candidate = null;
                return;
            }
        }
        catch (ArgumentException)
        {
        }
        catch (InvalidOperationException)
        {
        }
        catch (Win32Exception)
        {
        }
        finally
        {
            candidate?.Dispose();
        }
        ForgetProcess();
    }

    private void DiscoverServer()
    {
        var candidates = new List<(int id, DateTime start, string logFile)>();
        string directory = Path.GetDirectoryName(Executable);
        if (!Directory.Exists(directory))
            return;

        foreach (Process candidate in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Executable)))
        {
            using (candidate)
            {
                try
                {
                    if (!IsProjectServer(candidate))
                        continue;
                    DateTime started = candidate.StartTime;
                    string candidateLog = FindLog(directory, started);
                    if (candidateLog != null)
                        candidates.Add((candidate.Id, started, candidateLog));
                }
                catch (InvalidOperationException)
                {
                }
                catch (Win32Exception)
                {
                }
            }
        }

        if (candidates.Count == 0)
        {
            message = server == null ? "未找到通过本项目启动的服务端。" : null;
            return;
        }
        if (candidates.Count == 1)
        {
            var candidate = candidates[0];
            Attach(candidate.id, candidate.start, candidate.logFile);
            return;
        }

        var menu = new GenericMenu();
        foreach (var entry in candidates)
        {
            var candidate = entry;
            string name = $"PID {candidate.id}  {Path.GetFileName(candidate.logFile)}";
            menu.AddItem(new GUIContent(name), candidate.id == processId,
                () => Attach(candidate.id, candidate.start, candidate.logFile));
        }
        if (Event.current != null)
            menu.ShowAsContext();
        else
            message = "检测到多个服务端。点击「查找运行中的服务端」选择一个。";
    }

    private void Attach(int id, DateTime started, string file)
    {
        if (server != null && id == processId)
            return;
        ForgetProcess();
        processId = id;
        startTicks = started.ToUniversalTime().Ticks;
        RestoreProcess();
        if (server == null)
        {
            message = "选中的服务端已经退出。";
            return;
        }
        SelectLog(file);
        message = null;
    }

    private static bool IsProjectServer(Process candidate)
    {
        return !candidate.HasExited && string.Equals(candidate.MainModule?.FileName, Executable,
            StringComparison.OrdinalIgnoreCase);
    }

    private static string FindLog(string directory, DateTime started)
    {
        string nearest = null;
        double difference = 5;
        foreach (string file in Directory.EnumerateFiles(directory, "Server-*.log"))
        {
            string name = Path.GetFileNameWithoutExtension(file);
            int offset = name.IndexOf('-', "Server-".Length) + 1;
            if (offset <= 0 || !DateTime.TryParseExact(name.Substring(offset), "yyyyMMdd-HHmmssfff",
                CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTime timestamp))
                continue;
            if (File.GetLastWriteTimeUtc(file) < started.ToUniversalTime())
                continue;

            double distance = Math.Abs((started - timestamp).TotalSeconds);
            if (distance < difference)
            {
                difference = distance;
                nearest = file;
            }
        }
        return nearest;
    }

    private bool StopServer()
    {
        if (server == null)
            return true;
        try
        {
            if (IsProjectServer(server) && server.StartTime.ToUniversalTime().Ticks == startTicks)
            {
                server.Kill();
                if (!server.WaitForExit(1000))
                {
                    message = "服务端正在停止，请稍后刷新。";
                    return false;
                }
            }
            ForgetProcess();
            message = null;
            return true;
        }
        catch (InvalidOperationException)
        {
            ForgetProcess();
            return true;
        }
        catch (Win32Exception error)
        {
            message = $"停止失败。{error.Message}";
            return false;
        }
    }

    private void ForgetProcess()
    {
        server?.Dispose();
        server = null;
        processId = 0;
        startTicks = 0;
    }

    private void SelectLog(string path)
    {
        logPath = path;
        log.SelectFile(path);
        UpdateLogView();
        nextPoll = 0;
    }

    private sealed class ServerLog
    {
        private static readonly Regex Ready = new Regex(
            @"^\[DedicatedServer\] Listening on ([^:]+):(\d+) tickRate=\d+ testWeaponId=(\d+) traceAttacks=(True|False)",
            RegexOptions.CultureInvariant);
        private const string Join = "客户端连接, id=";
        private const string Leave = "客户端断开, id=";
        private readonly Queue<string> recent = new Queue<string>();
        private readonly StringBuilder pending = new StringBuilder();
        private readonly Decoder decoder = Encoding.UTF8.GetDecoder();
        private readonly byte[] bytes = new byte[64 * 1024];
        private readonly char[] chars = new char[64 * 1024 + 2];
        private long offset;
        private string path;

        internal HashSet<ulong> ConnectedClients { get; } = new HashSet<ulong>();
        internal string Address { get; private set; }
        internal int Port { get; private set; }
        internal string Endpoint => Address == null ? null : $"{Address}:{Port}";
        internal int WeaponId { get; private set; }
        internal bool TraceAttacks { get; private set; }
        internal int StartedAttacks { get; private set; }
        internal int ExpiredAttacks { get; private set; }

        internal void SelectFile(string file)
        {
            path = file;
            offset = 0;
            pending.Clear();
            decoder.Reset();
            recent.Clear();
            ConnectedClients.Clear();
            Address = null;
            StartedAttacks = 0;
            ExpiredAttacks = 0;
        }

        internal bool Refresh()
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return false;

            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                bool truncated = stream.Length < offset;
                if (truncated)
                    SelectFile(path);
                stream.Position = offset;
                int bytesRead = stream.Read(bytes, 0, bytes.Length);
                if (bytesRead == 0)
                    return truncated;

                offset = stream.Position;
                int count = decoder.GetChars(bytes, 0, bytesRead, chars, 0);
                for (int i = 0; i < count; i++)
                {
                    char character = chars[i];
                    if (character == '\n')
                    {
                        Record(pending.ToString().TrimEnd('\r'));
                        pending.Clear();
                    }
                    else if (pending.Length < 8192)
                        pending.Append(character);
                }
            }
            return true;
        }

        private void Record(string line)
        {
            recent.Enqueue(line);
            if (recent.Count > 500)
                recent.Dequeue();

            Match ready = Ready.Match(line);
            if (ready.Success)
            {
                Address = ready.Groups[1].Value;
                Port = int.Parse(ready.Groups[2].Value, CultureInfo.InvariantCulture);
                WeaponId = int.Parse(ready.Groups[3].Value, CultureInfo.InvariantCulture);
                TraceAttacks = ready.Groups[4].Value == "True";
            }
            else if (line.StartsWith(Join, StringComparison.Ordinal) && ulong.TryParse(line.Substring(Join.Length), out ulong joined))
                ConnectedClients.Add(joined);
            else if (line.StartsWith(Leave, StringComparison.Ordinal) && ulong.TryParse(line.Substring(Leave.Length), out ulong left))
                ConnectedClients.Remove(left);
            else if (line.StartsWith("[AttackInput]", StringComparison.Ordinal))
            {
                if (line.Contains(" started=True "))
                    StartedAttacks++;
                if (line.Contains(" dropped=expired"))
                    ExpiredAttacks++;
            }
        }

        internal string Format(int filter, out int lines)
        {
            var result = new StringBuilder();
            lines = 0;
            foreach (string line in recent)
            {
                bool include = filter == 0
                    || (filter == 1 && (line.StartsWith(Join, StringComparison.Ordinal)
                        || line.StartsWith(Leave, StringComparison.Ordinal) || line.StartsWith("[DedicatedServer]", StringComparison.Ordinal)))
                    || (filter == 2 && line.StartsWith("[AttackInput]", StringComparison.Ordinal))
                    || (filter == 3 && (line.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0
                        || line.IndexOf("exception", StringComparison.OrdinalIgnoreCase) >= 0));
                if (!include)
                    continue;
                result.AppendLine(line);
                lines++;
            }
            return lines > 0 ? result.ToString() : "暂无匹配的日志。";
        }
    }
}
