using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace QuanLyNhanSuApp
{
    static class Program
    {
        private static Mutex _mutex;

        [STAThread]
        static void Main()
        {
            bool createdNew;
            _mutex = new Mutex(true, "QuanLyNhanSuMomApp_SingleInstance_v1", out createdNew);
            if (!createdNew)
            {
                MessageBox.Show(
                    "Ứng dụng Quản lý nhân sự đang chạy rồi!\nHãy kiểm tra thanh tác vụ (Taskbar) ở phía dưới màn hình.",
                    "Quản lý nhân sự",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string storageDir = InitializeStorageDir();
            LocalServer server = new LocalServer(storageDir);
            try { server.Start(); }
            catch (Exception ex)
            {
                MessageBox.Show("Không khởi động được ứng dụng:\n" + ex.Message, "Quản lý nhân sự", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            ControlForm form = new ControlForm(server, storageDir);
            Application.Run(form);

            server.Stop();
            GC.KeepAlive(_mutex);
        }

        private static string InitializeStorageDir()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (TryEnsureDir(baseDir)) return baseDir;

            string fallback = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "QuanLyNhanSu"
            );
            TryEnsureDir(fallback);
            return fallback;
        }

        private static bool TryEnsureDir(string baseDir)
        {
            try
            {
                Directory.CreateDirectory(baseDir);
                Directory.CreateDirectory(Path.Combine(baseDir, "images"));
                Directory.CreateDirectory(Path.Combine(baseDir, "backups"));
                string testFile = Path.Combine(baseDir, ".write_test");
                File.WriteAllText(testFile, "ok", Encoding.UTF8);
                File.Delete(testFile);
                return true;
            }
            catch { return false; }
        }
    }

    class ControlForm : Form
    {
        private readonly LocalServer _server;
        private readonly Label _statusLabel;
        private readonly System.Windows.Forms.Timer _refreshTimer;

        public ControlForm(LocalServer server, string storageDir)
        {
            _server = server;

            this.Text = "Quản lý nhân sự";
            this.ClientSize = new Size(420, 224);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            try { this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Label titleLabel = new Label();
            titleLabel.Text = "Quản lý nhân sự";
            titleLabel.Font = new Font("Segoe UI", 15f, FontStyle.Bold);
            titleLabel.ForeColor = Color.FromArgb(17, 24, 39);
            titleLabel.Location = new Point(22, 18);
            titleLabel.Size = new Size(376, 30);
            this.Controls.Add(titleLabel);

            Label folderLabel = new Label();
            folderLabel.Text = "Thư mục cài đặt & dữ liệu: " + storageDir;
            folderLabel.ForeColor = Color.FromArgb(75, 85, 99);
            folderLabel.Location = new Point(23, 52);
            folderLabel.Size = new Size(376, 22);
            this.Controls.Add(folderLabel);

            _statusLabel = new Label();
            _statusLabel.ForeColor = Color.FromArgb(5, 150, 105);
            _statusLabel.Location = new Point(23, 76);
            _statusLabel.Size = new Size(376, 22);
            this.Controls.Add(_statusLabel);

            Label hintLabel = new Label();
            hintLabel.Text = "Giữ cửa sổ này mở khi sử dụng. Toàn bộ hồ sơ & ảnh được lưu trực tiếp vào thư mục cài đặt (không giới hạn bộ nhớ trình duyệt).";
            hintLabel.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            hintLabel.ForeColor = Color.FromArgb(107, 114, 128);
            hintLabel.Location = new Point(23, 102);
            hintLabel.Size = new Size(376, 36);
            this.Controls.Add(hintLabel);

            Button openUiBtn = new Button();
            openUiBtn.Text = "Mở giao diện";
            openUiBtn.BackColor = Color.FromArgb(37, 99, 235);
            openUiBtn.ForeColor = Color.White;
            openUiBtn.FlatStyle = FlatStyle.Flat;
            openUiBtn.FlatAppearance.BorderSize = 0;
            openUiBtn.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            openUiBtn.Location = new Point(23, 152);
            openUiBtn.Size = new Size(126, 40);
            openUiBtn.Cursor = Cursors.Hand;
            openUiBtn.Click += delegate { _server.OpenAppWindow(); };
            this.Controls.Add(openUiBtn);

            Button openFolderBtn = new Button();
            openFolderBtn.Text = "Mở thư mục";
            openFolderBtn.BackColor = Color.FromArgb(248, 250, 252);
            openFolderBtn.ForeColor = Color.FromArgb(17, 24, 39);
            openFolderBtn.FlatStyle = FlatStyle.Flat;
            openFolderBtn.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219);
            openFolderBtn.Location = new Point(159, 152);
            openFolderBtn.Size = new Size(126, 40);
            openFolderBtn.Cursor = Cursors.Hand;
            openFolderBtn.Click += delegate { _server.OpenStorageFolder(); };
            this.Controls.Add(openFolderBtn);

            Button exitBtn = new Button();
            exitBtn.Text = "Thoát";
            exitBtn.BackColor = Color.White;
            exitBtn.ForeColor = Color.FromArgb(220, 38, 38);
            exitBtn.FlatStyle = FlatStyle.Flat;
            exitBtn.FlatAppearance.BorderColor = Color.FromArgb(254, 202, 202);
            exitBtn.Location = new Point(295, 152);
            exitBtn.Size = new Size(102, 40);
            exitBtn.Cursor = Cursors.Hand;
            exitBtn.Click += delegate { this.Close(); };
            this.Controls.Add(exitBtn);

            UpdateStats();
            _refreshTimer = new System.Windows.Forms.Timer();
            _refreshTimer.Interval = 3000;
            _refreshTimer.Tick += delegate { UpdateStats(); };
            _refreshTimer.Start();

            this.Shown += delegate { _server.OpenAppWindow(); };
            this.FormClosing += delegate { _refreshTimer.Stop(); };
        }

        private void UpdateStats()
        {
            _statusLabel.Text = string.Format("Đang chạy  •  {0} hồ sơ  •  {1} ảnh đã lưu", _server.GetProfileCount(), _server.GetImageCount());
        }
    }

    class LocalServer
    {
        private readonly string _storageDir;
        private readonly string _imagesDir;
        private readonly string _backupsDir;
        private readonly string _dataFile;
        private readonly byte[] _indexHtmlBytes;
        private readonly object _dataLock = new object();
        private readonly Regex _safeFilenameRegex = new Regex("^[a-zA-Z0-9._-]+$", RegexOptions.Compiled);
        private readonly Regex _safeIdRegex = new Regex("[^a-zA-Z0-9_-]", RegexOptions.Compiled);

        private TcpListener _listener;
        private Thread _acceptThread;
        private volatile bool _running;
        private int _port;

        public LocalServer(string storageDir)
        {
            _storageDir = storageDir;
            _imagesDir = Path.Combine(storageDir, "images");
            _backupsDir = Path.Combine(storageDir, "backups");
            _dataFile = Path.Combine(storageDir, "data.json");
            Directory.CreateDirectory(_storageDir);
            Directory.CreateDirectory(_imagesDir);
            Directory.CreateDirectory(_backupsDir);
            _indexHtmlBytes = LoadEmbeddedIndexHtml();
        }

        private byte[] LoadEmbeddedIndexHtml()
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream("index.html"))
            {
                if (s != null)
                {
                    using (MemoryStream ms = new MemoryStream()) { s.CopyTo(ms); return ms.ToArray(); }
                }
            }
            return Encoding.UTF8.GetBytes("<html><body><h1>Missing index.html</h1></body></html>");
        }

        public void Start()
        {
            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start();
            _port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            _running = true;
            _acceptThread = new Thread(AcceptLoop);
            _acceptThread.IsBackground = true;
            _acceptThread.Start();
        }

        public void Stop()
        {
            _running = false;
            try { if (_listener != null) _listener.Stop(); } catch { }
        }

        public void OpenAppWindow()
        {
            string url = "http://127.0.0.1:" + _port + "/";
            string[] candidates = new string[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Google\Chrome\Application\chrome.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Google\Chrome\Application\chrome.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Google\Chrome\Application\chrome.exe")
            };
            foreach (string exe in candidates)
            {
                try
                {
                    if (File.Exists(exe))
                    {
                        Process.Start(new ProcessStartInfo(exe, "--app=" + url + " --window-size=1280,820") { UseShellExecute = false });
                        return;
                    }
                }
                catch { }
            }
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
        }

        public void OpenStorageFolder()
        {
            try { Directory.CreateDirectory(_storageDir); Process.Start("explorer.exe", _storageDir); } catch { }
        }

        public int GetProfileCount()
        {
            lock (_dataLock)
            {
                try
                {
                    if (!File.Exists(_dataFile)) return 0;
                    Dictionary<string, object> dict = CreateSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(_dataFile, Encoding.UTF8));
                    if (dict != null && dict.ContainsKey("profiles"))
                    {
                        ArrayList arr = dict["profiles"] as ArrayList;
                        if (arr != null) return arr.Count;
                    }
                }
                catch { }
                return 0;
            }
        }

        public int GetImageCount()
        {
            try { return Directory.Exists(_imagesDir) ? Directory.GetFiles(_imagesDir).Length : 0; }
            catch { return 0; }
        }

        private JavaScriptSerializer CreateSerializer()
        {
            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;
            return ser;
        }

        private void AcceptLoop()
        {
            while (_running)
            {
                try { TcpClient client = _listener.AcceptTcpClient(); ThreadPool.QueueUserWorkItem(HandleClient, client); }
                catch { if (!_running) break; }
            }
        }

        private void HandleClient(object state)
        {
            using (TcpClient client = (TcpClient)state)
            {
                client.ReceiveTimeout = 30000;
                client.SendTimeout = 30000;
                try
                {
                    using (NetworkStream stream = client.GetStream())
                    {
                        HttpRequest req = ReadHttpRequest(stream);
                        if (req != null) RouteRequest(stream, req);
                    }
                }
                catch { }
            }
        }

        private class HttpRequest { public string Method; public string Path; public string Query; public byte[] Body; }

        private HttpRequest ReadHttpRequest(NetworkStream stream)
        {
            List<byte> headerBytes = new List<byte>(1024);
            byte[] one = new byte[1];
            int match = 0;
            while (headerBytes.Count < 65536)
            {
                if (stream.Read(one, 0, 1) <= 0) return null;
                byte b = one[0];
                headerBytes.Add(b);
                if ((match == 0 || match == 2) && b == '\r') match++;
                else if ((match == 1 || match == 3) && b == '\n') match++;
                else match = (b == '\r') ? 1 : 0;
                if (match == 4) break;
            }
            if (match != 4) return null;

            string[] lines = Encoding.ASCII.GetString(headerBytes.ToArray()).Split(new string[] { "\r\n" }, StringSplitOptions.None);
            if (lines.Length == 0) return null;
            string[] reqLine = lines[0].Split(' ');
            if (reqLine.Length < 2) return null;

            string method = reqLine[0].ToUpperInvariant();
            string rawTarget = reqLine[1];
            string path = rawTarget, query = "";
            int qIdx = rawTarget.IndexOf('?');
            if (qIdx >= 0) { path = rawTarget.Substring(0, qIdx); query = rawTarget.Substring(qIdx + 1); }

            int contentLength = 0; bool expectContinue = false; bool isChunked = false;
            for (int i = 1; i < lines.Length; i++)
            {
                if (lines[i].Length == 0) break;
                int colon = lines[i].IndexOf(':'); if (colon <= 0) continue;
                string k = lines[i].Substring(0, colon).Trim().ToLowerInvariant();
                string v = lines[i].Substring(colon + 1).Trim();
                if (k == "content-length") int.TryParse(v, out contentLength);
                else if (k == "expect" && v.ToLowerInvariant().Contains("100-continue")) expectContinue = true;
                else if (k == "transfer-encoding" && v.ToLowerInvariant().Contains("chunked")) isChunked = true;
            }
            if (expectContinue) { byte[] c = Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n"); stream.Write(c, 0, c.Length); stream.Flush(); }

            byte[] body = new byte[0];
            if (isChunked) body = ReadChunkedBody(stream);
            else if (contentLength > 0 && contentLength <= 134217728)
            {
                body = new byte[contentLength];
                int off = 0;
                while (off < contentLength) { int r = stream.Read(body, off, contentLength - off); if (r <= 0) break; off += r; }
            }

            HttpRequest req = new HttpRequest();
            req.Method = method; req.Path = path; req.Query = query; req.Body = body;
            return req;
        }

        private byte[] ReadChunkedBody(NetworkStream stream)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                while (true)
                {
                    string sl = ReadLineAscii(stream); if (sl == null) break;
                    int semi = sl.IndexOf(';'); if (semi >= 0) sl = sl.Substring(0, semi);
                    int size;
                    if (!int.TryParse(sl.Trim(), System.Globalization.NumberStyles.HexNumber, null, out size) || size <= 0) break;
                    byte[] buf = new byte[size]; int off = 0;
                    while (off < size) { int n = stream.Read(buf, off, size - off); if (n <= 0) break; off += n; }
                    ms.Write(buf, 0, off); ReadLineAscii(stream);
                }
                return ms.ToArray();
            }
        }

        private string ReadLineAscii(NetworkStream stream)
        {
            List<byte> bytes = new List<byte>(); byte[] one = new byte[1];
            while (bytes.Count < 8192) { if (stream.Read(one, 0, 1) <= 0) return null; if (one[0] == '\n') break; if (one[0] != '\r') bytes.Add(one[0]); }
            return Encoding.ASCII.GetString(bytes.ToArray());
        }

        private const string VERSION = "1.8";
        private const string UPDATE_URL = "https://github.com/LeHoangPhuc18012013/quan-ly-nhan-su/releases/latest/download/";

        private void Update(NetworkStream stream, bool checkOnly)
        {
            Dictionary<string, object> r = new Dictionary<string, object>();
            string setup = null;
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
                using (WebClient wc = new WebClient())
                {
                    string latest = wc.DownloadString(UPDATE_URL + "version.txt").Trim('\uFEFF', '\u00EF', '\u00BB', '\u00BF', ' ', '\t', '\r', '\n');
                    if (new Version(latest) <= new Version(VERSION)) r["msg"] = "Đang dùng bản mới nhất (" + VERSION + ")";
                    else if (checkOnly) { r["newer"] = latest; }
                    else
                    {
                        string file = Path.Combine(Path.GetTempPath(), "CaiDat_QuanLyNhanSu.exe");
                        wc.DownloadFile(UPDATE_URL + "CaiDat_QuanLyNhanSu.exe", file);
                        setup = file;
                        r["updating"] = true;
                        r["msg"] = "Đang cập nhật, app sẽ tự mở lại";
                    }
                }
            }
            catch { r["msg"] = "Không cập nhật được, kiểm tra mạng"; }
            SendJson(stream, 200, r);
            if (setup != null) Process.Start(setup, "/update");
        }

        private void RouteRequest(NetworkStream stream, HttpRequest req)
        {
            if (req.Method == "POST" && req.Path == "/api/update") { Update(stream, req.Query == "check=1"); return; }
            if (req.Method == "GET" && (req.Path == "/" || req.Path == "/index.html"))
            {
                SendResponse(stream, 200, "OK", "text/html; charset=utf-8", _indexHtmlBytes, "no-store");
                return;
            }
            if (req.Method == "GET" && req.Path == "/favicon.ico")
            {
                SendResponse(stream, 204, "No Content", "text/plain", new byte[0], null);
                return;
            }
            if (req.Method == "GET" && req.Path == "/api/info")
            {
                Dictionary<string, object> info = new Dictionary<string, object>();
                info["storageDir"] = _storageDir;
                info["profileCount"] = GetProfileCount();
                info["imageCount"] = GetImageCount();
                SendJson(stream, 200, info);
                return;
            }
            if (req.Method == "GET" && req.Path == "/api/state")
            {
                string json = ReadStateJson(req.Query != null && req.Query.Contains("inline=1"));
                SendResponse(stream, 200, "OK", "application/json; charset=utf-8", Encoding.UTF8.GetBytes(json), "no-store");
                return;
            }
            if (req.Method == "POST" && req.Path == "/api/state")
            {
                try
                {
                    Dictionary<string, object> updated = SaveStateJson(Encoding.UTF8.GetString(req.Body));
                    Dictionary<string, object> resp = new Dictionary<string, object>();
                    resp["ok"] = true; resp["storageDir"] = _storageDir; resp["state"] = updated;
                    SendJson(stream, 200, resp);
                }
                catch (Exception ex)
                {
                    Dictionary<string, object> err = new Dictionary<string, object>();
                    err["ok"] = false; err["error"] = ex.Message;
                    SendJson(stream, 500, err);
                }
                return;
            }
            if (req.Method == "GET" && req.Path.StartsWith("/api/images/"))
            {
                string fn = Uri.UnescapeDataString(req.Path.Substring("/api/images/".Length));
                if (!_safeFilenameRegex.IsMatch(fn) || fn.Contains("..")) { SendResponse(stream, 400, "Bad Request", "text/plain", new byte[0], null); return; }
                string fp = Path.Combine(_imagesDir, fn);
                if (!File.Exists(fp)) { SendResponse(stream, 404, "Not Found", "text/plain", new byte[0], null); return; }
                SendResponse(stream, 200, "OK", GetMimeFromExt(Path.GetExtension(fn)), File.ReadAllBytes(fp), "public, max-age=86400");
                return;
            }
            if (req.Method == "GET" && req.Path == "/api/changed") { SendJson(stream, 200, CheckData()); return; }
            if (req.Method == "POST" && req.Path == "/api/backup")
            {
                try { lock (_dataLock) { BackupText("truoc-khi-lay", Encoding.UTF8.GetString(req.Body)); } SendJson(stream, 200, new Dictionary<string, object>()); }
                catch { SendJson(stream, 500, new Dictionary<string, object>()); }
                return;
            }
            if (req.Method == "POST" && req.Path == "/api/import")
            {
                try { ImportFound(); SendJson(stream, 200, new Dictionary<string, object>()); }
                catch { SendJson(stream, 500, new Dictionary<string, object>()); }
                return;
            }
            if (req.Method == "POST" && req.Path == "/api/open-folder")
            {
                OpenStorageFolder();
                Dictionary<string, object> ok = new Dictionary<string, object>(); ok["ok"] = true;
                SendJson(stream, 200, ok);
                return;
            }
            SendResponse(stream, 404, "Not Found", "text/plain", new byte[0], null);
        }

        private string _knownData; // nội dung data.json mà app đang mở

        private string ReadDataRaw()
        {
            try { return File.Exists(_dataFile) ? File.ReadAllText(_dataFile, Encoding.UTF8) : null; }
            catch { return null; }
        }

        private void BackupText(string prefix, string json)
        {
            Directory.CreateDirectory(_backupsDir);
            File.WriteAllText(Path.Combine(_backupsDir, prefix + "-" + DateTime.Now.ToString("yyyy-MM-dd-HHmmss-fff") + ".json"), json, new UTF8Encoding(false));
        }

        private string _found; // file dữ liệu tìm thấy trong thư mục con

        private int CountProfiles(string raw)
        {
            try
            {
                Dictionary<string, object> d = CreateSerializer().Deserialize<Dictionary<string, object>>(raw);
                ArrayList list = d != null && d.ContainsKey("profiles") ? d["profiles"] as ArrayList : null;
                return list == null ? 0 : list.Count;
            }
            catch { return 0; }
        }

        // Quét thư mục cài đặt và mọi thư mục con (trừ backups), lấy file mới nhất có hồ sơ
        private string FindData()
        {
            char[] seps = new char[] { '\\', '/' };
            bool driveRoot = Path.GetFullPath(_storageDir + Path.DirectorySeparatorChar).TrimEnd(seps) == Path.GetPathRoot(Path.GetFullPath(_storageDir + Path.DirectorySeparatorChar)).TrimEnd(seps);
            Queue<string> dirs = new Queue<string>();
            dirs.Enqueue(_storageDir + Path.DirectorySeparatorChar);
            string best = null; DateTime bestTime = DateTime.MinValue; int seen = 0;
            while (dirs.Count > 0 && seen++ < 3000)
            {
                string dir = dirs.Dequeue();
                try
                {
                    foreach (string f in Directory.GetFiles(dir, "*.json"))
                    {
                        string name = Path.GetFileName(f).ToLowerInvariant();
                        if (!name.StartsWith("data") && !name.StartsWith("sao-luu-nhan-su")) continue;
                        DateTime t = File.GetLastWriteTime(f);
                        if (t > bestTime && CountProfiles(File.ReadAllText(f, Encoding.UTF8)) > 0) { best = f; bestTime = t; }
                    }
                    if (driveRoot) break; // cài thẳng ở ổ đĩa thì không quét sâu
                    foreach (string sub in Directory.GetDirectories(dir))
                    {
                        if (string.Equals(Path.GetFileName(sub), "backups", StringComparison.OrdinalIgnoreCase)) continue;
                        if ((File.GetAttributes(sub) & FileAttributes.ReparsePoint) != 0 && Path.DirectorySeparatorChar == '/') continue;
                        dirs.Enqueue(sub);
                    }
                }
                catch { }
            }
            return best;
        }

        private void ImportFound()
        {
            lock (_dataLock)
            {
                if (_found == null) throw new InvalidOperationException("Không có file.");
                if (CountProfiles(ReadDataRaw() ?? "") > 0) throw new InvalidOperationException("Dữ liệu hiện tại không trống.");
                string raw = File.ReadAllText(_found, Encoding.UTF8);
                string images = Path.Combine(Path.GetDirectoryName(_found), "images");
                if (Directory.Exists(images))
                    foreach (string f in Directory.GetFiles(images))
                    {
                        string to = Path.Combine(_imagesDir, Path.GetFileName(f));
                        if (!File.Exists(to)) File.Copy(f, to);
                    }
                _knownData = ReadDataRaw();
                SaveStateJson(raw);
            }
        }

        private Dictionary<string, object> CheckData()
        {
            Dictionary<string, object> r = new Dictionary<string, object>();
            lock (_dataLock)
            {
                string raw = ReadDataRaw();
                int count = raw == null ? 0 : CountProfiles(raw);
                string file = _dataFile;
                if (count > 0)
                {
                    if (raw == _knownData) return r;
                    r["changed"] = true;
                }
                else
                {
                    _found = FindData();
                    if (_found == null) return r;
                    file = _found;
                    try { count = CountProfiles(File.ReadAllText(file, Encoding.UTF8)); } catch { return r; }
                    r["found"] = file;
                }
                r["count"] = count;
                r["time"] = File.GetLastWriteTime(file).ToString("HH:mm dd/MM/yyyy");
                return r;
            }
        }

        private string ReadStateJson(bool inlinePhotos)
        {
            lock (_dataLock)
            {
                if (!File.Exists(_dataFile)) return "{}";
                string raw = File.ReadAllText(_dataFile, Encoding.UTF8);
                if (!inlinePhotos) { _knownData = raw; return raw; }
                JavaScriptSerializer ser = CreateSerializer();
                Dictionary<string, object> dict = ser.Deserialize<Dictionary<string, object>>(raw);
                if (dict != null && dict.ContainsKey("profiles"))
                {
                    ArrayList profiles = dict["profiles"] as ArrayList;
                    if (profiles != null)
                    {
                        foreach (object item in profiles)
                        {
                            Dictionary<string, object> p = item as Dictionary<string, object>;
                            if (p == null || !p.ContainsKey("photo")) continue;
                            string photo = p["photo"] as string;
                            if (photo != null && photo.StartsWith("/api/images/"))
                            {
                                string fn = photo.Substring("/api/images/".Length);
                                if (_safeFilenameRegex.IsMatch(fn) && !fn.Contains(".."))
                                {
                                    string fp = Path.Combine(_imagesDir, fn);
                                    if (File.Exists(fp))
                                    {
                                        string ext = Path.GetExtension(fn).ToLowerInvariant();
                                        byte[] bytes = File.ReadAllBytes(fp);
                                        p["photo"] = (ext == ".svg")
                                            ? "data:image/svg+xml;charset=utf-8," + Uri.EscapeDataString(Encoding.UTF8.GetString(bytes))
                                            : "data:" + GetMimeFromExt(ext) + ";base64," + Convert.ToBase64String(bytes);
                                    }
                                }
                            }
                        }
                    }
                }
                return ser.Serialize(dict);
            }
        }

        private Dictionary<string, object> SaveStateJson(string bodyText)
        {
            lock (_dataLock)
            {
                Directory.CreateDirectory(_storageDir);
                Directory.CreateDirectory(_imagesDir);
                Directory.CreateDirectory(_backupsDir);

                JavaScriptSerializer ser = CreateSerializer();
                Dictionary<string, object> dict = ser.Deserialize<Dictionary<string, object>>(bodyText);
                if (dict == null) throw new InvalidOperationException("Dữ liệu không hợp lệ.");

                HashSet<string> keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (dict.ContainsKey("profiles"))
                {
                    ArrayList profiles = dict["profiles"] as ArrayList;
                    if (profiles != null)
                    {
                        foreach (object item in profiles)
                        {
                            Dictionary<string, object> p = item as Dictionary<string, object>;
                            if (p == null || !p.ContainsKey("photo")) continue;
                            string photo = p["photo"] as string;
                            if (string.IsNullOrEmpty(photo)) continue;
                            if (photo.StartsWith("data:image/"))
                            {
                                string pid = p.ContainsKey("id") ? (p["id"] as string) : "emp";
                                string saved = SaveDataUrlImage(pid, photo);
                                if (saved != null) { p["photo"] = "/api/images/" + saved; keep.Add(saved); }
                            }
                            else if (photo.StartsWith("/api/images/"))
                            {
                                string fn = photo.Substring("/api/images/".Length);
                                if (_safeFilenameRegex.IsMatch(fn) && !fn.Contains("..")) keep.Add(fn);
                            }
                        }
                    }
                }

                string onDisk = ReadDataRaw();
                if (onDisk != null && _knownData != null && onDisk != _knownData) BackupText("du-lieu-may-khac", onDisk);

                string tmp = _dataFile + ".tmp";
                File.WriteAllText(tmp, ser.Serialize(dict), new UTF8Encoding(false));
                if (File.Exists(_dataFile)) File.Delete(_dataFile);
                File.Move(tmp, _dataFile);
                _knownData = ReadDataRaw();

                File.Copy(_dataFile, Path.Combine(_backupsDir, "data-" + DateTime.Now.ToString("yyyy-MM-dd") + ".json"), true);

                return dict;
            }
        }

        private string SaveDataUrlImage(string profileId, string dataUrl)
        {
            int ci = dataUrl.IndexOf(','); if (ci <= 0) return null;
            string meta = dataUrl.Substring(5, ci - 5).ToLowerInvariant();
            string payload = dataUrl.Substring(ci + 1);
            string ext = ".jpg";
            if (meta.StartsWith("image/png")) ext = ".png";
            else if (meta.StartsWith("image/webp")) ext = ".webp";
            else if (meta.StartsWith("image/gif")) ext = ".gif";
            else if (meta.StartsWith("image/svg+xml")) ext = ".svg";

            byte[] bytes;
            if (meta.Contains(";base64")) bytes = Convert.FromBase64String(payload);
            else if (ext == ".svg") bytes = Encoding.UTF8.GetBytes(Uri.UnescapeDataString(payload));
            else return null;

            string safeId = _safeIdRegex.Replace(profileId ?? "emp", "");
            if (string.IsNullOrEmpty(safeId)) safeId = "emp";
            if (safeId.Length > 32) safeId = safeId.Substring(0, 32);

            string hashHex;
            using (SHA256 sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(bytes);
                StringBuilder sb = new StringBuilder(16);
                for (int i = 0; i < 8; i++) sb.Append(h[i].ToString("x2"));
                hashHex = sb.ToString();
            }
            string fn = safeId + "_" + hashHex + ext;
            string fp = Path.Combine(_imagesDir, fn);
            if (!File.Exists(fp)) File.WriteAllBytes(fp, bytes);
            return fn;
        }

        private string GetMimeFromExt(string ext)
        {
            string e = (ext ?? "").ToLowerInvariant();
            if (e == ".png") return "image/png";
            if (e == ".webp") return "image/webp";
            if (e == ".gif") return "image/gif";
            if (e == ".svg") return "image/svg+xml";
            return "image/jpeg";
        }

        private void SendJson(NetworkStream stream, int code, object obj)
        {
            SendResponse(stream, code, code >= 400 ? "Error" : "OK", "application/json; charset=utf-8", Encoding.UTF8.GetBytes(CreateSerializer().Serialize(obj)), "no-store");
        }

        private void SendResponse(NetworkStream stream, int code, string reason, string ct, byte[] body, string cc)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("HTTP/1.1 ").Append(code).Append(' ').Append(reason).Append("\r\n");
            sb.Append("Content-Type: ").Append(ct).Append("\r\n");
            sb.Append("Content-Length: ").Append(body.Length).Append("\r\n");
            if (!string.IsNullOrEmpty(cc)) sb.Append("Cache-Control: ").Append(cc).Append("\r\n");
            sb.Append("Connection: close\r\n\r\n");
            byte[] hb = Encoding.ASCII.GetBytes(sb.ToString());
            stream.Write(hb, 0, hb.Length);
            if (body.Length > 0) stream.Write(body, 0, body.Length);
            stream.Flush();
        }
    }
}
