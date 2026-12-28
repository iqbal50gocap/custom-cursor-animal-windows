using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CatCursorFreeSetup
{
    internal static class SetupProgram
    {
        public const string InstallDir = @"C:\Program Files\CatCursorFree";
        public const string ExeName = "CatCursorFree.exe";
        public const string SetupName = "CatCursorFree-Setup.exe";
        public const string ResourceName = "CatCursorFree.exe";
        public const string CertSubject = "CN=CatCursorFree Local UIAccess";
        public const string StartMenuPrograms = @"C:\ProgramData\Microsoft\Windows\Start Menu\Programs";
        public const string StartMenuAppLink = @"C:\ProgramData\Microsoft\Windows\Start Menu\Programs\Cat Cursor Free.lnk";
        public const string StartMenuFolder = @"C:\ProgramData\Microsoft\Windows\Start Menu\Programs\Cat Cursor Free";
        public const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string StartupApprovedPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        public const string UninstallKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\CatCursorFree";
        public const string RunValueName = "CatCursorFree";
        public const string OverlayTitle = "CatCursorFreeOverlay";
        public const uint WM_APP_QUIT = 0x8001;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        public static string ExePath { get { return Path.Combine(InstallDir, ExeName); } }
        public static string InstalledSetupPath { get { return Path.Combine(InstallDir, SetupName); } }

        // Script executed via hidden PowerShell during Install: create/reuse local Code Signing cert, trust it,
        // sign exe, and create top-level Start Menu app shortcut + Stop/Uninstall utility shortcuts.
        public const string InstallScript =
            "$ErrorActionPreference = 'Stop'\r\n" +
            "$exe = 'C:\\Program Files\\CatCursorFree\\CatCursorFree.exe'\r\n" +
            "$setup = 'C:\\Program Files\\CatCursorFree\\CatCursorFree-Setup.exe'\r\n" +
            "$subj = 'CN=CatCursorFree Local UIAccess'\r\n" +
            "$cert = Get-ChildItem -Path 'Cert:\\LocalMachine\\My' | Where-Object { $_.Subject -eq $subj -and $_.HasPrivateKey -and $_.NotAfter -gt (Get-Date).AddDays(30) } | Sort-Object NotAfter -Descending | Select-Object -First 1\r\n" +
            "if (-not $cert) {\r\n" +
            "    Write-Output 'Creating local Code Signing certificate...'\r\n" +
            "    $cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject $subj -CertStoreLocation 'Cert:\\LocalMachine\\My' -HashAlgorithm SHA256 -KeyLength 2048 -NotAfter (Get-Date).AddYears(5)\r\n" +
            "} else {\r\n" +
            "    Write-Output ('Reusing certificate ' + $cert.Thumbprint)\r\n" +
            "}\r\n" +
            "$cerPath = Join-Path $env:TEMP ('catcursorfree-' + [Guid]::NewGuid().ToString('N') + '.cer')\r\n" +
            "try {\r\n" +
            "    Export-Certificate -Cert $cert -FilePath $cerPath -Force | Out-Null\r\n" +
            "    foreach ($store in @('Cert:\\LocalMachine\\Root', 'Cert:\\LocalMachine\\TrustedPublisher')) {\r\n" +
            "        $exists = Get-ChildItem -Path $store | Where-Object { $_.Thumbprint -eq $cert.Thumbprint } | Select-Object -First 1\r\n" +
            "        if (-not $exists) {\r\n" +
            "            Write-Output ('Trusting certificate in ' + $store)\r\n" +
            "            Import-Certificate -FilePath $cerPath -CertStoreLocation $store | Out-Null\r\n" +
            "        }\r\n" +
            "    }\r\n" +
            "} finally {\r\n" +
            "    if (Test-Path $cerPath) { Remove-Item -Path $cerPath -Force -ErrorAction SilentlyContinue }\r\n" +
            "}\r\n" +
            "Write-Output 'Signing CatCursorFree.exe...'\r\n" +
            "$sig = Set-AuthenticodeSignature -FilePath $exe -Certificate $cert -HashAlgorithm SHA256\r\n" +
            "if ($sig.Status -ne 'Valid') { throw ('Authenticode signing failed: ' + $sig.Status + ' - ' + $sig.StatusMessage) }\r\n" +
            "Write-Output ('Signature verified: Valid (' + $cert.Thumbprint + ')')\r\n" +
            "$smRoot = 'C:\\ProgramData\\Microsoft\\Windows\\Start Menu\\Programs'\r\n" +
            "$smDir = Join-Path $smRoot 'Cat Cursor Free'\r\n" +
            "New-Item -ItemType Directory -Force -Path $smDir | Out-Null\r\n" +
            "$oldDup = Join-Path $smDir 'Cat Cursor Free.lnk'\r\n" +
            "if (Test-Path $oldDup) { Remove-Item -Path $oldDup -Force }\r\n" +
            "$ws = New-Object -ComObject WScript.Shell\r\n" +
            "$s0 = $ws.CreateShortcut((Join-Path $smRoot 'Cat Cursor Free.lnk'))\r\n" +
            "$s0.TargetPath = $exe\r\n" +
            "$s0.WorkingDirectory = 'C:\\Program Files\\CatCursorFree'\r\n" +
            "$s0.IconLocation = ($exe + ',0')\r\n" +
            "$s0.Description = 'Cat Cursor Free (Full Overlay)'\r\n" +
            "$s0.Save()\r\n" +
            "$s2 = $ws.CreateShortcut((Join-Path $smDir 'Stop Cat Cursor Free.lnk'))\r\n" +
            "$s2.TargetPath = $exe\r\n" +
            "$s2.Arguments = '--quit'\r\n" +
            "$s2.WorkingDirectory = 'C:\\Program Files\\CatCursorFree'\r\n" +
            "$s2.IconLocation = ($exe + ',0')\r\n" +
            "$s2.Description = 'Stop Cat Cursor Free and restore normal cursor'\r\n" +
            "$s2.Save()\r\n" +
            "$s3 = $ws.CreateShortcut((Join-Path $smDir 'Uninstall Cat Cursor Free.lnk'))\r\n" +
            "$s3.TargetPath = $setup\r\n" +
            "$s3.Arguments = '--uninstall'\r\n" +
            "$s3.WorkingDirectory = 'C:\\Program Files\\CatCursorFree'\r\n" +
            "$s3.IconLocation = ($setup + ',0')\r\n" +
            "$s3.Description = 'Uninstall Cat Cursor Free and remove local certificate'\r\n" +
            "$s3.Save()\r\n" +
            "Write-Output 'Start Menu app and utility shortcuts created.'\r\n";

        public const string DesktopShortcutScript =
            "$ErrorActionPreference = 'Stop'\r\n" +
            "$exe = 'C:\\Program Files\\CatCursorFree\\CatCursorFree.exe'\r\n" +
            "$desk = [Environment]::GetFolderPath('DesktopDirectory')\r\n" +
            "$ws = New-Object -ComObject WScript.Shell\r\n" +
            "$lnk = $ws.CreateShortcut((Join-Path $desk 'Cat Cursor Free.lnk'))\r\n" +
            "$lnk.TargetPath = $exe\r\n" +
            "$lnk.WorkingDirectory = 'C:\\Program Files\\CatCursorFree'\r\n" +
            "$lnk.IconLocation = ($exe + ',0')\r\n" +
            "$lnk.Description = 'Cat Cursor Free (Full Overlay)'\r\n" +
            "$lnk.Save()\r\n" +
            "Write-Output 'Desktop shortcut created.'\r\n";

        public const string UninstallCertScript =
            "$ErrorActionPreference = 'Stop'\r\n" +
            "$subj = 'CN=CatCursorFree Local UIAccess'\r\n" +
            "foreach ($store in @('Cert:\\LocalMachine\\Root', 'Cert:\\LocalMachine\\TrustedPublisher', 'Cert:\\LocalMachine\\My')) {\r\n" +
            "    $items = Get-ChildItem -Path $store | Where-Object { $_.Subject -eq $subj }\r\n" +
            "    foreach ($c in $items) {\r\n" +
            "        Write-Output ('Removing certificate ' + $c.Thumbprint + ' from ' + $store)\r\n" +
            "        Remove-Item -Path (Join-Path $store $c.Thumbprint) -Force\r\n" +
            "    }\r\n" +
            "}\r\n" +
            "Write-Output 'Local certificates removed.'\r\n";

        [STAThread]
        private static int Main(string[] args)
        {
            string autoMode = null;
            if (args != null)
            {
                if (Array.IndexOf(args, "--install") >= 0) autoMode = "install";
                else if (Array.IndexOf(args, "--uninstall") >= 0) autoMode = "uninstall";
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm(autoMode));
            return 0;
        }
    }

    internal sealed class SetupForm : Form
    {
        private readonly string _autoMode;
        private readonly Label _statusLabel;
        private readonly CheckBox _startupCheck;
        private readonly CheckBox _desktopCheck;
        private readonly TextBox _logBox;
        private readonly Button _installBtn;
        private readonly Button _uninstallBtn;
        private readonly Button _closeBtn;
        private bool _busy;

        public SetupForm(string autoMode)
        {
            _autoMode = autoMode;
            Text = "Cat Cursor Free — Full Overlay Setup";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(490, 412);
            Font = new Font("Segoe UI", 9f);

            Label title = new Label();
            title.Text = "Cat Cursor Free — Full Overlay (UIAccess)";
            title.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            title.Location = new Point(16, 14);
            title.Size = new Size(458, 26);
            Controls.Add(title);

            _statusLabel = new Label();
            _statusLabel.Location = new Point(16, 42);
            _statusLabel.Size = new Size(458, 20);
            _statusLabel.ForeColor = Color.FromArgb(40, 70, 120);
            Controls.Add(_statusLabel);

            Label info = new Label();
            info.Location = new Point(16, 66);
            info.Size = new Size(458, 66);
            info.Text =
                "• Lokasi pasang: C:\\Program Files\\CatCursorFree\\CatCursorFree.exe + ikon kucing\r\n" +
                "• Tampil di Start Menu (All apps) & Settings → Apps → Installed apps\r\n" +
                "• Jalan otomatis saat laptop nyala (bisa diatur di tray / Task Manager)\r\n" +
                "• Pause (Ctrl+Alt+C) atau Exit kapan saja lewat ikon tray.";
            Controls.Add(info);

            _startupCheck = new CheckBox();
            _startupCheck.Text = "Jalankan otomatis saat Windows nyala (Startup)";
            _startupCheck.Location = new Point(16, 138);
            _startupCheck.Size = new Size(458, 22);
            _startupCheck.Checked = true;
            Controls.Add(_startupCheck);

            _desktopCheck = new CheckBox();
            _desktopCheck.Text = "Buat shortcut di Desktop";
            _desktopCheck.Location = new Point(16, 162);
            _desktopCheck.Size = new Size(458, 22);
            _desktopCheck.Checked = false;
            Controls.Add(_desktopCheck);

            _logBox = new TextBox();
            _logBox.Multiline = true;
            _logBox.ReadOnly = true;
            _logBox.ScrollBars = ScrollBars.Vertical;
            _logBox.Font = new Font("Consolas", 8.5f);
            _logBox.Location = new Point(16, 192);
            _logBox.Size = new Size(458, 168);
            Controls.Add(_logBox);

            _installBtn = new Button();
            _installBtn.Text = "Install && Run";
            _installBtn.Location = new Point(16, 370);
            _installBtn.Size = new Size(130, 28);
            _installBtn.Click += delegate { StartWork(true); };
            Controls.Add(_installBtn);

            _uninstallBtn = new Button();
            _uninstallBtn.Text = "Uninstall";
            _uninstallBtn.Location = new Point(156, 370);
            _uninstallBtn.Size = new Size(110, 28);
            _uninstallBtn.Click += delegate { StartWork(false); };
            Controls.Add(_uninstallBtn);

            _closeBtn = new Button();
            _closeBtn.Text = "Close";
            _closeBtn.Location = new Point(386, 370);
            _closeBtn.Size = new Size(88, 28);
            _closeBtn.Click += delegate { Close(); };
            Controls.Add(_closeBtn);

            RefreshStatus();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_autoMode == "install") StartWork(true);
            else if (_autoMode == "uninstall") StartWork(false);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_busy && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }

        private static bool IsStartupEnabled()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(SetupProgram.RunKeyPath, false))
                {
                    if (k == null) return false;
                    string v = k.GetValue(SetupProgram.RunValueName) as string;
                    if (string.IsNullOrEmpty(v)) return false;
                }
                using (RegistryKey sa = Registry.CurrentUser.OpenSubKey(SetupProgram.StartupApprovedPath, false))
                {
                    if (sa != null)
                    {
                        byte[] data = sa.GetValue(SetupProgram.RunValueName) as byte[];
                        // Odd byte[0] (e.g. 0x03) means disabled in Task Manager Startup apps.
                        if (data != null && data.Length > 0 && (data[0] & 1) == 1) return false;
                    }
                }
                return true;
            }
            catch (Exception) { return false; }
        }

        private void RefreshStatus()
        {
            if (IsDisposed) return;
            if (InvokeRequired) { BeginInvoke((MethodInvoker)RefreshStatus); return; }

            if (File.Exists(SetupProgram.ExePath))
            {
                bool signed = false;
                try
                {
                    using (X509Certificate cert = X509Certificate.CreateFromSignedFile(SetupProgram.ExePath))
                    {
                        signed = cert != null && cert.Subject.IndexOf("CatCursorFree", StringComparison.OrdinalIgnoreCase) >= 0;
                    }
                }
                catch (Exception) { signed = false; }
                string modeText = signed ? "Full Overlay" : "belum ditandatangani";
                string startupText = IsStartupEnabled() ? "AKTIF" : "NONAKTIF";
                _statusLabel.Text = "Status: Terpasang (" + modeText + ") • Startup otomatis: " + startupText;
                _statusLabel.ForeColor = Color.FromArgb(22, 110, 56);
            }
            else
            {
                _statusLabel.Text = "Status: Belum terpasang";
                _statusLabel.ForeColor = Color.FromArgb(90, 90, 100);
            }
        }

        private void AppendLog(string line)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate { AppendLog(line); });
                return;
            }
            _logBox.AppendText(line + Environment.NewLine);
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate { SetBusy(busy); });
                return;
            }
            _installBtn.Enabled = !busy;
            _uninstallBtn.Enabled = !busy;
            _closeBtn.Enabled = !busy;
            _startupCheck.Enabled = !busy;
            _desktopCheck.Enabled = !busy;
        }

        private void StartWork(bool install)
        {
            if (_busy) return;
            bool enableStartup = _startupCheck.Checked;
            bool createDesktop = _desktopCheck.Checked;
            _logBox.Clear();
            SetBusy(true);
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool selfDeleteClose = false;
                try
                {
                    if (install) DoInstall(enableStartup, createDesktop);
                    else selfDeleteClose = DoUninstall();
                }
                catch (Exception ex)
                {
                    AppendLog("ERROR: " + ex.Message);
                }
                finally
                {
                    RefreshStatus();
                    SetBusy(false);
                }
                if (selfDeleteClose && !IsDisposed)
                {
                    BeginInvoke((MethodInvoker)delegate { Close(); });
                }
            });
        }

        private void DoInstall(bool enableStartup, bool createDesktop)
        {
            AppendLog("[1/5] Stopping running CatCursorFree instances...");
            StopExisting();

            AppendLog("[2/5] Extracting files to " + SetupProgram.InstallDir + "...");
            Directory.CreateDirectory(SetupProgram.InstallDir);
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream src = asm.GetManifestResourceStream(SetupProgram.ResourceName))
            {
                if (src == null) throw new InvalidOperationException("Embedded resource '" + SetupProgram.ResourceName + "' not found.");
                using (FileStream dst = new FileStream(SetupProgram.ExePath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    src.CopyTo(dst);
                }
            }
            string selfPath = Path.GetFullPath(Application.ExecutablePath);
            string targetSetup = Path.GetFullPath(SetupProgram.InstalledSetupPath);
            if (string.Compare(selfPath, targetSetup, StringComparison.OrdinalIgnoreCase) != 0)
            {
                File.Copy(selfPath, targetSetup, true);
            }
            AppendLog("Files copied.");

            AppendLog("[3/5] Signing exe and creating Start Menu app shortcuts...");
            string output;
            int code = RunPowerShell(SetupProgram.InstallScript, out output);
            LogLines(output);
            if (code != 0) throw new InvalidOperationException("PowerShell install step failed with exit code " + code + ".");

            if (createDesktop)
            {
                string deskOut;
                int deskCode = RunPowerShell(SetupProgram.DesktopShortcutScript, out deskOut);
                LogLines(deskOut);
                if (deskCode != 0) AppendLog("WARNING: Desktop shortcut step returned exit code " + deskCode + ".");
            }

            AppendLog("[4/5] Registering Installed Apps and Startup entry...");
            using (RegistryKey u = Registry.LocalMachine.CreateSubKey(SetupProgram.UninstallKeyPath))
            {
                if (u != null)
                {
                    u.SetValue("DisplayName", "Cat Cursor Free");
                    u.SetValue("DisplayVersion", "1.0.0");
                    u.SetValue("Publisher", "CatCursorFree");
                    u.SetValue("InstallLocation", SetupProgram.InstallDir);
                    u.SetValue("DisplayIcon", SetupProgram.ExePath + ",0");
                    u.SetValue("UninstallString", "\"" + SetupProgram.InstalledSetupPath + "\" --uninstall");
                    u.SetValue("QuietUninstallString", "\"" + SetupProgram.InstalledSetupPath + "\" --uninstall");
                    u.SetValue("EstimatedSize", 310, RegistryValueKind.DWord);
                    u.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    u.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                }
            }
            AppendLog("Registered in Settings -> Apps -> Installed apps.");

            using (RegistryKey run = Registry.CurrentUser.CreateSubKey(SetupProgram.RunKeyPath))
            {
                if (run != null)
                {
                    if (enableStartup)
                    {
                        run.SetValue(SetupProgram.RunValueName, "\"" + SetupProgram.ExePath + "\"");
                        using (RegistryKey sa = Registry.CurrentUser.OpenSubKey(SetupProgram.StartupApprovedPath, true))
                        {
                            if (sa != null) sa.DeleteValue(SetupProgram.RunValueName, false);
                        }
                        AppendLog("Startup on Windows boot enabled.");
                    }
                    else
                    {
                        run.DeleteValue(SetupProgram.RunValueName, false);
                        AppendLog("Startup on Windows boot disabled.");
                    }
                }
            }

            AppendLog("[5/5] Launching CatCursorFree (de-elevated via explorer.exe)...");
            ProcessStartInfo psi = new ProcessStartInfo("explorer.exe", "\"" + SetupProgram.ExePath + "\"");
            psi.UseShellExecute = false;
            using (Process p = Process.Start(psi)) { }

            bool running = false;
            for (int i = 0; i < 8; i++)
            {
                Thread.Sleep(250);
                Process[] ps = Process.GetProcessesByName("CatCursorFree");
                int count = ps.Length;
                DisposeProcs(ps);
                if (count > 0) { running = true; break; }
            }
            if (running) AppendLog("DONE: Cat Cursor Free (Full Overlay) is running!");
            else AppendLog("DONE: Installed & signed. Launch 'Cat Cursor Free' from Start Menu if it has not appeared yet.");
        }

        private bool DoUninstall()
        {
            AppendLog("[1/4] Stopping running CatCursorFree instances...");
            StopExisting();

            AppendLog("[2/4] Removing Startup, Installed Apps entry, and shortcuts...");
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(SetupProgram.RunKeyPath, true))
                {
                    if (k != null) k.DeleteValue(SetupProgram.RunValueName, false);
                }
                using (RegistryKey sa = Registry.CurrentUser.OpenSubKey(SetupProgram.StartupApprovedPath, true))
                {
                    if (sa != null) sa.DeleteValue(SetupProgram.RunValueName, false);
                }
            }
            catch (Exception ex) { AppendLog("Autostart note: " + ex.Message); }

            try
            {
                Registry.LocalMachine.DeleteSubKeyTree(SetupProgram.UninstallKeyPath, false);
            }
            catch (Exception ex) { AppendLog("Uninstall entry note: " + ex.Message); }

            if (File.Exists(SetupProgram.StartMenuAppLink))
            {
                File.Delete(SetupProgram.StartMenuAppLink);
                AppendLog("Start Menu app shortcut removed.");
            }
            if (Directory.Exists(SetupProgram.StartMenuFolder))
            {
                Directory.Delete(SetupProgram.StartMenuFolder, true);
                AppendLog("Start Menu utility folder removed.");
            }
            string userDesk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Cat Cursor Free.lnk");
            string commonDesk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), "Cat Cursor Free.lnk");
            if (File.Exists(userDesk)) File.Delete(userDesk);
            if (File.Exists(commonDesk)) File.Delete(commonDesk);

            AppendLog("[3/4] Removing local Code Signing certificates...");
            string output;
            int code = RunPowerShell(SetupProgram.UninstallCertScript, out output);
            LogLines(output);
            if (code != 0) throw new InvalidOperationException("Certificate cleanup failed with exit code " + code + ".");

            AppendLog("[4/4] Removing program files...");
            if (File.Exists(SetupProgram.ExePath))
            {
                File.Delete(SetupProgram.ExePath);
            }

            string selfDir = Path.GetDirectoryName(Path.GetFullPath(Application.ExecutablePath));
            string installFull = Path.GetFullPath(SetupProgram.InstallDir).TrimEnd('\\');
            bool insideInstallDir = selfDir != null && string.Compare(selfDir.TrimEnd('\\'), installFull, StringComparison.OrdinalIgnoreCase) == 0;
            if (insideInstallDir)
            {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe",
                    "/c ping 127.0.0.1 -n 3 >nul & rmdir /s /q \"" + installFull + "\"");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                using (Process p = Process.Start(psi)) { }
                AppendLog("DONE: Uninstall complete. Closing to remove install folder...");
                Thread.Sleep(500);
                return true;
            }
            if (Directory.Exists(SetupProgram.InstallDir))
            {
                Directory.Delete(SetupProgram.InstallDir, true);
            }
            AppendLog("DONE: Uninstall complete. Everything has been removed.");
            return false;
        }

        private void StopExisting()
        {
            IntPtr hwnd = SetupProgram.FindWindow(null, SetupProgram.OverlayTitle);
            if (hwnd != IntPtr.Zero)
            {
                SetupProgram.PostMessage(hwnd, SetupProgram.WM_APP_QUIT, IntPtr.Zero, IntPtr.Zero);
            }
            for (int i = 0; i < 6; i++)
            {
                Process[] ps = Process.GetProcessesByName("CatCursorFree");
                int count = ps.Length;
                DisposeProcs(ps);
                if (count == 0) break;
                Thread.Sleep(200);
            }
            Process[] left = Process.GetProcessesByName("CatCursorFree");
            for (int i = 0; i < left.Length; i++)
            {
                try
                {
                    left[i].Kill();
                    left[i].WaitForExit(2000);
                }
                catch (Exception) { }
            }
            DisposeProcs(left);
            SetupProgram.SystemParametersInfo(0x0057, 0, IntPtr.Zero, 0);
        }

        private static void DisposeProcs(Process[] ps)
        {
            for (int i = 0; i < ps.Length; i++)
            {
                try { ps[i].Dispose(); }
                catch (Exception) { }
            }
        }

        private void LogLines(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            string[] lines = text.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++) AppendLog("  " + lines[i]);
        }

        private static int RunPowerShell(string script, out string output)
        {
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            StringBuilder sb = new StringBuilder();
            object gate = new object();

            ProcessStartInfo psi = new ProcessStartInfo("powershell.exe",
                "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + encoded);
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;

            using (Process p = new Process())
            {
                p.StartInfo = psi;
                p.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
                {
                    if (e.Data != null) lock (gate) sb.AppendLine(e.Data);
                };
                p.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e)
                {
                    if (e.Data != null) lock (gate) sb.AppendLine(e.Data);
                };
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                p.WaitForExit();
                lock (gate) output = sb.ToString();
                return p.ExitCode;
            }
        }
    }
}
