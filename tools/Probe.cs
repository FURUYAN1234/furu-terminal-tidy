using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.IO;
using System.Diagnostics;

class Probe
{
    [DllImport("kernel32.dll")]
    static extern bool AllocConsole();
    [DllImport("kernel32.dll")]
    static extern IntPtr GetConsoleWindow();
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int z, uint flags);
    [DllImport("user32.dll")]
    static extern bool ShowWindowAsync(IntPtr h, int mode);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClassName(IntPtr h, StringBuilder b, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr GetProp(IntPtr h, string key);
    [DllImport("kernel32.dll")]
    static extern IntPtr GetStdHandle(int id);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool WriteConsole(IntPtr h, string s, int n, out int done, IntPtr res);
    static int Main(string[] args)
    {
        if (args.Length == 0 ||
            Array.Exists(args, x => !System.Text.RegularExpressions.Regex.IsMatch(x, @"^[A-Za-z]+$")))
            return 4;
        string f = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, args[0] + ".txt");
        if (args.Length > 1)
        {
            for (int i = 1; i < args.Length; i++)
            {
                var p = Process.Start(
                    new ProcessStartInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, args[i] + ".exe"),
                                         args[i]) { UseShellExecute = false, CreateNoWindow = true });
                File.AppendAllText(f, args[i] + " pid=" + p.Id + "\r\n");
            }
            return 0;
        }
        if (!AllocConsole())
            return 2;
        IntPtr h = GetConsoleWindow();
        var b = new StringBuilder(128);
        GetClassName(h, b, 128);
        if (b.ToString() != "ConsoleWindowClass")
        {
            File.AppendAllText(f, b.ToString());
            return 3;
        }
        SetWindowPos(h, IntPtr.Zero, -22000, -22000, 360, 160, 20);
        int n;
        if (args[0] == "InputHelper")
            WriteConsole(GetStdHandle(-11), "Input? ", 7, out n, IntPtr.Zero);
        ShowWindowAsync(h, 4);
        for (int i = 0; i < 26; i++)
        {
            Thread.Sleep(500);
            if (i == 13 && args[0] == "PromptWorker")
                WriteConsole(GetStdHandle(-11), "Input? ", 7, out n, IntPtr.Zero);
            File.AppendAllText(f, i + " hwnd=" + h + " visible=" + IsWindowVisible(h) + " min=" + IsIconic(h) +
                                      " owned=" + GetProp(h, "FuruTerminalTidyPublic.Owned.1") + "\r\n");
        }
        return 0;
    }
}
