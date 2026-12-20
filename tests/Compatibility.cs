using System;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using ZapretLauncher;

// Official Flowseal release archives only. Check launch commands without starting either engine.
static class Compatibility
{
    static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    static void Install(string zip, string sha256, string dir)
    {
        using (var sha = SHA256.Create())
        using (var file = File.OpenRead(zip))
            Check(BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "").ToLowerInvariant() == sha256, "Unexpected archive: " + zip);
        Zapret.ApplyZip(zip, dir);
        Check(Zapret.IsZapretDir(dir), "Installation not detected");
    }

    static void Verify(Zapret z, string mode, int expected)
    {
        bool v2 = mode != null;
        if (v2) File.WriteAllText(Path.Combine(z.Dir, "utils", "youtube_ws.enabled"), "mode=" + mode + "\r\n");
        var strategies = z.Strategies();
        Check(strategies.Count == expected, "Unexpected strategy count");
        foreach (string name in strategies)
        {
            var cmd = z.PrepareCommand(name, false);
            string a = cmd.Arguments;
            Check(Path.GetFileName(cmd.FileName) == (v2 ? "winws2.exe" : "winws.exe"), name + ": wrong engine");
            Check(!a.Contains("%") && !a.Contains("^") && a.Contains("ACTIVE_GAME"), name + ": incomplete arguments");
            Check(a.Contains("GooglevideoWS") == (v2 && mode != "disabled"), name + ": YouTube WS");
            Check(a.Contains("--blob=gz:") == (mode == "ws-fake"), name + ": WS options");
            if (v2) Check(a.Contains("zapret-lib.lua") && a.Contains("--filter-udp=12000-12005"), name + ": Lua / Game Filter");
            string bat = File.ReadAllText(Path.Combine(z.Dir, name + ".bat"));
            Check(Regex.Matches(a, "--new").Count == Regex.Matches(bat, "--new").Count
                + (v2 && mode != "disabled" ? 1 : 0), name + ": missing profiles");
            foreach (Match m in Regex.Matches(a, @"""([^""]+\.(?:lua|txt|bin))"""))
                Check(File.Exists(Path.Combine(cmd.WorkingDirectory, m.Groups[1].Value)), name + ": missing " + m.Value);
        }
        Console.WriteLine("{0} {1}: {2} passed", z.LocalVersion(), mode, strategies.Count);
    }

    static void VerifyMenu(string dir, string prompt)
    {
        // Simulate just the prompts, never install a Windows service.
        var menu = new Zapret(Directory.CreateDirectory(Path.Combine(dir, prompt)).FullName);
        File.WriteAllLines(menu.ServiceBat, new[] {
            "@echo off", "set /p action=Select option (0-13): ",
            "echo Pick one of the options:", "echo   1. general.bat", "echo   14. general (ALT14).bat",
            "set /p choice=" + prompt + " option (0-24, default: 0): ",
            "pause", "set /p done=Select option (0-13): ",
            ">result.txt echo %action%/%choice%/%done%"
        });
        menu.SelectServiceStrategy("general (ALT14).bat");
        string reply = File.ReadAllText(Path.Combine(menu.Dir, "result.txt")).Trim();
        Check(reply == "1/14/0", prompt + ": unexpected menu choice " + reply);
        Console.WriteLine("{0} option: passed", prompt);
    }

    static int Main(string[] args)
    {
        string dir = Path.Combine(Path.GetFullPath("dist"), "compat test " + Guid.NewGuid().ToString("N"));
        try
        {
            var z = new Zapret(dir);
            Install(args[0], "291af673bd0238506f9548e0e94ca0abf244000f4c9a06960544fb01c5f97b34", dir);
            Verify(z, null, 22);
            string user = Path.Combine(z.ListsDir, "list-general-user.txt");
            File.WriteAllText(user, "example.org\r\n");
            File.WriteAllText(Path.Combine(dir, "utils", "game_filter.enabled"), "mode=udp\r\nudp=12000-12005\r\n");
            Install(args[1], "d684dd566ff286a4c4fc5615e06455058859f01e98142e2853468a9509ac3d70", dir);
            Check(File.ReadAllText(user) == "example.org\r\n", "User list lost");
            Check(z.PrepareCommand("general", false).Arguments.Contains("GooglevideoWS"), "Default WS profile missing");
            foreach (string mode in new[] { "disabled", "ws-disorder", "ws-disorder2", "ws-fake" })
                Verify(z, mode, 24);
            File.Delete(Path.Combine(z.BinDir, "winws.exe"));
            Check(Zapret.IsZapretDir(dir), "Standalone 2.0.0 not detected");
            VerifyMenu(dir, "Input");
            VerifyMenu(dir, "Select");
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
}
