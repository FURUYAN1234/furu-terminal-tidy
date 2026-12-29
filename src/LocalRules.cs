using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Collections.Generic;

// Optional, machine-local rules for existing managed installations. No code,
// commands, remote paths or rule files are supplied by the update channel.
partial class Tidy
{
    static bool Managed
    {
        get
        {
            return Eq(Dir.TrimEnd('\\'), Path.Combine(Local, "FuruTerminalTidy")) &&
                   File.Exists(Path.Combine(Dir, "rules.tsv"));
        }
    }
    static readonly List<Regex[]> rules = new List<Regex[]>();
    static readonly List<string> labels = new List<string>();

    static void LoadRules()
    {
        if (!Managed)
            return;
        string path = Path.Combine(State, "rules.tsv");
        if (!File.Exists(path))
            return;
        foreach (var line in File.ReadAllLines(path))
        {
            string[] fields = line.Split('\t');
            if (fields.Length != 6)
                continue;
            try
            {
                var tests = new Regex[5];
                for (int i = 0; i < 5; ++i)
                    tests[i] = new Regex(fields[i+1], RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                                         TimeSpan.FromMilliseconds(30));
                rules.Add(tests);
                labels.Add(Clean(fields[0]));
            }
            catch (ArgumentException) { Log("invalid local rule"); }
        }
    }

    static string LocalKind(Proc a, Proc parent)
    {
        for (int i = 0; i < rules.Count; ++i)
        {
            var r = rules[i];
            try
            {
                if (r[0].IsMatch(a.exe) && r[1].IsMatch(parent == null ? "" : parent.exe) &&
                    r[2].IsMatch(a.path) && r[3].IsMatch(a.cmd ?? "") &&
                    r[4].IsMatch(parent == null ? "" : parent.path))
                    return labels[i].Replace("EXENAME", Clean(a.exe));
            }
            catch (RegexMatchTimeoutException) { return null; }
        }
        return null;
    }
}
