using System;
using System.IO;
using System.Linq;
using GXCleanerFiveM;

static class CleanerTests
{
    static int passed;

    static void Check(bool ok, string description)
    {
        if (!ok) throw new Exception("FALHA: " + description);
        Console.WriteLine("OK  " + description);
        passed++;
    }

    static void Put(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, "teste");
    }

    static void Main(string[] args)
    {
        string sandbox = Path.GetFullPath(args[0]);
        string gta = Path.Combine(sandbox, "GTA");
        string five = Path.Combine(sandbox, "FiveM.app");
        string external = Path.Combine(sandbox, "outside", "save.dat");
        string mod = Path.Combine(five, @"mods\efeitos.rpf");
        string plugin = Path.Combine(five, @"plugins\pack\um.dll");
        string citizen = Path.Combine(five, @"citizen\teste.txt");
        string gtaFile = Path.Combine(gta, "OpenIV.asi");
        string game = Path.Combine(gta, "GTA5_Enhanced.exe");
        string safe = Path.Combine(gta, "arquivo_normal.txt");
        string script = Path.Combine(gta, @"scripts\sub\script.dll");
        string extra = Path.Combine(gta, @"scripts\added.txt");
        Put(external);
        Put(gtaFile);
        Put(safe);
        Put(mod);
        Check(Cleaner.Analyze(five, gta).Items.Count == 0, "pastas sem marcadores");
        Put(game);
        var solo = Cleaner.Analyze(null, gta);
        Check(solo.Items.Single().Display == "OpenIV.asi", "GTA V Enhanced sem FiveM");
        Check(solo.Warnings.Count == 1 && File.Exists(external), "junção para outra pasta ignorada");
        File.WriteAllText(Path.Combine(five, "CitizenFX.ini"), "IVPath=\"" + gta + "\"");
        Check(Cleaner.FindGta(five) == gta, "leitura do CitizenFX.ini");
        Put(plugin);
        Put(citizen);
        Put(script);
        var both = Cleaner.Analyze(five, gta);
        Check(both.Items.Count == 5 && both.Items.Sum(t => t.Size) == 25, "análise e contagem de bytes");
        Check(File.Exists(mod) && File.Exists(gtaFile) && File.Exists(script), "análise preserva arquivos");
        var opt = both.Items.Single(t => t.Citizen);
        Check(!opt.Selected && Cleaner.Remove(opt) != null && File.Exists(citizen), "citizen protegido por padrão");
        var file = both.Items.Single(t => t.Display == "OpenIV.asi");
        file.Selected = false;
        Check(Cleaner.Remove(file) != null && File.Exists(gtaFile), "item desmarcado");
        file.Selected = true;
        File.AppendAllText(gtaFile, "alterado");
        Check(Cleaner.Remove(file) != null && File.Exists(gtaFile), "arquivo alterado após análise");
        Put(extra);
        Check(Cleaner.Remove(both.Items.Single(t => t.Display == "scripts")) != null &&
            File.Exists(script) && File.Exists(extra), "pasta alterada após análise");
        var after = Cleaner.Analyze(null, gta);
        File.Delete(game);
        Check(Cleaner.Remove(after.Items.First()) != null && File.Exists(script), "marcador removido");
        Put(Path.Combine(gta, "GTA5.exe"));
        foreach (var target in Cleaner.Analyze(five, gta).Items.Where(t => t.Selected))
        {
            target.Error = Cleaner.Remove(target);
            target.Done = true;
            Check(target.Error == null, "limpeza de " + target.Display);
        }
        Check(!File.Exists(mod) && !File.Exists(plugin) && Directory.Exists(Path.Combine(five, "plugins"))
            && Directory.Exists(Path.Combine(five, "mods")), "preserva pastas-base do FiveM");
        Check(!Directory.Exists(Path.Combine(gta, "scripts")) && !File.Exists(gtaFile), "limpeza do GTA V");
        Check(File.Exists(citizen) && File.Exists(safe) && File.Exists(external), "arquivos fora da seleção preservados");
        Check(Cleaner.Analyze(null, gta).Items.Count == 0, "nova análise após limpeza");
        Console.WriteLine(passed + " testes passaram.");
    }
}
