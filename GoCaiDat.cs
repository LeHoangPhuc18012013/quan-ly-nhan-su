using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

static class Uninstall
{
    [STAThread]
    static void Main()
    {
        string title = "Gỡ cài đặt Quản lý nhân sự";
        string dir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        if (MessageBox.Show("Bạn có chắc muốn gỡ ứng dụng Quản lý nhân sự?", title,
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        bool wipe = MessageBox.Show("Xóa luôn DỮ LIỆU nhân sự (hồ sơ, ảnh, bản sao lưu)?\n\nChọn \"No\" để giữ lại.", title,
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

        foreach (Process p in Process.GetProcessesByName("QuanLyNhanSu"))
        {
            try { p.Kill(); p.WaitForExit(3000); } catch { }
        }

        TryDelete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Quản lý nhân sự.lnk"));
        string menu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Quản lý nhân sự");
        TryDelete(Path.Combine(menu, "Quản lý nhân sự.lnk"));
        TryDelete(Path.Combine(menu, "Gỡ cài đặt.lnk"));
        try { Directory.Delete(menu); } catch { }

        try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\QuanLyNhanSu", false); } catch { }

        TryDelete(Path.Combine(dir, "QuanLyNhanSu.exe"));
        TryDelete(Path.Combine(dir, "app.ico"));
        if (wipe)
        {
            TryDelete(Path.Combine(dir, "data.json"));
            TryDelete(Path.Combine(dir, "data.json.tmp"));
            try { Directory.Delete(Path.Combine(dir, "images"), true); } catch { }
            try { Directory.Delete(Path.Combine(dir, "backups"), true); } catch { }
        }

        MessageBox.Show("Đã gỡ cài đặt." + (wipe ? "" : "\nDữ liệu vẫn nằm tại:\n" + dir), title);

        // File đang chạy không tự xóa được, nên nhờ cmd xóa sau vài giây.
        // rmdir không có /s: chỉ xóa thư mục khi đã trống.
        ProcessStartInfo si = new ProcessStartInfo("cmd.exe",
            "/c ping 127.0.0.1 -n 3 >nul & del /f /q \"" + Application.ExecutablePath + "\" & rmdir \"" + dir + "\\images\" \"" + dir + "\\backups\" & rmdir \"" + dir + "\"");
        si.CreateNoWindow = true;
        si.UseShellExecute = false;
        si.WorkingDirectory = Path.GetTempPath();
        Process.Start(si);
    }

    static void TryDelete(string f)
    {
        try { if (File.Exists(f)) File.Delete(f); } catch { }
    }
}
