using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

[assembly: AssemblyTitle("GX Limpeza")]
[assembly: AssemblyProduct("GX Limpeza")]
[assembly: AssemblyVersion("0.3.1.0")]
[assembly: AssemblyFileVersion("0.3.1.0")]

namespace GXCleanerFiveM
{
    internal class Program
    {
        [STAThread]
        static void Main()
        {
            var app = new Application();
            var gui = new MainScreen();
            gui.Window.ContentRendered += gui.OnStart;
            app.Run(gui.Window);
        }
    }

    internal sealed class MainScreen
    {
        internal readonly Window Window;
        readonly Grid body, overlay;
        readonly Button detect, analyze, clean, cancel, confirm;
        readonly StackPanel rows;
        readonly ScrollViewer list;
        readonly GamePanel five, gta;
        Scan scan;
        bool busy, cleaning;
        readonly HashSet<string> kept = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Action approved;
        readonly Dictionary<CleanTarget, CheckBox> checks = new Dictionary<CleanTarget, CheckBox>();
        readonly Dictionary<string, CheckBox> groups = new Dictionary<string, CheckBox>();
        static readonly Brush orange = Paint("#FF8428"), green = Paint("#56D5A1"), red = Paint("#FF8977"), muted = Paint("#A6A9B3");
        static readonly CultureInfo pt = CultureInfo.GetCultureInfo("pt-BR");

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        static Brush Paint(string hex)
        {
            var brush = (Brush)new BrushConverter().ConvertFromString(hex);
            brush.Freeze();
            return brush;
        }

        static Stream Resource(string key)
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceStream(key);
        }

