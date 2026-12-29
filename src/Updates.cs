using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Windows.Forms;

partial class Tidy
{
    const string Feed = "https://raw.githubusercontent.com/FURUYAN1234/furu-terminal-tidy/main/";
    const string PublicKey = "<RSAKeyValue><Modulus>wEpqG3V2z6ELvLXMh99kYTcx2HoGgFuc9maX/ckWQah4aGVOSZ2JVS81bWDXTp8+/gUiBVM0c8SQAJe3Op1HRM6MZynd2wrvNnR/8g5T+CJcAd0ymzieBei9zxoX35YCBhAhY+uWj71BoKHCEAGEDKKdjBD8a0b5/KFJNvEGHJLR+gg1wYCMyWSfX+IUSYVqqFJUjsDuZekpWIGG1Yv+xeaPGlpoYm3ctQirdJv3GLJrulzObSvfwjbJlnHYLfWQXBCbTVKleab8rKqKFr8szbtjodS2sFPpX5wZaxwWQBK78szE8OBgQkVt56KF/afCjuc3cuM6vM68Eg+DS7zucl4T4khu7ngiu7hit0y39xprtV/5LQ1y2yRTy2idJ3piWzVlTT/cg5yPFTYBSQarojbc1ULQKdAFjLanYnMoHw4ccBy0TGh7OdRxjopVAuv+L+psNf8mima+TXpYM+82n8tJ6M8HtdbfSPHRjy+htX33hogYFCNBa3/wIyv7CmiB</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
    static readonly Version Current = typeof(Tidy).Assembly.GetName().Version;
    static string Exe { get { return Application.ExecutablePath; } }
    static string OptOut { get { return Path.Combine(State, "updates.off"); } }
    bool autoUpdate = !File.Exists(OptOut);
    DateTime nextCheck = DateTime.UtcNow.AddSeconds(12);
    Task<Package> checking;
    bool requested;
    string updateStatus;
    Version installed;

    static byte[] Fetch(string file, int limit)
    {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        var request = (HttpWebRequest)WebRequest.Create(Feed + file);
        request.AllowAutoRedirect = false;
        request.Timeout = request.ReadWriteTimeout = 15000;
        request.UserAgent = "FuruTerminalTidy";
        request.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
        using (var response = (HttpWebResponse)request.GetResponse())
        using (var input = response.GetResponseStream())
        using (var output = new MemoryStream())
        {
            if (response.StatusCode != HttpStatusCode.OK || response.ContentLength > limit)
                throw new InvalidDataException();
            var buffer = new byte[16384];
            int count;
            while ((count = input.Read(buffer, 0, buffer.Length)) != 0)
            {
                if (output.Length + count > limit)
                    throw new InvalidDataException();
                output.Write(buffer, 0, count);
            }
            return output.ToArray();
        }
    }

    class Package
    {
        public Version version;
        public byte[] bytes;
        public string hash;
    }

    static string Digest(byte[] bytes)
    {
        using (var sha = SHA256.Create())
            return Convert.ToBase64String(sha.ComputeHash(bytes));
    }

    static Package Check(Func<string, int, byte[]> fetch, Version current)
    {
        string[] fields = Encoding.ASCII.GetString(fetch("update.txt", 2048)).Trim().Split(' ');
        if (fields.Length != 3)
            throw new InvalidDataException();
        byte[] payload = Encoding.ASCII.GetBytes("FuruTerminalTidy " + fields[0] + " " + fields[1]);
        using (var rsa = new RSACryptoServiceProvider(new CspParameters(24)))
        {
            rsa.PersistKeyInCsp = false;
            rsa.FromXmlString(PublicKey);
            if (!rsa.VerifyData(payload, "SHA256", Convert.FromBase64String(fields[2])))
                throw new CryptographicException();
        }
        if (!System.Text.RegularExpressions.Regex.IsMatch(fields[0], @"\A[0-9]\.[0-9]\.[0-9]\z"))
            throw new InvalidDataException();
        var version = new Version(fields[0] + ".0");
        if (version <= current)
            return null;
        byte[] image = fetch("FuruTerminalTidy.exe", 8388608);
        if (Digest(image) != fields[1])
            throw new InvalidDataException();
        return new Package { version = version, bytes = image, hash = fields[1] };
    }

