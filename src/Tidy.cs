using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Management;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Automation;

[assembly:System.Reflection.AssemblyVersion("1.0.1")]
[assembly:System.Reflection.AssemblyInformationalVersion("1.0.1")]
[assembly:System.Reflection.AssemblyFileVersion("1.0.1")]
[assembly:System.Reflection.AssemblyProduct("FURU Terminal Tidy")]
partial class Tidy : ApplicationContext
{
    static readonly string Dir = AppDomain.CurrentDomain.BaseDirectory;
    static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static readonly string RunName = Managed ? "FuruTerminalTidy" : "FuruTerminalTidyPublic";
    static readonly string State = Path.Combine(Local, RunName);
    static readonly string LogFile = Path.Combine(State, "events.log");
    static string Name { get { return (Managed ? "FURU 黒い窓の整理 " : "FURU Terminal Tidy ") + Current.ToString(3); } }
    static readonly string Win = Environment.GetFolderPath(Environment.SpecialFolder.System);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool SetProp(IntPtr h, string key, IntPtr value);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr GetProp(IntPtr h, string key);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr RemoveProp(IntPtr h, string key);
    static readonly string TrayMarker = RunName + ".Owned.1";

    static readonly int Session = Process.GetCurrentProcess().SessionId;
    delegate bool EnumProc(IntPtr w, IntPtr l);
    [DllImport("user32.dll")]
    static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool ShowWindowAsync(IntPtr h, int mode);
    [DllImport("user32.dll")]
    static extern IntPtr GetAncestor(IntPtr h, int mode);
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClassName(IntPtr h, StringBuilder name, int size);
    [DllImport("kernel32.dll")]
    static extern bool AttachConsole(int pid);
    [DllImport("kernel32.dll")]
    static extern bool FreeConsole();
    [DllImport("kernel32.dll")]
    static extern IntPtr GetConsoleWindow();
    [DllImport("kernel32.dll")]
    static extern uint GetConsoleProcessList([Out] int[] ps, uint n);
    static string Class(IntPtr h)
    {
        StringBuilder b = new StringBuilder(128);
        GetClassName(h, b, b.Capacity);
        return b.ToString();
    }
    static int Owner(IntPtr h)
    {
        int p;
        GetWindowThreadProcessId(h, out p);
        return p;
    }
    static void Log(string action)
    {
        try
        {
            using (var gate = new Mutex(false, @"Local\FuruTidyPublicLog"))
            {
                try
                {
                    if (!gate.WaitOne(2000))
                        return;
                }
                catch (AbandonedMutexException)
                {
                }
                try
                {
                    if (File.Exists(LogFile) && new FileInfo(LogFile).Length > 512000)
                    {
                        File.Copy(LogFile, LogFile + ".1", true);
                        File.WriteAllText(LogFile, "");
                    }
                    File.AppendAllText(
                        LogFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + action + Environment.NewLine,
                        Encoding.UTF8);
                }
                finally
                {
                    gate.ReleaseMutex();
                }
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    static bool Eq(string a, string b)
    {
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
    static string Clean(string a)
    {
        return Regex.Replace(a ?? "", "[^A-Za-z0-9_. ()-]", "_").Substring(0, Math.Min(64, (a ?? "").Length));
    }
    class Proc
    {
        public int id, parent;
        public string exe, cmd, path;
        public long birth;
    }
    static Dictionary<int, Proc> Snapshot()
    {
        var m = new Dictionary<int, Proc>();
        using (var q = new ManagementObjectSearcher(
                   "SELECT ProcessId,ParentProcessId,Name,ExecutablePath,CommandLine,CreationDate FROM Win32_Process " +
                   "WHERE SessionId=" +
                   Session + (rules.Count > 0 ? " OR Name='svchost.exe'" : ""))) using (var rows = q.Get()) foreach (ManagementObject o in rows) using (o)
        {
            int id = Convert.ToInt32(o["ProcessId"]);
            string n = (string)o["Name"];
            string created = o["CreationDate"] as string;
            long stamp;
            if (created == null || created.Length < 14 || !long.TryParse(created.Substring(0, 14), out stamp))
                continue;
            var a = new Proc { id = id, parent = Convert.ToInt32(o["ParentProcessId"]), exe = n,
                               path = (string)o["ExecutablePath"] ?? "", birth = stamp };
            if (Regex.IsMatch(
                    n,
                    @"(?i)^(powershell|cmd|python[0-9.]*|node|bun|deno|ruby|java|dotnet|wsl|FuruTerminalTidy)\.exe$"))
                a.cmd = (string)o["CommandLine"] ?? "";
            m[id] = a;
        }
        return m;
    }
    static IntPtr ConsoleOf(int pid, out int[] members)
    {
        members = new int[0];
        if (!AttachConsole(pid))
            return IntPtr.Zero;
        try
        {
            int me = Process.GetCurrentProcess().Id;
            int[] a = new int[128];
            uint n = GetConsoleProcessList(a, (uint)a.Length);
            if (n == 0 || n > a.Length)
                return IntPtr.Zero;
            members = a.Take((int)n).Where(i => i != me).ToArray();
            IntPtr h = GetConsoleWindow();
            if (h == IntPtr.Zero)
                return h;
            return Class(h) == "PseudoConsoleWindow" ? GetAncestor(h, 3) : h;
        }
        finally
        {
            FreeConsole();
        }
    }

    // A terminal host may contain unrelated tabs or split views. Fail open.
    static bool TabSafe(IntPtr h)
    {
        if (Class(h) == "ConsoleWindowClass")
            return true;
        try
        {
            var root = AutomationElement.FromHandle(h);
            var tabs = root.FindAll(TreeScope.Descendants,
                                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem));
            if (tabs.Count != 1)
                return false;
            // Windows Terminal can report a pane as Text (TermControl)
            // instead of Document. Count matching elements once, including splits.
            var panes = root.FindAll(TreeScope.Descendants, new OrCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document),
                new PropertyCondition(AutomationElement.ClassNameProperty, "TermControl")));
            return panes.Count == 1;
        }
        catch (Exception)
        {
            return false;
        }
    }
    class Entry
    {
        public Process client;
        public int owner, pid, tries, polls;
        public string label, path;
        public bool hidden, done, attempted;
    }
    readonly Dictionary<IntPtr, Entry> seen = new Dictionary<IntPtr, Entry>();
    readonly NotifyIcon icon = new NotifyIcon();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();
    readonly EventWaitHandle stop;
    bool paused = false;
    DateTime lastError = DateTime.MinValue;
    static bool Alive(IntPtr h, Entry x)
    {
        return IsWindow(h) && Owner(h) == x.owner;
    }
    void Restore(IntPtr h, Entry x)
    {
        if (x.hidden && Alive(h, x) && GetProp(h, TrayMarker) == new IntPtr(1))
        {
            RemoveProp(h, TrayMarker);
            ShowWindowAsync(h, 4);
            Log("restore " + x.label + " hwnd=" + h);
        }
        x.hidden = false;
        x.done = true;
    }
    void RestoreAll()
    {
        foreach (var p in seen)
            Restore(p.Key, p.Value);
    }
    static string L(string en, string ja)
    {
        return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? ja : en;
    }
    static readonly string IgnoreFile = Path.Combine(State, "exclude.txt");
    static readonly HashSet<string> ignored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static string Launch
    {
        get {
            return "\"" + Application.ExecutablePath + "\"";
        }
    }
    static bool AtLogin()
    {
        return Eq(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\" + RunPath, RunName, "") as string, Launch);
    }
    static void ToggleLogin()
    {
        using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunPath))
        {
            if (AtLogin())
                k.DeleteValue(RunName, false);
            else
                k.SetValue(RunName, Launch);
        }
    }
    static void Safe(Action action)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            MessageBox.Show(e.Message, Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
    void Exclude(string path)
    {
        if (String.IsNullOrEmpty(path))
            return;
        if (MessageBox.Show(L("Keep every window from this executable visible?",
                              "この実行ファイルの窓をすべて表示したままにしますか？") +
                                "\n" + path,
                            Name, MessageBoxButtons.YesNo) != DialogResult.Yes)
            return;
        File.AppendAllText(IgnoreFile, path + Environment.NewLine, Encoding.UTF8);
        ignored.Add(path);
        foreach (var pair in seen)
            if (Eq(pair.Value.path, path) && pair.Value.hidden)
                Restore(pair.Key, pair.Value);
    }
    static void OpenText(string file)
    {
        Process.Start(Path.Combine(Win, "notepad.exe"), "\"" + file + "\"");
    }
    void BuildMenu()
    {
        while (menu.Items.Count > 0)
            menu.Items[0].Dispose();
        menu.Items.Add(Name).Enabled = false;
        foreach (var pair in seen.Where(p => p.Value.hidden))
        {
            var p = pair;
            string id = p.Value.label + " #" + p.Value.pid;
            menu.Items.Add(L("Show ", "表示　") + id, null, delegate { Restore(p.Key, p.Value); });
            menu.Items.Add(L("Always show ", "常に表示　") + id, null, delegate { Safe(() => Exclude(p.Value.path)); });
        }
        menu.Items.Add(L("Show all", "すべて表示"), null, delegate { RestoreAll(); });
        menu.Items.Add(paused ? L("Resume", "整理を再開") : L("Pause and show all", "一時停止してすべて表示"), null,
                       delegate {
                           paused = !paused;
                           if (paused)
                               RestoreAll();
                           Log(paused ? "pause" : "resume");
                       });
        menu.Items.Add(new ToolStripSeparator());
        var login =
            new ToolStripMenuItem(L("Start at sign-in", "サインイン時に起動"), null, delegate { Safe(ToggleLogin); });
        try
        {
            login.Checked = AtLogin();
        }
        catch (Exception)
        {
            login.Enabled = false;
        }
        menu.Items.Add(login);
        UpdateMenu();
        menu.Items
            .Add(L("Clear exclusions", "除外を解除") + " (" + ignored.Count + ")", null,
                 delegate {
                     Safe(() =>
                          {
                              if (MessageBox.Show(L("Clear all exclusions for future windows?",
                                                    "今後の窓に対する除外をすべて解除しますか？"),
                                                  Name, MessageBoxButtons.YesNo) == DialogResult.Yes)
                              {
                                  File.WriteAllText(IgnoreFile, "");
                                  ignored.Clear();
                              }
                          });
                 })
            .Enabled = ignored.Count > 0;
        menu.Items.Add(L("Event log", "記録を見る"), null, delegate { Safe(() => OpenText(LogFile)); });
        menu.Items.Add(L("PDF manual", "PDFマニュアル"), null,
                       delegate { Safe(() => Process.Start(Path.Combine(Dir, @"docs\Manual.pdf"))); });
        menu.Items.Add(L("User guide", "使い方"), null,
                       delegate { Safe(() => OpenText(Path.Combine(Dir, @"docs\Guide.txt"))); });
        menu.Items.Add(L("API and privacy", "APIとプライバシー"), null,
                       delegate { Safe(() => OpenText(Path.Combine(Dir, @"docs\Privacy.txt"))); });
        menu.Items.Add(L("Return to taskbar and quit", "タスクバーに戻して終了"), null, delegate { ExitThread(); });
    }
    void Scan()
    {
        var visible = new HashSet<IntPtr>();
        EnumWindows(delegate(IntPtr h, IntPtr l) {
            if (IsWindowVisible(h))
            {
                string c = Class(h);
                if (c == "CASCADIA_HOSTING_WINDOW_CLASS" || c == "ConsoleWindowClass")
                    visible.Add(h);
            }
            return true;
        }, IntPtr.Zero);
        foreach (var pair in seen.ToArray())
        {
            var x = pair.Value;
            var h = pair.Key;
            if (!Alive(h, x) || x.hidden && GetProp(h, TrayMarker) != new IntPtr(1))
            {
                if (x.client != null)
                    x.client.Dispose();
                if (x.label != null)
                    Log("window-ended " + x.label + " hwnd=" + h);
                seen.Remove(h);
                continue;
            }
            if (x.client != null && x.client.HasExited)
            {
                x.client.Dispose();
                x.client = null;
                if (x.hidden)
                {
                    RemoveProp(h, TrayMarker);
                    ShowWindowAsync(h, 7);
                    x.hidden = false;
                }
                x.done = true;
                Log("process-ended " + x.label + " hwnd=" + h);
            }
            if (x.hidden && ++x.polls % 3 == 0 && !Standalone(x.label, x.pid, h))
            {
                Log("activity " + x.label + " hwnd=" + h);
                Restore(h, x);
            }

            if (x.hidden && visible.Contains(h) && !IsIconic(h))
            {
                RemoveProp(h, TrayMarker);
                x.hidden = false;
                Log("user-restored " + x.label);
            }
            if (x.attempted && !x.done)
            {
                if (!IsIconic(h) && ++x.polls < 4)
                    continue;
                // Conditions can change while the host processes the asynchronous minimize.
                if (!Alive(h, x))
                {
                    x.done = true;
                    continue;
                }
                if (IsIconic(h) && visible.Contains(h) && !paused && TabSafe(h) && x.client != null &&
                    !x.client.HasExited && Standalone(x.label, x.pid, h))
                {
                    x.hidden = SetProp(h, TrayMarker, new IntPtr(1)) && ShowWindowAsync(h, 0);
                    if (!x.hidden)
                    {
                        RemoveProp(h, TrayMarker);
                        ShowWindowAsync(h, 4);
                    }
                    Log("tray " + x.label + " hwnd=" + h + " minimized=True queued=" + x.hidden);
                }
                else if (IsIconic(h))
                {
                    ShowWindowAsync(h, 4);
                }
                x.done = true;
            }
        }
        var pending = new List<IntPtr>();
        foreach (IntPtr h in visible)
        {
            Entry x;
            if (!seen.TryGetValue(h, out x))
            {
                x = new Entry { owner = Owner(h), done = paused };
                seen[h] = x;
            }
            if (!x.done && !x.attempted && !paused && (rules.Count > 0 || !IsIconic(h)))
                pending.Add(h);
        }
        if (pending.Count == 0)
            return;
        var map = Snapshot();

        var candidates = new Dictionary<IntPtr, Dictionary<int, string>>();
        foreach (var a in map.Values)
        {
            Proc parent;
            map.TryGetValue(a.parent, out parent);
            if (parent != null && parent.birth > a.birth)
                parent = null;
            var kind = ignored.Contains(a.path) ? null : (LocalKind(a, parent) ?? AutoKind(a, parent));
            if (kind == null)
                continue;
            int[] members;
            IntPtr h = ConsoleOf(a.id, out members);
            if (!pending.Contains(h) || !members.Contains(a.id))
                continue;
            if (!candidates.ContainsKey(h))
                candidates[h] = new Dictionary<int, string>();
            candidates[h][a.id] = kind;
        }
        foreach (var h in pending)
        {
            var x = seen[h];
            x.tries++;
            if (!Alive(h, x))
                continue;
            Dictionary<int, string> matches;
            if (candidates.TryGetValue(h, out matches))
            {
                foreach (var m in matches)
                {
                    var a = map[m.Key];
                    Proc b;
                    map.TryGetValue(a.parent, out b);
                    if (x.tries == 1 || x.tries == 6)
                        Log("source " + Clean(a.exe) + " pid=" + a.id + " parent=" +
                            (b == null ? "unknown" : Clean(b.exe)) + " hwnd=" + h + " rule=" + (m.Value ?? "observe"));
                }
                var target = matches.FirstOrDefault(p => p.Value != null);
                if (target.Value != null && (!Auto(target.Value) || x.tries >= 2) && TabSafe(h))
                {
                    int[] members;
                    if (ConsoleOf(target.Key, out members) == h && members.Contains(target.Key) && Alive(h, x) &&
                        Standalone(target.Value, target.Key, h))
                    {
                        x.path = map[target.Key].path;
                        x.label = target.Value;
                        x.pid = target.Key;
                        try
                        {
                            x.client = Process.GetProcessById(x.pid);
                            if (x.client.HasExited)
                            {
                                x.client.Dispose();
                                x.client = null;
                                x.done = true;
                                continue;
                            }
                        }
                        catch (ArgumentException)
                        {
                            continue;
                        }
                        x.attempted = IsIconic(h) || ShowWindowAsync(h, 7);
                        if (!x.attempted)
                        {
                            x.client.Dispose();
                            x.client = null;
                            x.done = true;
                            Log("minimize-failed " + x.label);
                            continue;
                        }
                        Log("minimize " + x.label + " pid=" + x.pid + " hwnd=" + h);
                        continue;
                    }
                }
            }
            if (x.tries >= 6)
            {
                x.done = true;
                Log("untouched host=" + x.owner + " hwnd=" + h);
            }
        }
    }
    static void RecoverWindows()
    {
        EnumWindows(delegate(IntPtr h, IntPtr l) {
            if (GetProp(h, TrayMarker) == new IntPtr(1))
            {
                RemoveProp(h, TrayMarker);
                if (!IsWindowVisible(h))
                    ShowWindowAsync(h, 7);
            }
            return true;
        }, IntPtr.Zero);
    }
    Tidy(EventWaitHandle signal)
    {
        LoadRules();
        if (File.Exists(IgnoreFile))
            ignored.UnionWith(File.ReadAllLines(IgnoreFile));
        stop = signal;
        icon.Icon = SystemIcons.Information;
        icon.Text = Name;
        icon.ContextMenuStrip = menu;
        menu.Opening += delegate(object sender, System.ComponentModel.CancelEventArgs e)
        {
            BuildMenu();
            e.Cancel = false;
        };
        icon.DoubleClick += delegate
        {
            RestoreAll();
        };
        BuildMenu();
        tick.Interval = 400;
        tick.Tick += delegate
        {
            tick.Stop();
            if (stop.WaitOne(0))
            {
                ExitThread();
                return;
            }
            try
            {
                Scan();
            }
            catch (Exception ex)
            {
                if ((DateTime.Now - lastError).TotalSeconds > 30)
                {
                    lastError = DateTime.Now;
                    Log("scan-error " + ex.GetType().Name);
                }
            }
            if (!exiting) PollUpdates();
            if (!exiting)
                tick.Start();
        };
    }
    void StartTray()
    {
        RecoverWindows();
        icon.Visible = true;
        tick.Start();
        Log("ready " + Current.ToString(3) + " pid=" + Process.GetCurrentProcess().Id);
    }
    bool exiting;
    protected override void ExitThreadCore()
    {
        exiting = true;
        tick.Stop();
        foreach (var p in seen)
            if (p.Value.hidden && Alive(p.Key, p.Value) && GetProp(p.Key, TrayMarker) == new IntPtr(1))
            {
                RemoveProp(p.Key, TrayMarker);
                ShowWindowAsync(p.Key, 7);
            }
        icon.Visible = false;
        icon.Dispose();
        Log("exit");
        base.ExitThreadCore();
    }
    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            Directory.CreateDirectory(State);
            string singleton = @"Local\" + RunName;
            if (args.Length == 1 && args[0] == "stop")
            {
                using (var e = EventWaitHandle.OpenExisting(singleton + "Stop")) e.Set();
                return 0;
            }
            Guid token;
            bool resume = args.Length == 2 && args[0] == "--resume" && Guid.TryParseExact(args[1], "N", out token);
            if (!resume && args.Length != 0)
                return 2;
            using (var mutex = new Mutex(false, singleton))
            using (var e = new EventWaitHandle(false, EventResetMode.AutoReset, singleton + "Stop"))
            {
                Application.EnableVisualStyles();
                Tidy app = null;
                if (resume)
                {
                    app = new Tidy(e);
                    using (var ready = EventWaitHandle.OpenExisting(ReadyName(args[1]))) ready.Set();
                }
                try { if (!mutex.WaitOne(resume ? 15000 : 0)) return 0; }
                catch (AbandonedMutexException) { }
                try
                {
                    if (app == null) app = new Tidy(e);
                    app.StartTray();
                    Application.Run(app);
                }
                finally { mutex.ReleaseMutex(); }
            }
            return 0;
        }
        catch (Exception ex)
        {
            Log("error " + ex.GetType().Name);
            return 1;
        }
    }
}
