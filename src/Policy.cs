using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using Microsoft.Win32.SafeHandles;

partial class Tidy
{
    // No console text, keystrokes or command arguments are persisted.
    [StructLayout(LayoutKind.Sequential)]
    struct BufferInfo
    {
        public short width, height, x, y, attr, left, top, right, bottom, maxX, maxY;
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sa, uint mode, uint flags,
                                            IntPtr template);
    [DllImport("kernel32.dll")]
    static extern bool GetConsoleScreenBufferInfo(SafeFileHandle h, out BufferInfo info);
    static bool QuietConsole(int pid, IntPtr window)
    {
        if (!AttachConsole(pid))
            return false;
        try
        {
            IntPtr h = GetConsoleWindow();
            if (Class(h) == "PseudoConsoleWindow")
                h = GetAncestor(h, 3);
            if (h != window)
                return false;
            int[] ps = new int[4];
            if (GetConsoleProcessList(ps, 4) != 2 || !ps.Contains(pid))
                return false;
            using (var f = CreateFile("CONOUT$", 0x80000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
            {
                BufferInfo info;
                return !f.IsInvalid && GetConsoleScreenBufferInfo(f, out info) && info.x == 0 && info.y == 0;
            }
        }
        finally
        {
            FreeConsole();
        }
    }
    static bool Shell(string exe)
    {
        return Regex.IsMatch(exe, @"(?i)^(cmd|powershell|pwsh|bash|zsh|sh|fish|wsl|wt|WindowsTerminal|OpenConsole|" +
                                  @"conhost|explorer|mintty|wezterm-gui|alacritty|ssh)\.exe$");
    }
    static bool Inside(string file, string root)
    {
        return !string.IsNullOrEmpty(root) &&
               file.StartsWith(root.TrimEnd('\\') + @"\", StringComparison.OrdinalIgnoreCase);
    }
    static string AutoKind(Proc a, Proc parent)
    {
        if (string.IsNullOrEmpty(a.path) || a.id == System.Diagnostics.Process.GetCurrentProcess().Id)
            return null;
        if (Eq(a.path, Path.Combine(Local, @"Programs\Ollama\lib\ollama\llama-server.exe")) && parent != null &&
            Eq(parent.path, Path.Combine(Local, @"Programs\Ollama\ollama.exe")))
            return "Auto Ollama server";
        if (parent != null && Shell(parent.exe))
            return null;
        bool local = Inside(a.path, Local);
        bool installed = local || Inside(a.path, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)) ||
                         Inside(a.path, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)) ||
                         Inside(a.path, Path.Combine(Home, @".local\bin"));
        if (!installed || Shell(a.exe) || Eq(a.path, System.Windows.Forms.Application.ExecutablePath))
            return null;
        bool runtime = Regex.IsMatch(a.exe, @"(?i)^(node|python[0-9.]*|bun|deno|ruby|java|dotnet)\.exe$");
        if (runtime &&
            (string.IsNullOrWhiteSpace(a.cmd) ||
             Regex.IsMatch(a.cmd,
                           @"(?i)\s(-i|--interactive|repl|login|auth|signin|init|configure|chat|prompt|--help)(\s|$)")))
            return null;
        if (runtime && !Regex.IsMatch(a.cmd, @"(?i)(\.(?:[cm]?js|ts|py|rb|jar|dll)(?=[""\s]|$)|[\s](?:-m|-e|--eval|" +
                                             @"run|serve|start|--stdio)(?=\s|$))"))
            return null;
        bool helper = Regex.IsMatch(
            a.exe,
            @"(?i)(server|helper|worker|daemon|agent|bridge|monitor|watcher|updater|mcp|host)(?:[-_0-9.]*)\.exe$");
        bool guiParent =
            parent != null && Regex.IsMatch(parent.exe, @"(?i)^(codex|claude|T3 Code \(Beta\)|Codex " +
                                                        @"Usage|ollama|cursor|antigravity|ChatGPT|Code|Muse.Root|" +
                                                        @"taskeng|taskhostw|svchost|services|wscript|cscript)\.exe$");
        if (!(runtime || helper) ||
            !(guiParent || parent == null || local && parent != null && Inside(parent.path, Local)))
            return null;
        return "Auto " + Clean(a.exe);
    }
    static bool Auto(string label)
    {
        return label != null && label.StartsWith("Auto ", StringComparison.Ordinal);
    }
    static bool Standalone(string label, int pid, IntPtr h)
    {
        return !Auto(label) || QuietConsole(pid, h);
    }
}
