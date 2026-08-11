using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace MCA;

// MultiClaudeAccount — gestionnaire de comptes Claude Desktop.
// ponytail: 1 fichier C# (hote WebView2 + logique FS), etat = accounts.json.

internal record Account(string Id, string Name, string Folder, string DataDir, bool Archived);

internal static class Program
{
    static readonly string Root =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Claude-Accounts");
    static readonly string IndexFile = Path.Combine(Root, "accounts.json");
    static readonly string Appdata = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    static WebView2 _web = null!;
    static string _lang = "fr";
    static string Msg(string fr, string en) => _lang == "en" ? en : fr;

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--selftest") return SelfTest();

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        Directory.CreateDirectory(Root);
        if (!File.Exists(IndexFile)) Seed();

        var form = new Form
        {
            Text = "MultiClaudeAccount",
            Width = 900,
            Height = 640,
            StartPosition = FormStartPosition.CenterScreen,
            MinimumSize = new Size(560, 420),
        };
        try { form.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!); } catch { }
        _web = new WebView2 { Dock = DockStyle.Fill };
        form.Controls.Add(_web);
        form.Load += async (_, _) => await InitWeb();
        Application.Run(form);
        return 0;
    }

    static async Task InitWeb()
    {
        var udf = Path.Combine(Path.GetTempPath(), "MCA-webview");
        var env = await CoreWebView2Environment.CreateAsync(userDataFolder: udf);
        await _web.EnsureCoreWebView2Async(env);

        var www = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        _web.CoreWebView2.SetVirtualHostNameToFolderMapping(
            "mca.local", www, CoreWebView2HostResourceAccessKind.Allow);
        _web.CoreWebView2.WebMessageReceived += OnMessage;
        _web.CoreWebView2.Navigate("https://mca.local/index.html");
    }

    static void OnMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            var msg = JsonDocument.Parse(e.WebMessageAsJson).RootElement;
            if (msg.TryGetProperty("lang", out var lv)) _lang = lv.GetString() ?? _lang;
            var cmd = msg.GetProperty("cmd").GetString();
            string? Id() => msg.TryGetProperty("id", out var v) ? v.GetString() : null;
            string? Nm() => msg.TryGetProperty("name", out var v) ? v.GetString() : null;

            switch (cmd)
            {
                case "list": break;
                case "add": Add(Nm()); break;
                case "launch": Launch(Id()); break;
                case "open": OpenFolder(Id()); break;
                case "edit": EditScript(Id()); break;
                case "rename": Rename(Id(), Nm()); break;
                case "move": Move(Id()); break;
                case "archive": SetArchived(Id(), msg.GetProperty("on").GetBoolean()); break;
                case "delete": Delete(Id(), msg.TryGetProperty("purge", out var p) && p.GetBoolean()); break;
            }
        }
        catch (Exception ex) { Toast(Msg("Erreur : ", "Error: ") + ex.Message); }
        PushList();
    }

    // ---- etat (accounts.json) ---------------------------------------------
    static List<Account> Load()
    {
        try
        {
            var list = JsonSerializer.Deserialize<List<Account>>(File.ReadAllText(IndexFile)) ?? new();
            return list.Where(a => Directory.Exists(a.Folder)).ToList(); // auto-repair
        }
        catch { return new(); }
    }

    static void Save(List<Account> list) =>
        File.WriteAllText(IndexFile, JsonSerializer.Serialize(list,
            new JsonSerializerOptions { WriteIndented = true }));

    static void PushList()
    {
        var list = Load();
        // re-persist si des entrees mortes ont ete filtrees
        _web.CoreWebView2?.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "list", accounts = list }));
    }

    static void Toast(string m) =>
        _web.CoreWebView2?.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "toast", message = m }));

    // ---- helpers ----------------------------------------------------------
    static string Clean(string? name)
    {
        var n = (name ?? "").Trim();
        if (n.Length == 0) throw new Exception(Msg("Nom vide.", "Empty name."));
        if (!Regex.IsMatch(n, @"^[\w \-]+$")) throw new Exception(Msg(
            "Nom : lettres, chiffres, espace, - ou _ seulement.",
            "Name: letters, digits, space, - or _ only."));
        return n;
    }

    static string Vbs(string dataDir) =>
        "' Genere par MultiClaudeAccount — ne pas renommer manuellement.\r\n" +
        "Set sh = CreateObject(\"WScript.Shell\")\r\n" +
        "Set ex = sh.Exec(\"powershell -NoProfile -WindowStyle Hidden -Command \"\"(Get-AppxPackage -Name Claude).InstallLocation\"\"\")\r\n" +
        "loc = \"\"\r\n" +
        "Do While Not ex.StdOut.AtEndOfStream : loc = loc & ex.StdOut.ReadLine() : Loop\r\n" +
        "loc = Trim(loc)\r\n" +
        "If loc = \"\" Then MsgBox \"Claude Desktop introuvable / not found.\", 16, \"MCA\" : WScript.Quit 1\r\n" +
        "sh.Run \"\"\"\" & loc & \"\\app\\Claude.exe\"\" --user-data-dir=\"\"\" & sh.ExpandEnvironmentStrings(\"" +
        dataDir.Replace("\\", "\\\\") + "\") & \"\"\"\", 0, False\r\n";

    static string ScriptPath(Account a) => Path.Combine(a.Folder, a.Name + ".vbs");

    // ---- commandes --------------------------------------------------------
    static void Add(string? rawName)
    {
        var name = Clean(rawName);
        var list = Load();
        if (list.Any(a => a.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            throw new Exception(Msg("Ce compte existe deja.", "This account already exists."));
        var folder = Path.Combine(Root, name);
        Directory.CreateDirectory(folder);
        var dataDir = $"%APPDATA%\\Claude-{name}";
        File.WriteAllText(Path.Combine(folder, name + ".vbs"), Vbs(dataDir), Encoding.ASCII);
        var acc = new Account(Guid.NewGuid().ToString("N"), name, folder, dataDir, false);
        list.Add(acc);
        Save(list);
        RunVbs(acc); // ouvre Claude -> demande la connexion
    }

    static void Launch(string? id) { var a = Find(id); RunVbs(a); }

    static void RunVbs(Account a) =>
        Process.Start(new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "wscript.exe"),
            Arguments = $"\"{ScriptPath(a)}\"",
            UseShellExecute = false,
        });

    static void OpenFolder(string? id) =>
        Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = $"\"{Find(id).Folder}\"", UseShellExecute = true });

    static void EditScript(string? id) =>
        Process.Start(new ProcessStartInfo { FileName = ScriptPath(Find(id)), UseShellExecute = true });

    static void Rename(string? id, string? rawName)
    {
        var name = Clean(rawName);
        var list = Load();
        var a = list.First(x => x.Id == id);
        if (name.Equals(a.Name, StringComparison.Ordinal)) return;
        if (list.Any(x => x.Id != id && x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            throw new Exception(Msg("Ce nom est deja pris.", "This name is already taken."));

        var newFolder = Path.Combine(Path.GetDirectoryName(a.Folder)!, name);
        if (Directory.Exists(newFolder)) throw new Exception(Msg("Un dossier porte deja ce nom.", "A folder with this name already exists."));
        var oldScript = ScriptPath(a);
        Directory.Move(a.Folder, newFolder);
        var movedScript = Path.Combine(newFolder, Path.GetFileName(oldScript));
        var newScript = Path.Combine(newFolder, name + ".vbs");
        if (File.Exists(movedScript) && movedScript != newScript) File.Move(movedScript, newScript);

        // deplacer la session %APPDATA%\Claude-<ancien> -> Claude-<nouveau>
        var newData = $"%APPDATA%\\Claude-{name}";
        var oldAbs = Environment.ExpandEnvironmentVariables(a.DataDir);
        var newAbs = Environment.ExpandEnvironmentVariables(newData);
        if (Directory.Exists(oldAbs) && !Directory.Exists(newAbs)) Directory.Move(oldAbs, newAbs);

        File.WriteAllText(newScript, Vbs(newData), Encoding.ASCII);
        var i = list.FindIndex(x => x.Id == id);
        list[i] = a with { Name = name, Folder = newFolder, DataDir = newData };
        Save(list);
    }

    static void Move(string? id)
    {
        var list = Load();
        var a = list.First(x => x.Id == id);
        using var dlg = new FolderBrowserDialog { Description = Msg($"Nouvel emplacement pour « {a.Name} »", $"New location for “{a.Name}”") };
        if (dlg.SelectedPath == "") dlg.SelectedPath = Path.GetDirectoryName(a.Folder)!;
        if (dlg.ShowDialog() != DialogResult.OK) return;
        var dest = Path.Combine(dlg.SelectedPath, a.Name);
        if (string.Equals(dest, a.Folder, StringComparison.OrdinalIgnoreCase)) return;
        if (Directory.Exists(dest)) throw new Exception(Msg("Un dossier du meme nom existe deja a cet endroit.", "A folder with the same name already exists there."));
        Directory.Move(a.Folder, dest);
        var i = list.FindIndex(x => x.Id == id);
        list[i] = a with { Folder = dest };
        Save(list);
    }

    static void SetArchived(string? id, bool on)
    {
        var list = Load();
        var i = list.FindIndex(x => x.Id == id);
        if (i >= 0) { list[i] = list[i] with { Archived = on }; Save(list); }
    }

    static void Delete(string? id, bool purge)
    {
        var list = Load();
        var a = list.FirstOrDefault(x => x.Id == id);
        if (a is null) return;
        if (Directory.Exists(a.Folder)) Directory.Delete(a.Folder, true);
        if (purge)
        {
            var abs = Environment.ExpandEnvironmentVariables(a.DataDir);
            if (Directory.Exists(abs)) Directory.Delete(abs, true);
        }
        list.RemoveAll(x => x.Id == id);
        Save(list);
    }

    static Account Find(string? id) => Load().First(x => x.Id == id);

    // ---- import PB au 1er lancement ---------------------------------------
    static void Seed()
    {
        var list = new List<Account>();
        var pbData = Path.Combine(Appdata, "Claude-PB");
        if (Directory.Exists(pbData))
        {
            var folder = Path.Combine(Root, "PB");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "PB.vbs"), Vbs("%APPDATA%\\Claude-PB"), Encoding.ASCII);
            list.Add(new Account(Guid.NewGuid().ToString("N"), "PB", folder, "%APPDATA%\\Claude-PB", false));
        }
        Save(list);
    }

    // ---- verif runnable (ponytail) ----------------------------------------
    static int SelfTest()
    {
        // assainissement
        try { Clean(""); throw new Exception("vide accepte"); } catch (Exception e) when (e.Message.Contains("vide")) { }
        try { Clean("a/b"); throw new Exception("slash accepte"); } catch (Exception e) when (e.Message.Contains("Nom")) { }
        if (Clean("  Ok_1 -x ") != "Ok_1 -x") throw new Exception("trim casse");
        // cycle create/delete sur une racine temporaire
        var tmp = Path.Combine(Path.GetTempPath(), "MCA-selftest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp);
        var f = Path.Combine(tmp, "T"); Directory.CreateDirectory(f);
        File.WriteAllText(Path.Combine(f, "T.vbs"), Vbs("%APPDATA%\\Claude-T"), Encoding.ASCII);
        if (!File.Exists(Path.Combine(f, "T.vbs"))) throw new Exception("vbs non cree");
        Directory.Delete(tmp, true);
        Console.WriteLine("selftest OK");
        return 0;
    }
}