    // Windows can replace a mapped executable on NTFS. The current process keeps
    // running its old image. Never launch a script, shell, or downloaded helper.
    static void Install(Package package)
    {
        string temp = Exe + "." + Guid.NewGuid().ToString("N") + ".tmp";
        string previous = Exe + ".previous";
        if (System.Reflection.AssemblyName.GetAssemblyName(Exe).Version != Current ||
            (File.GetAttributes(Exe) & FileAttributes.ReparsePoint) != 0)
            throw new IOException();
        try
        {
            using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                file.Write(package.bytes, 0, package.bytes.Length);
                file.Flush(true);
            }
            if (Digest(File.ReadAllBytes(temp)) != package.hash ||
                System.Reflection.AssemblyName.GetAssemblyName(temp).Version != package.version)
                throw new InvalidDataException();
            // Do not follow a reparse point when rotating the backup.
            if (File.Exists(previous) && (File.GetAttributes(previous) & FileAttributes.ReparsePoint) != 0)
                throw new IOException();
            File.Replace(temp, Exe, previous);
        }
        finally { File.Delete(temp); }
    }

    void UpdateMenu()
    {
        var option = new ToolStripMenuItem(L("Automatic updates", "自動アップデート"));
        option.Checked = autoUpdate;
        option.Click += delegate {
            Safe(delegate {
                if (autoUpdate)
                    File.WriteAllText(OptOut, "off");
                else
                    File.Delete(OptOut);
                autoUpdate = !autoUpdate;
                if (autoUpdate)
                    nextCheck = DateTime.UtcNow;
            });
        };
        menu.Items.Add(option);
        if (installed != null)
        {
            menu.Items.Add(L("Restart to use ", "再起動して適用　") + installed.ToString(3), null,
                           delegate { RestartUpdated(); });
            return;
        }
        menu.Items.Add(checking == null ? L("Check for updates now", "今すぐ更新を確認") :
                       L("Checking for updates…", "更新を確認中…"), null,
                       delegate { BeginCheck(true); }).Enabled = checking == null;
        if (updateStatus != null)
            menu.Items.Add(updateStatus).Enabled = false;
    }

    void BeginCheck(bool manual)
    {
        if (checking != null || installed != null)
            return;
        requested = manual;
        nextCheck = DateTime.UtcNow.AddHours(24);
        updateStatus = null;
        checking = Task.Factory.StartNew(delegate {
            using (var identity = WindowsIdentity.GetCurrent())
                if (new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
                    throw new UnauthorizedAccessException();
            return Check(Fetch, Current);
        }, CancellationToken.None, TaskCreationOptions.None, TaskScheduler.Default);
    }

    void ReportUpdate(string status, bool notify)
    {
        updateStatus = status;
        Log("update " + status);
        if (notify)
            icon.ShowBalloonTip(5000, Name, status, ToolTipIcon.Info);
    }

    void PollUpdates()
    {
        if (installed != null)
            return;
        if (checking == null)
        {
            if (autoUpdate && DateTime.UtcNow >= nextCheck)
                BeginCheck(false);
            return;
        }
        if (!checking.IsCompleted)
            return;
        var result = checking;
        checking = null;
        try
        {
            var package = result.GetAwaiter().GetResult();
            if (!requested && !autoUpdate)
                return;
            if (package == null)
            {
                ReportUpdate(L("Up to date", "最新版です"), requested);
                return;
            }
            Install(package);
            installed = package.version;
            ReportUpdate(installed.ToString(3) + L(" installed. Active on restart.", " を更新済み。再起動時に適用します。"), true);
            // Never disturb a hidden job, a paused session or an open tray menu.
            if (!paused && !menu.Visible && !seen.Values.Any(x => x.hidden || (x.attempted && !x.done)))
                RestartUpdated();
        }
        catch (Exception ex)
        {
            nextCheck = DateTime.UtcNow.AddHours(2);
            var network = ex as WebException;
            var response = network == null ? null : network.Response as HttpWebResponse;
            Log("update-error " + (network == null ? ex.GetType().Name : network.Status.ToString()) +
                (response == null ? "" : " HTTP " + (int)response.StatusCode));
            if (response != null) response.Dispose();
            ReportUpdate(L("Update failed. Check network and write access.", "更新に失敗。通信と書込権限をご確認ください。"), requested);
        }
    }

    // The replacement signals after initializing its tray, before taking over
    // the session mutex. Keep the working instance alive if startup fails.
    void RestartUpdated()
    {
        string token = Guid.NewGuid().ToString("N");
        try
        {
            using (var ready = new EventWaitHandle(false, EventResetMode.ManualReset, ReadyName(token)))
            using (var child = Process.Start(new ProcessStartInfo(Exe, "--resume " + token) {
                UseShellExecute = false, WorkingDirectory = Dir }))
            {
                for (int i = 0; i < 100 && !child.HasExited; ++i)
                    if (ready.WaitOne(100))
                    {
                        ExitThread();
                        return;
                    }
                throw new IOException();
            }
        }
        catch (Exception ex)
        {
            Log("update-start-error " + ex.GetType().Name);
            try
            {
                // The old image is mapped by this process. Windows can replace
                // the target but may deny using a mapped file as the source.
                string recovery = Exe + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.Copy(Exe + ".previous", recovery);
                    File.Replace(recovery, Exe, null);
                }
                finally { File.Delete(recovery); }
                installed = null;
                ReportUpdate(L("Previous version restored", "旧版に復旧しました"), true);
            }
            catch (Exception)
            {
                ReportUpdate(L("Check the .previous backup", "旧版の .previous を確認してください"), true);
            }
        }
    }

    static string ReadyName(string token) { return @"Local\FuruTidyReady-" + token; }
}