        static BitmapImage ImageSource(string key)
        {
            using (var stream = Resource(key))
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                return image;
            }
        }

        T Get<T>(string name) where T : class { return (T)Window.FindName(name); }
        void Label(string name, string text) { Get<TextBlock>(name).Text = text; }

        internal MainScreen()
        {
            using (var stream = Resource("Main.xaml")) Window = (Window)XamlReader.Load(stream);
            Window.Icon = ImageSource("GXCleanerIcon");
            Get<Image>("Logo").Source = ImageSource("GXLogo");
            Get<Image>("Skyline").Source = Skyline.Draw();
            body = Get<Grid>("Body");
            overlay = Get<Grid>("Overlay");
            rows = Get<StackPanel>("Rows");
            list = Get<ScrollViewer>("List");
            detect = Get<Button>("Detect");
            analyze = Get<Button>("Analyze");
            clean = Get<Button>("Clean");
            cancel = Get<Button>("Cancel");
            confirm = Get<Button>("Confirm");
            five = new GamePanel(this, "Five", "FiveM", "GXFiveM");
            gta = new GamePanel(this, "Gta", "GTA V", "GXGta");
            detect.Click += delegate { Detect(); };
            analyze.Click += delegate { Analyze(); };
            clean.Click += delegate { Ask(); };
            cancel.Click += delegate { CloseDialog(); };
            confirm.Click += delegate
            {
                Action action = approved;
                CloseDialog();
                if (action != null) action();
            };
            Window.PreviewKeyDown += (sender, e) =>
            {
                if (e.Key == Key.Escape && overlay.IsVisible) { CloseDialog(); e.Handled = true; }
            };
            Window.Closing += (sender, e) => { if (cleaning) e.Cancel = true; };
            Window.SourceInitialized += delegate
            {
                int dark = 1, color = 0x120F0E;
                var hwnd = new WindowInteropHelper(Window).Handle;
                DwmSetWindowAttribute(hwnd, 20, ref dark, 4);
                DwmSetWindowAttribute(hwnd, 35, ref color, 4);
            };
            Rect area = SystemParameters.WorkArea;
            Window.Width = Math.Min(Window.Width, area.Width);
            Window.Height = Math.Min(Window.Height, area.Height);
            var viewport = Get<Grid>("Viewport");
            viewport.SizeChanged += delegate
            {
                // Mantém a legibilidade em telas menores e expande a lista em telas altas.
                double width = viewport.ActualWidth, height = viewport.ActualHeight;
                double scale = Math.Min(width / 1000, height / 610);
                if (scale <= 0) return;
                if (scale > 1) scale = Math.Max(1, Math.Min(width / 1040, height / 666));
                body.Width = width / scale;
                body.Height = height / scale;
            };
            Reset();
        }

        internal void OnStart(object sender, EventArgs e)
        {
            Window.ContentRendered -= OnStart;
            Detect();
        }

        sealed class GamePanel
        {
            readonly MainScreen screen;
            readonly string id;
            readonly CheckBox toggle;
            readonly Button browse;
            readonly Border card;
            public readonly string Name;
            public string Path { get; private set; }
            public bool Active { get { return toggle.IsChecked == true && Path != null; } }

            public GamePanel(MainScreen host, string prefix, string name, string image)
            {
                screen = host;
                id = prefix;
                Name = name;
                host.Get<ImageBrush>(id + "Art").ImageSource = ImageSource(image);
                toggle = host.Get<CheckBox>(id + "Toggle");
                browse = host.Get<Button>(id + "Browse");
                card = host.Get<Border>(id + "Card");
                toggle.Click += delegate
                {
                    if (Path == null) { toggle.IsChecked = false; Browse(); }
                    else { Refresh(); host.Reset(); }
                };
                browse.Click += delegate { Browse(); };
                Set(null);
            }

            public void Set(string path)
            {
                Path = path;
                toggle.IsChecked = path != null;
                Refresh();
            }

            public void Refresh()
            {
                bool missing = Path == null;
                toggle.IsEnabled = browse.IsEnabled = !screen.busy;
                card.Background = Paint(Active ? "#29211C" : "#202126");
                card.BorderBrush = Paint(Active ? "#C96724" : "#36373F");
                screen.Label(id + "State", missing ? "Não localizado" : "Localizado");
                screen.Get<System.Windows.Shapes.Ellipse>(id + "Dot").Fill = missing ? muted : green;
                screen.Label(id + "Location", Path ?? "Selecionar pasta");
                browse.ToolTip = missing ? "Escolher pasta do " + Name : Path + "\nClique para trocar de pasta";
                toggle.ToolTip = missing ? "Localizar " + Name : "Incluir " + Name + " na análise";
            }

            void Browse()
            {
                bool isFive = id == "Five";
                using (var dialog = new Forms.FolderBrowserDialog())
                {
                    dialog.ShowNewFolderButton = false;
                    dialog.Description = isFive ? "Escolha FiveM.app, a pasta com CitizenFX.ini." : "Escolha a pasta de instalação do GTA V.";
                    dialog.SelectedPath = Path ?? Environment.GetFolderPath(isFive ? Environment.SpecialFolder.LocalApplicationData : Environment.SpecialFolder.ProgramFiles);
                    if (dialog.ShowDialog(new Owner(screen.Window)) != Forms.DialogResult.OK) return;
                    string path = dialog.SelectedPath;
                    if (isFive && !Cleaner.IsFiveMApp(path)) path = System.IO.Path.Combine(path, "FiveM.app");
                    if (!(isFive ? Cleaner.IsFiveMApp(path) : Cleaner.IsGtaFolder(path)))
                    {
                        screen.Dialog("Verifique a pasta", "Selecione uma pasta local sem links ou junções, com " +
                            (isFive ? "o arquivo CitizenFX.ini." : "GTA5.exe, GTA5_Enhanced.exe ou PlayGTAV.exe."), null);
                        return;
                    }
                    Set(path);
                    screen.Reset();
                    if (isFive && screen.gta.Path == null) screen.Detect();
                }
            }
        }

        sealed class Owner : Forms.IWin32Window
        {
            public IntPtr Handle { get; private set; }
            public Owner(Window window) { Handle = new WindowInteropHelper(window).Handle; }
        }

        void Status(string text, Brush brush)
        {
            Label("Status", text);
            Get<System.Windows.Shapes.Ellipse>("StatusDot").Fill = brush;
        }

        void Enable(bool working = false)
        {
            busy = working || cleaning || overlay.Visibility == Visibility.Visible;
            five.Refresh();
            gta.Refresh();
            analyze.IsEnabled = !busy && (five.Active || gta.Active);
            detect.IsEnabled = !busy;
            rows.IsEnabled = !busy && scan != null && !scan.Items.Any(t => t.Done);
            clean.IsEnabled = rows.IsEnabled && scan.Items.Any(t => t.Selected);
        }

        void Placeholder(string title, string hint)
        {
            list.Visibility = Visibility.Collapsed;
            Get<StackPanel>("Placeholder").Visibility = Visibility.Visible;
            Label("Headline", title);
            Label("Hint", hint);
        }

        void Reset()
        {
            scan = null;
            checks.Clear();
            groups.Clear();
            rows.Children.Clear();
            Label("Count", "");
            Label("AnalyzeText", "Analisar arquivos");
            analyze.Style = (Style)Window.Resources["Primary"];
            Label("Selection", "Nenhum item selecionado");
            Label("Size", "0 B");
            Enable();
            if (five.Active || gta.Active)
            {
                Placeholder("Tudo pronto para analisar", "Clique em Analisar arquivos para ver os itens encontrados e escolher o que remover.");
                Status("Pronto para analisar", green);
            }
            else if (five.Path == null && gta.Path == null)
            {
                Placeholder("Localize um jogo", "Clique em Selecionar pasta no cartão do FiveM ou do GTA V para começar.");
                Status("Aguardando uma pasta", orange);
            }
            else
            {
                Placeholder("Escolha um jogo", "Ative o FiveM, o GTA V ou os dois para analisar os arquivos.");
                Status("Aguardando seleção", orange);
            }
        }

        void StartWork(string title, string hint)
        {
            Reset();
            Enable(true);
            Placeholder(title, hint);
            Status(title, orange);
        }

        async void Detect()
        {
            StartWork("Buscando jogos…", "Verificando as pastas de instalação do FiveM e do GTA V.");
            string f = five.Path, g = gta.Path;
            try
            {
                var paths = await Task.Run(() =>
                {
                    string found = Cleaner.IsFiveMApp(f) ? f : Cleaner.FindFiveMApp(null);
                    return new [] { found, Cleaner.IsGtaFolder(g) ? g : Cleaner.FindGta(found) };
                });
                if (paths[0] != f) five.Set(paths[0]);
                if (paths[1] != g) gta.Set(paths[1]);
                Reset();
            }
            catch (Exception ex) { Reset(); Dialog("Falha na busca", ex.Message + "\nEscolha a pasta manualmente.", null); }
        }

        async void Analyze()
        {
            string f = five.Active ? five.Path : null, g = gta.Active ? gta.Path : null;
            StartWork("Analisando arquivos…", "Verificando os itens e calculando o tamanho das pastas.");
            try
            {
                var result = await Task.Run(() => Cleaner.Analyze(f, g));
                Present(result);
            }
            catch (Exception ex) { Reset(); Dialog("Falha na análise", ex.Message, null); }
        }

        static string Bytes(long amount)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            int unit = 0;
            double n = amount;
            while (n >= 1024 && unit < units.Length - 1) { n /= 1024; unit++; }
            return n.ToString("0.##", pt) + " " + units[unit];
        }

        static string Number(int n) { return n + (n == 1 ? " item" : " itens"); }

        CheckBox Row(string name, string sub, bool group)
        {
            var panel = new DockPanel();
            var size = new TextBlock { Text = sub, FontSize = 12, Foreground = muted, Margin = new Thickness(10,2,0,0) };
            DockPanel.SetDock(size, Dock.Right);
            panel.Children.Add(size);
            panel.Children.Add(new TextBlock { Text = name, TextTrimming = TextTrimming.CharacterEllipsis });
            var check = new CheckBox {
                Content = panel, Style = (Style)Window.Resources["Item"],
                FontSize = group ? 15 : 14, FontWeight = group ? FontWeights.SemiBold : FontWeights.Normal,
                Background = group ? Paint("#25262D") : Brushes.Transparent,
                Margin = group ? new Thickness(0,3,0,3) : new Thickness(12,0,0,0)
            };
            System.Windows.Automation.AutomationProperties.SetName(check, name);
            rows.Children.Add(check);
            return check;
        }

        void Warning(string text)
        {
            rows.Children.Add(new TextBlock { Text = text, Foreground = orange, FontSize = 13, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(9,6,9,7) });
        }

        internal void Present(Scan result)
        {
            scan = result;
            Label("AnalyzeText", "Analisar novamente");
            analyze.Style = (Style)Window.Resources[typeof(Button)];
            analyze.FontSize = 16;
            if (scan.Items.Count + scan.Warnings.Count == 0)
            {
                Placeholder("Nenhum item encontrado", "Não encontramos arquivos da lista de limpeza nas pastas selecionadas.");
                Status("Análise concluída", green);
                Enable();
                return;
            }
            list.Visibility = Visibility.Visible;
            list.ScrollToTop();
            Get<StackPanel>("Placeholder").Visibility = Visibility.Collapsed;
            foreach (string warning in scan.Warnings) Warning(warning);
            foreach (var game in scan.Items.GroupBy(t => t.Game))
            {
                var header = Row(game.Key, Number(game.Count()), true);
                groups.Add(game.Key, header);
                header.Click += delegate
                {
                    foreach (var item in game)
                        checks[item].IsChecked = item.Selected = header.IsChecked == true;
                    Selection();
                };
                foreach (var target in game)
                {
                    string name = target.Display + (target.Folder ? @"\" : "");
                    var check = Row(name, Bytes(target.Size), false);
                    checks.Add(target, check);
                    check.ToolTip = target.Entries.Last().Path + (target.Folder ? "\nInclui todo o conteúdo desta pasta." : "");
                    if (kept.Contains(target.Entries.Last().Path)) target.Selected = false;
                    check.IsChecked = target.Selected;
                    check.Click += delegate { target.Selected = check.IsChecked == true; Selection(); };
                    if (target.Citizen) Warning("Se remover a pasta citizen, o FiveM terá que baixá-la novamente.");
                }
            }
            Label("Count", Number(scan.Items.Count));
            Status(scan.Warnings.Count > 0 ? "Análise com avisos" : "Análise concluída", scan.Warnings.Count > 0 ? orange : green);
            Selection();
        }

        void Selection()
        {
            foreach (var item in scan.Items)
            {
                string path = item.Entries.Last().Path;
                if (item.Selected) kept.Remove(path);
                else kept.Add(path);
            }
            foreach (var group in groups)
            {
                var items = scan.Items.Where(t => t.Game == group.Key);
                group.Value.IsChecked = items.All(t => t.Selected) ? true : items.Any(t => t.Selected) ? (bool?)null : false;
            }
            var selected = scan.Items.Where(t => t.Selected).ToArray();
            Label("Selection", selected.Length == 1 ? "1 item selecionado" : selected.Length + " itens selecionados");
            Label("Size", Bytes(selected.Sum(t => t.Size)));
            Enable();
        }

        void Dialog(string title, string text, Action action)
        {
            approved = action;
            Label("DialogTitle", title);
            Label("DialogBody", text);
            cancel.Content = action == null ? "Voltar" : "Cancelar";
            confirm.Visibility = action == null ? Visibility.Collapsed : Visibility.Visible;
            overlay.Visibility = Visibility.Visible;
            Enable();
            cancel.Focus();
        }

        void CloseDialog()
        {
            approved = null;
            overlay.Visibility = Visibility.Collapsed;
            Enable();
            if (clean.IsEnabled) clean.Focus();
        }

        void Ask()
        {
            var selected = scan.Items.Where(t => t.Selected).ToList();
            if (selected.Count == 0 || busy) return;
            string summary = String.Join("\n", selected.GroupBy(t => t.Game)
                .Select(g => g.Key + "   •   " + Number(g.Count()) + "   •   " + Bytes(g.Sum(t => t.Size))));
            string detail = selected.Any(t => t.Folder) ? " As pastas selecionadas serão apagadas com todo o conteúdo." : "";
            if (selected.Any(t => t.Citizen)) detail += "\nO FiveM precisará baixar a pasta citizen novamente.";
            Dialog("Excluir " + Number(selected.Count) + "?", summary + "\n\nA exclusão é permanente e não passa pela Lixeira." + detail, () => Remove(selected));
        }

        async void Remove(List<CleanTarget> selected)
        {
            cleaning = true;
            Enable();
            try
            {
                string running = await Task.Run(() => Cleaner.RunningGame());
                if (running != null)
                {
                    Dialog("Feche o jogo", "O " + running + " está aberto. Feche o jogo e tente novamente.", null);
                    return;
                }
                int count = 0;
                foreach (var target in selected)
                {
                    Status("Limpando " + (++count) + " de " + selected.Count + "…", orange);
                    target.Error = await Task.Run(() => Cleaner.Remove(target));
                    target.Done = true;
                    var row = checks[target];
                    row.Visibility = Visibility.Collapsed;
                    var message = new TextBlock {
                        Text = (target.Error == null ? "✓  " : "!  ") + target.Display + (target.Error == null ? "" : " — " + target.Error),
                        TextWrapping = TextWrapping.Wrap, Foreground = target.Error == null ? green : red,
                        Margin = new Thickness(20,6,8,6)
                    };
                    rows.Children.Insert(rows.Children.IndexOf(row), message);
                    message.BringIntoView();
                }
                int failed = selected.Count(t => t.Error != null);
                Label("Selection", Number(selected.Count - failed) + (selected.Count - failed == 1 ? " removido" : " removidos") + (failed == 0 ? "" : "  •  " + failed + " com erro"));
                Label("Size", Bytes(selected.Where(t => t.Error == null).Sum(t => t.Size)));
                Status(failed == 0 ? "Limpeza concluída" : "Limpeza com erros", failed == 0 ? green : red);
                list.ScrollToTop();
            }
            catch (Exception ex) { Dialog("Limpeza interrompida", ex.Message, null); }
            finally { cleaning = false; Enable(); }
        }
    }
}
