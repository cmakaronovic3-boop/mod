using System;
using System.Diagnostics;
using System.IO;
using System.Text;

class Installer
{
    static int Main()
    {
        try { Console.OutputEncoding = Encoding.UTF8; } catch (Exception) { }
        int code;
        try { code = Run(); }
        catch (Exception e) { Console.WriteLine("Ошибка: " + e.Message); code = 1; }
        Console.WriteLine("Нажми Enter, чтобы закрыть.");
        Console.ReadLine();
        return code;
    }

    static int Run()
    {
        string apk = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "base.apk");
        if (!File.Exists(apk))
        {
            Console.WriteLine("Не найден base.apk. Положи его в одну папку с установщиком.");
            return 1;
        }

        string adb = FindAdb();
        if (adb == null)
        {
            Console.WriteLine("MuMu Player не найден. Открой MuMu и перетащи base.apk в его окно.");
            return 1;
        }

        StartServer(adb);
        string device = null;
        foreach (int port in new int[] { 16384, 7555 })
        {
            string address = "127.0.0.1:" + port;
            string text;
            Adb(adb, "connect " + address, out text);
            if (Adb(adb, "-s " + address + " get-state", out text) == 0) { device = address; break; }
        }
        if (device == null)
        {
            Console.WriteLine("Запусти MuMu Player, дождись загрузки и открой установщик ещё раз.");
            return 1;
        }

        Console.WriteLine("Устанавливаю, подожди несколько минут...");
        string output;
        int result = Adb(adb, "-s " + device + " install -r \"" + apk + "\"", out output);
        Console.WriteLine(output);
        if (result != 0 || !output.Contains("Success"))
        {
            Console.WriteLine("Не получилось. Сделай скриншот этого окна.");
            return 1;
        }
        Console.WriteLine("Готово. Приложение появилось в MuMu.");
        return 0;
    }

    static string FindAdb()
    {
        string[] folders = {
            Environment.GetEnvironmentVariable("ProgramFiles"),
            Environment.GetEnvironmentVariable("ProgramFiles(x86)"),
            @"D:\Program Files",
            @"D:\"
        };
        foreach (string folder in folders)
        {
            if (folder == null) continue;
            string root = Path.Combine(folder, "Netease");
            if (!Directory.Exists(root)) continue;
            try
            {
                string[] found = Directory.GetFiles(root, "adb.exe", SearchOption.AllDirectories);
                if (found.Length > 0) return found[0];
            }
            catch (Exception) { }
        }
        return null;
    }

    // Started without redirected output, so the adb daemon cannot hold our pipes open.
    static void StartServer(string adb)
    {
        ProcessStartInfo info = new ProcessStartInfo(adb, "start-server");
        info.UseShellExecute = false;
        using (Process p = Process.Start(info)) p.WaitForExit();
    }

    static int Adb(string adb, string args, out string output)
    {
        ProcessStartInfo info = new ProcessStartInfo(adb, args);
        info.UseShellExecute = false;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        using (Process p = Process.Start(info))
        {
            var errors = p.StandardError.ReadToEndAsync();
            output = p.StandardOutput.ReadToEnd() + errors.Result;
            p.WaitForExit();
            return p.ExitCode;
        }
    }
}
