using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace QuanLyNhanSuInstaller
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupWizard(args.Length > 0 && args[0] == "/update"));
        }
    }

    class SetupWizard : Form
    {
        private readonly Panel _header;
        private readonly Label _hdrTitle;
        private readonly Label _hdrSub;
        private readonly Panel _body;
        private readonly Panel _footer;
        private readonly Button _backBtn;
        private readonly Button _nextBtn;
        private readonly Button _cancelBtn;

        private readonly Panel _pWelcome;
        private readonly Panel _pLocation;
        private readonly Panel _pProgress;
        private readonly Panel _pDone;

        private readonly TextBox _pathBox;
        private readonly Label _spaceLabel;
        private readonly Label _existingLabel;
        private readonly CheckBox _chkDesktop;
        private readonly CheckBox _chkStartMenu;

        private readonly ProgressBar _progressBar;
        private readonly Label _progressText;

        private readonly Label _doneDesc;
        private readonly CheckBox _chkLaunch;

        private int _step = 0;
        private string _installedExe = "";
        private string _installedDir = "";

        public SetupWizard(bool update)
        {
            this.Text = "Cài đặt - Quản lý nhân sự";
            this.ClientSize = new Size(540, 400);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            try { this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // Header
            _header = new Panel();
            _header.Dock = DockStyle.Top;
            _header.Height = 82;
            _header.BackColor = Color.FromArgb(37, 99, 235);
            this.Controls.Add(_header);

            PictureBox pic = new PictureBox();
            pic.Size = new Size(46, 46);
            pic.Location = new Point(24, 18);
            pic.SizeMode = PictureBoxSizeMode.Zoom;
            try { if (this.Icon != null) pic.Image = this.Icon.ToBitmap(); } catch { }
            _header.Controls.Add(pic);

            _hdrTitle = new Label();
            _hdrTitle.Font = new Font("Segoe UI", 14.5f, FontStyle.Bold);
            _hdrTitle.ForeColor = Color.White;
            _hdrTitle.Location = new Point(82, 16);
            _hdrTitle.Size = new Size(430, 28);
            _header.Controls.Add(_hdrTitle);

            _hdrSub = new Label();
            _hdrSub.Font = new Font("Segoe UI", 9.2f, FontStyle.Regular);
            _hdrSub.ForeColor = Color.FromArgb(219, 234, 254);
            _hdrSub.Location = new Point(83, 46);
            _hdrSub.Size = new Size(430, 22);
            _header.Controls.Add(_hdrSub);

            // Footer
            _footer = new Panel();
            _footer.Dock = DockStyle.Bottom;
            _footer.Height = 62;
            _footer.BackColor = Color.FromArgb(248, 250, 252);
            _footer.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Color.FromArgb(229, 231, 235))) { e.Graphics.DrawLine(p, 0, 0, _footer.Width, 0); }
            };
            this.Controls.Add(_footer);

            _backBtn = MakeButton("← Quay lại", 196, 13, 102, 36, false);
            _backBtn.Click += delegate { if (_step == 1) ShowStep(0); };
            _footer.Controls.Add(_backBtn);

            _nextBtn = MakeButton("Tiếp tục →", 306, 13, 114, 36, true);
            _nextBtn.Click += OnNextClick;
            _footer.Controls.Add(_nextBtn);

            _cancelBtn = MakeButton("Hủy", 428, 13, 88, 36, false);
            _cancelBtn.Click += delegate { this.Close(); };
            _footer.Controls.Add(_cancelBtn);

            // Body
            _body = new Panel();
            _body.Dock = DockStyle.Fill;
            _body.BackColor = Color.White;
            this.Controls.Add(_body);
            _body.BringToFront();

            // Step 0: Welcome
            _pWelcome = new Panel();
            _pWelcome.Dock = DockStyle.Fill;
            _body.Controls.Add(_pWelcome);

            Label wTitle = new Label();
            wTitle.Text = "Chào mừng đến với trình cài đặt\nQuản lý nhân sự";
            wTitle.Font = new Font("Segoe UI", 14.5f, FontStyle.Bold);
            wTitle.ForeColor = Color.FromArgb(17, 24, 39);
            wTitle.Location = new Point(28, 28);
            wTitle.Size = new Size(480, 56);
            _pWelcome.Controls.Add(wTitle);

            Label wBody = new Label();
            wBody.Text =
                "Trình cài đặt sẽ đưa ứng dụng Quản lý nhân sự vào thư mục bạn chọn trên máy tính.\n\n" +
                "  ✓  Đủ 19 cột thông tin nhân sự, tự tính thâm niên & tăng lương BHXH\n" +
                "  ✓  Lưu ảnh nhân viên trực tiếp trên ổ đĩa (không giới hạn 5 MB)\n" +
                "  ✓  Tự động sao lưu dự phòng mỗi ngày & xuất Excel dễ dàng\n" +
                "  ✓  Không cần cài đặt thêm bất kỳ phần mềm phụ nào\n\n" +
                "Bấm \"Tiếp tục\" để chọn thư mục cài đặt.";
            wBody.ForeColor = Color.FromArgb(55, 65, 81);
            wBody.Location = new Point(28, 94);
            wBody.Size = new Size(484, 150);
            _pWelcome.Controls.Add(wBody);

            // Step 1: Choose install location & shortcuts
            _pLocation = new Panel();
            _pLocation.Dock = DockStyle.Fill;
            _body.Controls.Add(_pLocation);

            Label lTitle = new Label();
            lTitle.Text = "Chọn thư mục cài đặt:";
            lTitle.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            lTitle.ForeColor = Color.FromArgb(17, 24, 39);
            lTitle.Location = new Point(28, 22);
            lTitle.Size = new Size(480, 22);
            _pLocation.Controls.Add(lTitle);

            _pathBox = new TextBox();
            _pathBox.Text = @"C:\QuanLyNhanSu";
            _pathBox.Font = new Font("Segoe UI", 10f, FontStyle.Regular);
            _pathBox.Location = new Point(28, 49);
            _pathBox.Size = new Size(376, 28);
            _pathBox.TextChanged += delegate { UpdateLocationInfo(); };
            _pLocation.Controls.Add(_pathBox);

            Button browseBtn = MakeButton("Duyệt...", 412, 47, 100, 30, false);
            browseBtn.Click += OnBrowse;
            _pLocation.Controls.Add(browseBtn);

            _spaceLabel = new Label();
            _spaceLabel.ForeColor = Color.FromArgb(107, 114, 128);
            _spaceLabel.Font = new Font("Segoe UI", 8.8f, FontStyle.Regular);
            _spaceLabel.Location = new Point(28, 82);
            _spaceLabel.Size = new Size(484, 20);
            _pLocation.Controls.Add(_spaceLabel);

            _existingLabel = new Label();
            _existingLabel.Font = new Font("Segoe UI", 8.8f, FontStyle.Regular);
            _existingLabel.Location = new Point(28, 104);
            _existingLabel.Size = new Size(484, 22);
            _pLocation.Controls.Add(_existingLabel);

            Label lHint = new Label();
            lHint.Text = "Ứng dụng và toàn bộ dữ liệu (hồ sơ, ảnh, bản sao lưu) sẽ được đặt gọn trong thư mục bạn chọn ở trên.";
            lHint.ForeColor = Color.FromArgb(75, 85, 99);
            lHint.BackColor = Color.FromArgb(248, 250, 252);
            lHint.BorderStyle = BorderStyle.FixedSingle;
            lHint.Padding = new Padding(10, 8, 10, 8);
            lHint.Font = new Font("Segoe UI", 8.8f, FontStyle.Regular);
            lHint.Location = new Point(28, 132);
            lHint.Size = new Size(484, 48);
            _pLocation.Controls.Add(lHint);

            _chkDesktop = new CheckBox();
            _chkDesktop.Text = "Tạo biểu tượng ngoài màn hình chính (Desktop)";
            _chkDesktop.Checked = true;
            _chkDesktop.Location = new Point(30, 192);
            _chkDesktop.Size = new Size(480, 24);
            _pLocation.Controls.Add(_chkDesktop);

            _chkStartMenu = new CheckBox();
            _chkStartMenu.Text = "Tạo lối tắt trong Start Menu";
            _chkStartMenu.Checked = true;
            _chkStartMenu.Location = new Point(30, 218);
            _chkStartMenu.Size = new Size(480, 24);
            _pLocation.Controls.Add(_chkStartMenu);

            // Step 2: Progress
            _pProgress = new Panel();
            _pProgress.Dock = DockStyle.Fill;
            _body.Controls.Add(_pProgress);

            _progressText = new Label();
            _progressText.Text = "Đang chuẩn bị cài đặt...";
            _progressText.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            _progressText.ForeColor = Color.FromArgb(17, 24, 39);
            _progressText.Location = new Point(28, 84);
            _progressText.Size = new Size(484, 26);
            _pProgress.Controls.Add(_progressText);

            _progressBar = new ProgressBar();
            _progressBar.Location = new Point(28, 118);
            _progressBar.Size = new Size(484, 26);
            _progressBar.Minimum = 0;
            _progressBar.Maximum = 100;
            _pProgress.Controls.Add(_progressBar);

            // Step 3: Done
            _pDone = new Panel();
            _pDone.Dock = DockStyle.Fill;
            _body.Controls.Add(_pDone);

            Label dTitle = new Label();
            dTitle.Text = "Cài đặt hoàn tất!";
            dTitle.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
            dTitle.ForeColor = Color.FromArgb(5, 150, 105);
            dTitle.Location = new Point(28, 34);
            dTitle.Size = new Size(480, 34);
            _pDone.Controls.Add(dTitle);

            _doneDesc = new Label();
            _doneDesc.ForeColor = Color.FromArgb(55, 65, 81);
            _doneDesc.Location = new Point(28, 78);
            _doneDesc.Size = new Size(484, 88);
            _pDone.Controls.Add(_doneDesc);

            _chkLaunch = new CheckBox();
            _chkLaunch.Text = "Mở ứng dụng Quản lý nhân sự ngay bây giờ";
            _chkLaunch.Checked = true;
            _chkLaunch.Font = new Font("Segoe UI", 9.8f, FontStyle.Bold);
            _chkLaunch.Location = new Point(28, 180);
            _chkLaunch.Size = new Size(480, 26);
            _pDone.Controls.Add(_chkLaunch);

            UpdateLocationInfo();
            ShowStep(0);

            if (update) this.Shown += delegate
            {
                // Ưu tiên cài đúng vào thư mục của app đang mở
                string dir = RunningAppDir() ?? Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Uninstall\QuanLyNhanSu", "InstallLocation", null) as string;
                if (dir == null) return;
                _pathBox.Text = dir;
                _chkDesktop.Checked = false;
                _chkStartMenu.Checked = false;
                RunInstall();
                if (_step == 3) OnNextClick(this, EventArgs.Empty);
            };
        }

        private static string RunningAppDir()
        {
            foreach (Process p in Process.GetProcessesByName("QuanLyNhanSu"))
            {
                try { return Path.GetDirectoryName(p.MainModule.FileName); } catch { }
            }
            return null;
        }

        private Button MakeButton(string text, int x, int y, int w, int h, bool primary)
        {
            Button b = new Button();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            b.Cursor = Cursors.Hand;
            b.FlatStyle = FlatStyle.Flat;
            if (primary)
            {
                b.BackColor = Color.FromArgb(37, 99, 235);
                b.ForeColor = Color.White;
                b.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                b.FlatAppearance.BorderSize = 0;
            }
            else
            {
                b.BackColor = Color.White;
                b.ForeColor = Color.FromArgb(55, 65, 81);
                b.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219);
            }
            return b;
        }

        private void ShowStep(int step)
        {
            _step = step;
            _pWelcome.Visible = (step == 0);
            _pLocation.Visible = (step == 1);
            _pProgress.Visible = (step == 2);
            _pDone.Visible = (step == 3);

            if (step == 0)
            {
                _hdrTitle.Text = "Cài đặt Quản lý nhân sự";
                _hdrSub.Text = "Bước 1 / 3  •  Giới thiệu";
                _backBtn.Visible = false;
                _nextBtn.Text = "Tiếp tục →";
                _nextBtn.Enabled = true;
                _cancelBtn.Visible = true;
                _cancelBtn.Enabled = true;
            }
            else if (step == 1)
            {
                _hdrTitle.Text = "Chọn nơi cài đặt";
                _hdrSub.Text = "Bước 2 / 3  •  Thư mục & biểu tượng lối tắt";
                _backBtn.Visible = true;
                _backBtn.Enabled = true;
                _nextBtn.Text = "Cài đặt";
                _nextBtn.Enabled = true;
                _cancelBtn.Visible = true;
                _cancelBtn.Enabled = true;
            }
            else if (step == 2)
            {
                _hdrTitle.Text = "Đang cài đặt...";
                _hdrSub.Text = "Bước 3 / 3  •  Vui lòng chờ trong giây lát";
                _backBtn.Enabled = false;
                _nextBtn.Enabled = false;
                _cancelBtn.Enabled = false;
            }
            else if (step == 3)
            {
                _hdrTitle.Text = "Cài đặt thành công";
                _hdrSub.Text = "Ứng dụng đã sẵn sàng sử dụng";
                _backBtn.Visible = false;
                _cancelBtn.Visible = false;
                _nextBtn.Text = "Hoàn tất";
                _nextBtn.Enabled = true;
                _nextBtn.Location = new Point(402, 13);
            }
        }

        private void UpdateLocationInfo()
        {
            string p = _pathBox.Text.Trim();
            try
            {
                string root = Path.GetPathRoot(p);
                if (!string.IsNullOrEmpty(root))
                {
                    DriveInfo di = new DriveInfo(root);
                    if (di.IsReady)
                    {
                        double gb = di.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
                        _spaceLabel.Text = string.Format("Dung lượng trống trên ổ {0}: {1:0.0} GB  (ứng dụng chỉ cần ~1 MB)", root.TrimEnd('\\'), gb);
                    }
                    else { _spaceLabel.Text = ""; }
                }
                else { _spaceLabel.Text = ""; }

                if (File.Exists(Path.Combine(p, "data.json")))
                {
                    _existingLabel.ForeColor = Color.FromArgb(5, 150, 105);
                    _existingLabel.Text = "✓ Phát hiện dữ liệu cũ — cài đè sẽ giữ nguyên toàn bộ hồ sơ & ảnh.";
                }
                else
                {
                    _existingLabel.ForeColor = Color.FromArgb(107, 114, 128);
                    _existingLabel.Text = "Thư mục trên sẽ được tự động tạo khi bấm Cài đặt.";
                }
            }
            catch
            {
                _spaceLabel.Text = "";
                _existingLabel.Text = "";
            }
        }

        private void OnBrowse(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Chọn thư mục cài đặt Quản lý nhân sự";
                fbd.SelectedPath = _pathBox.Text;
                if (fbd.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(fbd.SelectedPath))
                {
                    string sel = fbd.SelectedPath.TrimEnd(Path.DirectorySeparatorChar);
                    if (!string.Equals(Path.GetFileName(sel), "QuanLyNhanSu", StringComparison.OrdinalIgnoreCase))
                    {
                        sel = Path.Combine(sel, "QuanLyNhanSu");
                    }
                    _pathBox.Text = sel;
                }
            }
        }

        private void OnNextClick(object sender, EventArgs e)
        {
            if (_step == 0) ShowStep(1);
            else if (_step == 1) RunInstall();
            else if (_step == 3)
            {
                if (_chkLaunch.Checked && File.Exists(_installedExe))
                {
                    try { Process.Start(new ProcessStartInfo(_installedExe) { WorkingDirectory = _installedDir, UseShellExecute = true }); } catch { }
                }
                this.Close();
            }
        }

        private void SetProgress(int pct, string msg)
        {
            _progressBar.Value = pct;
            _progressText.Text = msg;
            Application.DoEvents();
        }

        private void RunInstall()
        {
            string targetDir = _pathBox.Text.Trim();
            if (string.IsNullOrEmpty(targetDir))
            {
                MessageBox.Show("Vui lòng chọn thư mục cài đặt.", "Quản lý nhân sự", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ShowStep(2);
            try
            {
                SetProgress(15, "Đang tạo thư mục cài đặt...");
                foreach (Process pr in Process.GetProcessesByName("QuanLyNhanSu"))
                {
                    try { pr.Kill(); pr.WaitForExit(2000); } catch { }
                }
                Directory.CreateDirectory(targetDir);
                Directory.CreateDirectory(Path.Combine(targetDir, "images"));
                Directory.CreateDirectory(Path.Combine(targetDir, "backups"));
                Thread.Sleep(120);

                SetProgress(45, "Đang giải nén ứng dụng...");
                string appExe = Path.Combine(targetDir, "QuanLyNhanSu.exe");
                string uninstallExe = Path.Combine(targetDir, "GoCaiDat.exe");
                string iconFile = Path.Combine(targetDir, "app.ico");
                ExtractResource("QuanLyNhanSu.exe", appExe);
                ExtractResource("GoCaiDat.exe", uninstallExe);
                ExtractResource("app.ico", iconFile);
                Thread.Sleep(120);

                SetProgress(72, "Đang tạo biểu tượng lối tắt...");
                if (_chkDesktop.Checked)
                {
                    CreateShortcut(
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Quản lý nhân sự.lnk"),
                        appExe, targetDir, iconFile, "Phần mềm Quản lý nhân sự"
                    );
                }
                if (_chkStartMenu.Checked)
                {
                    string menuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Quản lý nhân sự");
                    Directory.CreateDirectory(menuDir);
                    CreateShortcut(Path.Combine(menuDir, "Quản lý nhân sự.lnk"), appExe, targetDir, iconFile, "Phần mềm Quản lý nhân sự");
                    CreateShortcut(Path.Combine(menuDir, "Gỡ cài đặt.lnk"), uninstallExe, targetDir, iconFile, "Gỡ cài đặt Quản lý nhân sự");
                }
                Thread.Sleep(100);

                SetProgress(90, "Đang đăng ký với Windows...");
                RegisterUninstall(targetDir, uninstallExe, iconFile);
                Thread.Sleep(120);

                SetProgress(100, "Hoàn tất!");
                _installedDir = targetDir;
                _installedExe = appExe;
                _doneDesc.Text =
                    "Ứng dụng đã được cài đặt thành công vào:\n" + targetDir + "\n\n" +
                    "Toàn bộ hồ sơ nhân sự, ảnh (images\\) và bản sao lưu (backups\\) sẽ nằm gọn ngay trong thư mục này.\n" +
                    "Bạn có thể mở app từ biểu tượng \"Quản lý nhân sự\" ngoài màn hình Desktop hoặc Start Menu.";
                ShowStep(3);
            }
            catch (Exception ex)
            {
                ShowStep(1);
                MessageBox.Show(
                    "Không thể cài đặt vào thư mục này:\n" + ex.Message +
                    "\n\nHãy chọn một thư mục khác (ví dụ C:\\QuanLyNhanSu hoặc D:\\QuanLyNhanSu).",
                    "Lỗi cài đặt",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private void RegisterUninstall(string installDir, string uninstallExe, string iconFile)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\QuanLyNhanSu"))
                {
                    if (key == null) return;
                    key.SetValue("DisplayName", "Quản lý nhân sự");
                    key.SetValue("DisplayVersion", "1.0");
                    key.SetValue("Publisher", "Quản lý nhân sự");
                    key.SetValue("InstallLocation", installDir);
                    key.SetValue("DisplayIcon", iconFile);
                    key.SetValue("UninstallString", "\"" + uninstallExe + "\"");
                    key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                }
            }
            catch { }
        }

        private void ExtractResource(string resName, string destPath)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resName))
            {
                if (s == null) throw new InvalidOperationException("Thiếu tệp nhúng: " + resName);
                using (FileStream fs = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None)) { s.CopyTo(fs); }
            }
        }

        private void CreateShortcut(string lnkPath, string targetPath, string workingDir, string iconPath, string desc)
        {
            try
            {
                Type st = Type.GetTypeFromProgID("WScript.Shell"); if (st == null) return;
                object shell = Activator.CreateInstance(st);
                object sc = st.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                Type t = sc.GetType();
                t.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { targetPath });
                t.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { workingDir });
                t.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { desc });
                if (File.Exists(iconPath)) t.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { iconPath + ",0" });
                t.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
            }
            catch { }
        }
    }
}
