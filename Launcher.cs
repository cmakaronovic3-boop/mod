using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

class Launcher
{
    const string Package = "com.zhiliaoapp.musically";

    static int Main()
    {
        try { Console.OutputEncoding = Encoding.UTF8; } catch (Exception) { }
        int code;
        try { code = Run(); }
        catch (Exception e) { code = Fail("Ошибка: " + e.Message); }
        if (code != 0)
        {
            Console.WriteLine("Нажми Enter, чтобы закрыть.");
            Console.ReadLine();
        }
        return code;
    }

    static int Fail(string message)
    {
        Console.WriteLine(message);
        return 1;
    }

    static int Run()
    {
        string adb = Find("adb.exe");
        if (adb == null) return Fail("MuMu Player не найден. Установи его и запусти этот файл ещё раз.");
        StartServer(adb);

        string device = Connect(adb);
        if (device == null)
        {
            string player = Find("MuMuPlayer.exe") ?? Find("MuMuNxMain.exe");
            if (player != null)
            {
                Console.WriteLine("Запускаю MuMu Player...");
                Process.Start(player);
            }
            else Console.WriteLine("Запусти MuMu Player вручную.");
        }

        Console.WriteLine("Жду эмулятор (до 3 минут)...");
        string text;
        bool ready = false;
        for (int i = 0; i < 36 && !ready; i++)
        {
            if (device == null) device = Connect(adb);
            ready = device != null
                && Adb(adb, "-s " + device + " shell getprop sys.boot_completed", out text) == 0
                && text.Trim() == "1";
            if (!ready) Thread.Sleep(5000);
        }
        if (!ready) return Fail("Эмулятор не отвечает. Дождись загрузки MuMu и запусти ещё раз.");

        Adb(adb, "-s " + device + " shell pm path " + Package, out text);
        if (!text.Contains("package:"))
        {
            string apk = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "base.apk");
            if (!File.Exists(apk)) return Fail("Не найден base.apk. Положи его в одну папку с этим файлом.");
            Console.WriteLine("Устанавливаю, это может занять несколько минут...");
            if (Adb(adb, "-s " + device + " install -r \"" + apk + "\"", out text) != 0 || !text.Contains("Success"))
                return Fail(text + "\nУстановка не удалась. Сделай скриншот этого окна.");
        }

        Console.WriteLine("Открываю приложение...");
        Adb(adb, "-s " + device + " shell monkey -p " + Package + " -c android.intent.category.LAUNCHER 1", out text);
        if (!text.Contains("Events injected"))
            return Fail(text + "\nНе удалось открыть. Сделай скриншот этого окна.");
        return 0;
    }

    static string Connect(string adb)
    {
        foreach (int port in new int[] { 16384, 7555 })
        {
            string address = "127.0.0.1:" + port;
            string text;
            Adb(adb, "connect " + address, out text);
            if (Adb(adb, "-s " + address + " get-state", out text) == 0) return address;
        }
        return null;
    }

    static string Find(string file)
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
                string[] found = Directory.GetFiles(root, file, SearchOption.AllDirectories);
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
