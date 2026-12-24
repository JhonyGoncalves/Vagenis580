// Vagenis580.exe: the launcher of the larp RX 580 test build.
// Copyright (C) 2026 Vagenis580 / larp RX 580 port. GPL-3.0-or-later (see licencas\).
//
// In place of configure.cmd + series-s.cmd (configure.ps1, launch-vkd3d.ps1): picks the game's folder
// once (the Windows folder picker), keeps it in game-dir.txt, and starts bin\Scenova-Larp.exe (the larp) run with the
// RX 580 environment of launch-vkd3d.ps1, without a console, its output in logs\play.log. Errors show in the window.
// options.ini keeps the console, the frame rate and the stream budget. The first start writes data\7952987A\settings.ini
// with lighter settings when there is none.
//
// Vagenis580.exe --play: opens the game at once and closes with it. --measure: this time only, the GPU's
// time by pass goes to logs\play.log, as with card_times = on (tests\medir.cmd uses both).
// Vagenis580.exe --dry-run: everything but starting the game; the command line and the environment go
// to logs\launch-plan.txt.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

[assembly: AssemblyTitle("Vagenis580")]
[assembly: AssemblyProduct("Vagenis580")]
[assembly: AssemblyDescription("Lançador Vagenis580 do larp para AMD RX 580")]
[assembly: AssemblyCopyright("GPL-3.0-or-later")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]
[assembly: AssemblyInformationalVersion("2.0.0")]

namespace LarpRx580
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            L.Init(AppContext.BaseDirectory.TrimEnd('\\'));
            bool created;
            bool afterUpdate = args.Contains("--after-update");
            using var mutex = new Mutex(true, @"Local\Vagenis580Launcher", out created);
            if (!created)
            {
                // The name can outlive its owner (another copy still showing the message below keeps it):
                // take it if it is free. Started by the launcher it replaces: wait for that one to close.
                try { created = mutex.WaitOne(afterUpdate ? 15000 : 0); }
                catch (AbandonedMutexException) { created = true; }
            }
            if (!created)
            {
                MessageBox.Show(L.T("O Vagenis580 já está aberto (ou o jogo está rodando). Feche-o antes de abrir de novo."),
                    "Vagenis580", MessageBoxButton.OK, MessageBoxImage.Information);
                return 1;
            }
            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.DispatcherUnhandledException += (s, e) => { Crash(e.Exception); e.Handled = true; app.Shutdown(1); };
            try
            {
                var ui = new LauncherWindow(AppContext.BaseDirectory, args.Contains("--dry-run"), afterUpdate)
                {
                    PlayAtOnce = args.Contains("--play"), Measure = args.Contains("--measure"),
                };
                return app.Run(ui.Window);
            }
            catch (Exception e)
            {
                Crash(e);
                return 1;
            }
        }

        /// An error the launcher did not expect: in a window and in logs\launcher-error.txt.
        static void Crash(Exception e)
        {
            var file = System.IO.Path.Combine(AppContext.BaseDirectory, "logs", "launcher-error.txt");
            try
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file));
                System.IO.File.WriteAllText(file, DateTime.Now + "\r\n" + e);
            }
            catch (Exception) { }
            MessageBox.Show(L.T("O lançador teve um erro inesperado e vai fechar:\n\n{0}\n\nOs detalhes estão em logs\\launcher-error.txt. Mande esse arquivo com o relato.", e.Message),
                "Vagenis580", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    sealed class LauncherWindow
    {
        const string GameExe = "game_scarlett_master.exe";
        /// The larp, renamed for this package (bin\Scenova-Larp.exe).
        const string CoreExe = "Scenova-Larp.exe";
        const string TitleId = "7952987A";
        const string GameDirFile = "game-dir.txt";

        const string SettingsSeed =
@"; Opções iniciais do Vagenis580, criadas pelo Vagenis580.exe na primeira vez que o jogo
; foi aberto: o preset leve com que a RX 580 de 8 GB foi testada (9 a 18 fps). O menu F10 mostra
; todas as opções e grava as mudanças aqui. O botão Voltar às opções leves (Opções, no lançador) volta
; a estas. A resolução fica a do jogo; os quadros por segundo vêm do lançador.

[picture]
upscaler = fsr
upscaler_mode = performance
; A nitidez do FSR deixou a tela toda branca num teste: deixe desligada.
upscaler_sharpening = off
frame_generation = off
; Texturas dois níveis abaixo: sem isso a memória da placa enche e as texturas somem.
texture_detail = 2 levels down
motion_blur = off
lens_flares = off
vignette = off
film_grain = off

[untested]
; Tudo no mínimo: sombras, luz, reflexos, água, árvores, cabelo, volumétricos e ray tracing.
; Menos detalhe ao longe, menos grama e menos objetos pequenos: menos desenhos por quadro.
directional_shadow_quality = low
global_illumination_quality = medium
graphics_quality_preset = 0
lighting_quality = low
local_shadow_quality = low
mirror_quality = low
particle_quality = low
reflection_quality = low
subsurface_scatter_quality = low
tessellation = low
texture_quality = low
volumetrics_quality = low
water_quality = low
alpha_transmission = low
bvh_quality = low
damage_models_enabled = on
decal_quality = low
decoration_texture_shift = 1
deepsurface_quality = low
directional_screen_space_shadow_quality = 0
fur_display_quality = low
grass_lod = 0.25
hair_gpu_memory_budget = low
hair_simulation_quality = low
object_detail_distance = 0.5
texture_distance_all = 0.5
texture_distance_high_mat = 0.0625
texture_distance_medium_mat = 0.125
texture_distance_low_mat = 0.25
texture_distance_buildings = 0.25
texture_distance_objects = 0.25
texture_distance_hd_models = 0.25
texture_distance_lone_hd = 0.25
texture_distance_distant = 1
texture_distance_far_1 = 2
texture_distance_far_2 = 4
texture_distance_far_3 = 8
texture_distance_far_4 = 16
small_cull_threshold = 1
texture_upgrades_a_frame = 5
texture_streaming_quality = low
lens_flares_screen_res_div_exponent = 4
people_texture_limit = low
people_props_texture_limit = low
pom_quality = low
rt_directional_shadows = low
rt_local_shadows = medium
rt_lod_light_shadows = off
rt_dynamic_shadows = off
shadow_alpha_shadow_quality = low
shadow_alpha_tinted_shadows = off
shadow_grass_shadows = low
shadow_long_shadows = off
shadow_particle_shadows = off
shadow_soft_shadows = low
ssro_sample_count = 2
tree_quality = low
tree_tessellation_enabled = off
imposter_quality = low
vehicle_lod_bias = 0
vehicle_texture_limit = medium
vehicle_hd_count = 2
volumetrics_lighting_quality = low
volumetrics_raymarch_resolution_unclamped = off
water_lighting_quality = low
water_reflection_res_x = 256
water_reflection_res_y = 128
water_reflection_ssr = off
water_simulation_quality = low
water_surface_wave_sim_quality = low
water_tessellation_quality = low
weapon_texture_limit = low
world_height_shadow_quality = 0
map_msaa = off
vrs_enabled = off
timecycle_quality = low
texture_level_bias = 0
";

        public readonly Window Window;
        /// `--play`: the game opens as soon as the window shows, and the window closes when the game does.
        public bool PlayAtOnce;
        /// `--measure`: this run writes the GPU's time by pass, whatever options.ini says.
        public bool Measure;
        readonly string root, bin, logs;
        readonly bool dryRun;
        string game; // the folder holding GameExe, or null
        Options options;
        bool running, loading, updating;
        UpdateInfo update;
        DispatcherTimer resetConfirm;

        T Get<T>(string name) where T : class => (T)Window.FindName(name);

        public LauncherWindow(string baseDir, bool dryRun, bool afterUpdate = false)
        {
            root = baseDir.TrimEnd('\\');
            bin = Path.Combine(root, "bin");
            logs = Path.Combine(root, "logs");
            this.dryRun = dryRun;

            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("MainWindow.xaml"))
                Window = (Window)XamlReader.Load(s);
            CollectTexts(Window);
            TranslateTexts();
            Get<Button>("LangButton").Click += (s, e) => SetLanguage(L.En ? "pt" : "en");
            Window.Icon = LoadIcon();
            RefreshShellIcon();
            saves = new SaveStore(root, TitleId, CoreRunning);
            mods = new ModStore(root);

            Get<Button>("KnownToggle").Click += (s, e) =>
            {
                var list = Get<FrameworkElement>("KnownList");
                list.Visibility = list.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
                list.UpdateLayout();
                list.BringIntoView();
            };

            Get<Button>("MinButton").Click += (s, e) => Window.WindowState = WindowState.Minimized;
            Get<Button>("CloseButton").Click += (s, e) => Window.Close();

            foreach (var page in Pages)
            {
                var name = page;
                Get<RadioButton>("Nav" + page).Checked += (s, e) => ShowPage(name);
            }

            Get<Button>("PlayButton").Click += (s, e) => { if (running) Stop(); else Play(); };
            Get<Button>("ChangeFolderButton").Click += (s, e) => PickGame();
            Get<Button>("OptChangeFolder").Click += (s, e) => PickGame();
            Get<Button>("BannerZip").Click += (s, e) => ZipLogs();
            Get<Button>("TopZip").Click += (s, e) => ZipLogs();
            Get<Button>("BannerClose").Click += (s, e) => HideBanner();
            Get<Button>("BannerLogs").Click += (s, e) => Open(logs, true);
            Get<Button>("ZipButton").Click += (s, e) => ZipLogs();
            Get<Button>("LogsButton").Click += (s, e) => Open(logs, true);
            Get<Button>("OpenLicenses").Click += (s, e) => Open(Path.Combine(root, "licencas"), false);
            Get<Button>("OpenCode").Click += (s, e) => Open(Path.Combine(root, "codigo"), false);
            // The newest release on GitHub, with its notes (the package's own NOVIDADES.txt stays next to the launcher).
            Get<Button>("OpenChanges").Click += (s, e) => OpenUrl("https://github.com/" + Repo + "/releases/latest");
            Get<Button>("UpdateNotes").Click += (s, e) => { if (update != null) OpenUrl("https://github.com/" + Repo + "/releases/tag/" + update.Tag); };
            Get<Button>("OpenReadme").Click += (s, e) => Open((L.En ? new[] { "README.txt", "README.en.md" } : new[] { "LEIAME.txt", "README.md" }).Select(n => Path.Combine(root, n)).OrderBy(f => File.Exists(f) ? 0 : 1).First(), false);
            Get<Button>("OpenSettings").Click += (s, e) => OpenSettings();
            Get<Button>("ResetGraphics").Click += (s, e) => ResetGraphics();
            Get<TextBox>("BudgetBox").LostFocus += (s, e) => SaveBudget();
            Get<TextBox>("BudgetBox").KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Enter) SaveBudget(); };

            foreach (var choice in Choices)
            {
                var set = choice.Set;
                var box = Get<ComboBox>(choice.Box);
                box.SelectionChanged += (s, e) =>
                {
                    if (loading || !(box.SelectedItem is ComboBoxItem item)) return;
                    var value = (string)item.Tag;
                    if (value == "custom") { ShowOptions(); return; } // what the boxes below make, not a choice
                    set(options, value);
                    SaveOptions();
                    ShowOptions();
                    Say(System.Windows.Automation.AutomationProperties.GetName(box) + ": " + item.Content);
                };
            }
            foreach (var choice in GameChoices)
            {
                var (_, section, key) = choice;
                var box = Get<ComboBox>(choice.Box);
                box.SelectionChanged += (s, e) =>
                {
                    if (loading || !(box.SelectedItem is ComboBoxItem item)) return;
                    if (SetGameChoice(section, key, (string)item.Tag))
                        Say(System.Windows.Automation.AutomationProperties.GetName(box) + ": " + item.Content);
                    ShowGameChoices();
                };
            }
            foreach (var name in Options.AllCuts)
            {
                var cut = name;
                var box = Get<CheckBox>("OptCut_" + cut);
                box.Click += (s, e) => { options.SetCut(cut, box.IsChecked == true); SaveOptions(); ShowOptions(); };
            }
            foreach (var name in new[] { "ChkSix", "ChkSixHome" })
            {
                var box = Get<CheckBox>(name);
                box.Click += (s, e) => { options.OptiSix = box.IsChecked == true ? "on" : "off"; SaveOptions(); ShowOptions(); Say(L.T(options.OptiSix == "on" ? "OptiSIX ligado" : "OptiSIX desligado")); };
            }
            foreach (var name in new[] { "ChkMods", "ChkMods2" })
            {
                var box = Get<CheckBox>(name);
                box.Click += (s, e) => { options.Mods = box.IsChecked == true ? "on" : "off"; SaveOptions(); ShowOptions(); ShowMods(); Say(L.T(options.Mods == "on" ? "Mods: carregam na próxima partida" : "Mods: não carregam na próxima partida")); };
            }
            foreach (var preset in Presets) { var name = preset.Button; Get<Button>(name).Click += (s, e) => UsePreset(name); }
            WireSaves();
            Get<Button>("ModAdd").Click += (s, e) => AddMod();
            Get<Button>("ModFolder").Click += (s, e) => Open(mods.Folder, true);

            options = Options.Read(Path.Combine(root, "options.ini"), out var optionsError);
            ShowOptions();
            game = SavedGame(out var missing);
            Log("Vagenis580 " + (LocalVersion(root) ?? "") + (dryRun ? "  " + L.T("teste sem jogo (--dry-run)") : ""));
            card = CardName();
            if (card != null) Log(L.T("Placa: {0}", card));
            Get<TextBlock>("StatusCard").Text = card == null ? "" : card.Replace("AMD Radeon ", "");
            ShowGame();
            ShowSaves();
            ShowMods();
            if (game != null) Log(L.T("Pasta do jogo: {0}", game));
            if (FirstRun()) Log(L.T("Primeira abertura: demora mais, os shaders ainda serão compilados."));
            SetNote(null);
            ReadLastMatch();

            if (!File.Exists(Path.Combine(bin, CoreExe)))
            {
                ShowBanner(Tone.Error, L.T("Falta o bin\\{0}", CoreExe),
                    L.T("Não achei bin\\{0} ao lado do lançador, em {1}. Extraia o zip INTEIRO para uma pasta e abra o Vagenis580.exe de dentro dela (não direto de dentro do zip).", CoreExe, root), false);
                Get<Button>("PlayButton").IsEnabled = false;
            }
            else if (optionsError != null)
                ShowBanner(Tone.Warning, L.T("O options.ini tinha um erro"), L.T("{0} Usei o padrão no lugar; a próxima mudança em Opções grava o arquivo de novo.", optionsError), false);
            else if (missing != null)
                ShowBanner(Tone.Warning, L.T("O jogo não está mais na pasta escolhida"), L.T("Não achei {0} em {1}. Mostre a pasta onde ele está agora.", GameExe, missing), false);

            // The first time: the folder picker right away.
            Window.ContentRendered += (s, e) => { if (game == null && Get<Button>("PlayButton").IsEnabled) PickGame(); };

            var version = LocalVersion(root);
            if (version != null) Get<TextBlock>("VersionChip").Text = char.IsDigit(version[0]) ? "v" + version : Regex.Replace(version, @"^([A-Za-z]+)(\d)", "$1 $2");

            // Updates: the leftovers of the last one, then a look for a newer release.
            CleanUpdateLeftovers();
            if (afterUpdate)
            {
                var changes = Changes(root, LocalVersion(root));
                ShowBanner(Tone.Info, L.T("Atualizado para a {0}", LocalVersion(root) ?? L.T("versão nova")),
                    (changes.Count > 0 ? L.T("O que mudou:") + "\n" + string.Join("\n", changes.Select(c => "•  " + c)) + "\n\n" : "") +
                    L.T("Seus jogos salvos, o cache e as suas opções continuam. A primeira vez depois de uma atualização pode ser mais lenta."), false);
            }
            Get<Button>("UpdateButton").Click += (s, e) => InstallUpdate();
            Get<Button>("CheckButton").Click += (s, e) => CheckUpdate(true);
            Window.ContentRendered += (s, e) => { if (!PlayAtOnce) CheckUpdate(); };
            Window.ContentRendered += (s, e) => { if (PlayAtOnce && game != null) Play(); };
        }

        // ------------------------------------------------------------ language

        // The window's own texts as MainWindow.xaml has them (in Portuguese), to translate either way.
        readonly Dictionary<System.Windows.Documents.Run, string> runs = new Dictionary<System.Windows.Documents.Run, string>();
        readonly Dictionary<ContentControl, string> contents = new Dictionary<ContentControl, string>();
        readonly Dictionary<FrameworkElement, string> tips = new Dictionary<FrameworkElement, string>();
        readonly Dictionary<FrameworkElement, string> names = new Dictionary<FrameworkElement, string>();

        readonly Dictionary<HeaderedContentControl, string> headers = new Dictionary<HeaderedContentControl, string>();

        void CollectTexts(DependencyObject o)
        {
            if (o is TextBlock tb)
                foreach (var run in tb.Inlines.OfType<System.Windows.Documents.Run>()) runs[run] = run.Text;
            if (o is HeaderedContentControl hc && hc.Header is string h) headers[hc] = h;
            if (o is ContentControl cc && cc.Content is string c && c != "English") contents[cc] = c;
            if (o is FrameworkElement named && System.Windows.Automation.AutomationProperties.GetName(named) is string n && n.Length > 0) names[named] = n;
            if (o is FrameworkElement fe && fe.ToolTip is string t) tips[fe] = t;
            foreach (var child in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>()) CollectTexts(child);
        }

        void TranslateTexts()
        {
            foreach (var kv in runs) kv.Key.Text = L.T(kv.Value);
            foreach (var kv in contents) kv.Key.Content = L.T(kv.Value);
            foreach (var kv in headers) kv.Key.Header = L.T(kv.Value);
            foreach (var kv in names) System.Windows.Automation.AutomationProperties.SetName(kv.Key, L.T(kv.Value));
            Get<Button>("LangButton").Content = L.En ? "Português" : "English";
            foreach (var kv in tips)
            {
                kv.Key.ToolTip = L.T(kv.Value);
                if (kv.Key is Button) System.Windows.Automation.AutomationProperties.SetName(kv.Key, L.T(kv.Value)); // icon buttons: a name for screen readers
            }
        }

        /// The Português / English button: kept in options.ini, applied at once.
        void SetLanguage(string choice)
        {
            if (options == null) return;
            L.Set(choice);
            options.Language = choice;
            SaveOptions();
            TranslateTexts();
            // What the code wrote, written again in the new language.
            if (resetConfirm != null) { resetConfirm.Stop(); resetConfirm = null; }
            HideBanner();
            Get<TextBlock>("FootText").Text = "";
            foreach (var name in Choices.Select(c => c.Box).Concat(GameChoices.Select(c => c.Box))) { loading = true; Get<ComboBox>(name).SelectedIndex = -1; } // the box shows a copy of the text
            ShowOptions();
            ShowSaves();
            ShowMods();
            ShowMatch();
            if (running) ShowRunning(); else ShowGame();
            if (update != null && !updating) ShowUpdate(update);
            SetNote(noteKey);
        }

        // ------------------------------------------------------------ pages and state

        static readonly string[] Pages = { "Home", "Graphics", "OptiSix", "Mods", "System" };

        void ShowPage(string name)
        {
            foreach (var page in Pages)
                Get<FrameworkElement>("Page" + page).Visibility = page == name ? Visibility.Visible : Visibility.Collapsed;
            Get<ScrollViewer>("Scroller").ScrollToTop();
            if (name == "Mods") ShowMods(); // files may have been put there by hand
            if (name == "Graphics" || name == "System") ShowGameChoices(); // the F10 menu may have changed them
        }

        /// Each ComboBox of the window and its option; the items' Tag is the value in options.ini. The
        /// picture's four are on two pages.
        static readonly (string Box, Func<Options, string> Get, Action<Options, string> Set)[] Choices =
        {
            ("CmbResHome", o => o.Resolution, (o, v) => o.Resolution = v), ("CmbRes", o => o.Resolution, (o, v) => o.Resolution = v),
            ("CmbScaleHome", o => o.UpscalerMode, (o, v) => o.UpscalerMode = v), ("CmbScale", o => o.UpscalerMode, (o, v) => o.UpscalerMode = v),
            ("CmbUpscalerHome", o => o.Upscaler, (o, v) => o.Upscaler = v), ("CmbUpscaler", o => o.Upscaler, (o, v) => o.Upscaler = v),
            ("CmbFpsHome", o => o.FrameRate, (o, v) => o.FrameRate = v), ("CmbFps", o => o.FrameRate, (o, v) => o.FrameRate = v),
            ("CmbFg", o => o.FrameGen, (o, v) => o.FrameGen = v),
            ("CmbPacing", o => o.Pacing, (o, v) => o.Pacing = v),
            ("CmbLod", o => o.ObjectDetail, (o, v) => o.ObjectDetail = v),
            ("CmbCull", o => o.SmallCull, (o, v) => o.SmallCull = v),
            ("CmbGrass", o => o.GrassLod, (o, v) => o.GrassLod = v),
            ("CmbTexDist", o => o.TextureDistance, (o, v) => o.TextureDistance = v),
            ("CmbTexDim", o => o.MaxTexDim, (o, v) => o.MaxTexDim = v),
            ("CmbVeh", o => o.VehicleHdCount, (o, v) => o.VehicleHdCount = v),
            ("CmbGi", o => o.GiQuality, (o, v) => o.GiQuality = v),
            ("CmbCrowd", o => o.CrowdDensity, (o, v) => o.CrowdDensity = v),
            ("CmbTraffic", o => o.TrafficDensity, (o, v) => o.TrafficDensity = v),
            ("CmbView", o => o.ViewDistance, (o, v) => o.ViewDistance = v),
            ("CmbShadow", o => o.ShadowBoost, (o, v) => o.ShadowBoost = v),
            ("CmbCables", o => o.OptiMode, (o, v) => o.OptiMode = v),
            ("CmbCuts", o => o.EngineOpti, (o, v) => o.EngineOpti = v),
            ("CmbCopy", o => o.CopyQueue, (o, v) => o.CopyQueue = v),
            ("CmbBank", o => o.MeshBankMb, (o, v) => o.MeshBankMb = v),
            ("CmbMeshVs", o => o.MeshVs, (o, v) => o.MeshVs = v),
            ("CmbBarrier", o => o.MeshBarrier, (o, v) => o.MeshBarrier = v),
            ("CmbCompute", o => o.ComputeWaitMs, (o, v) => o.ComputeWaitMs = v),
            ("CmbConsole", o => o.Console, (o, v) => o.Console = v),
            ("CmbCardTimes", o => o.CardTimes, (o, v) => o.CardTimes = v),
            ("CmbFault", o => o.GpuFaultDebug, (o, v) => o.GpuFaultDebug = v),
            ("CmbExposure", o => o.Exposure, (o, v) => o.Exposure = v),
            ("CmbWindow", o => o.DisplayMode, (o, v) => o.DisplayMode = v),
            ("CmbPanel", o => o.PerfPanel, (o, v) => o.PerfPanel = v),
            ("CmbMouse", o => o.MouseSpeed, (o, v) => o.MouseSpeed = v),
            ("CmbPrompts", o => o.Prompts, (o, v) => o.Prompts = v),
        };

        /// The title's own settings the window offers: kept in settings.ini alone, the file the F10 menu
        /// keeps too, so the two never disagree. The items' Tag is the file's value.
        static readonly (string Box, string Section, string Key)[] GameChoices =
        {
            ("CmbFov", "[picture]", "fov_third_on_foot"), ("CmbFovCar", "[picture]", "fov_third_vehicle"),
            ("CmbFirst", "[picture]", "first_person"),
            ("CmbBlur", "[picture]", "motion_blur"), ("CmbFlares", "[picture]", "lens_flares"),
            ("CmbVignette", "[picture]", "vignette"), ("CmbGrain", "[picture]", "film_grain"),
            ("CmbTexDetail", "[picture]", "texture_detail"),
            ("CmbSun", "[untested]", "directional_shadow_quality"), ("CmbLocal", "[untested]", "local_shadow_quality"),
            ("CmbSoft", "[untested]", "shadow_soft_shadows"), ("CmbReflection", "[untested]", "reflection_quality"),
            ("CmbFog", "[untested]", "volumetrics_quality"), ("CmbWater", "[untested]", "water_quality"),
            ("CmbParticles", "[untested]", "particle_quality"), ("CmbTrees", "[untested]", "tree_quality"),
            ("CmbDecals", "[untested]", "decal_quality"), ("CmbPeople", "[untested]", "people_texture_limit"),
            ("CmbCarTex", "[untested]", "vehicle_texture_limit"),
        };

        /// The title's settings as settings.ini has them; with no file yet, as the first start writes it.
        void ShowGameChoices()
        {
            string text;
            try { text = File.Exists(SettingsFile) ? File.ReadAllText(SettingsFile) : SettingsSeed; }
            catch (Exception) { return; } // the game writes it: the boxes keep what they show
            var was = loading;
            loading = true;
            foreach (var choice in GameChoices)
            {
                var value = GameValue(text, choice.Key);
                var box = Get<ComboBox>(choice.Box);
                box.SelectedItem = box.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == value);
            }
            loading = was;
            ShowPresets();
        }

        bool SetGameChoice(string section, string key, string value)
        {
            if (running || CoreRunning())
            {
                Say(L.T("Feche o jogo antes: ele grava o settings.ini enquanto roda."));
                return false;
            }
            try
            {
                SeedSettings();
                var text = File.ReadAllText(SettingsFile).Replace("\r\n", "\n").Replace("\r", "\n");
                File.WriteAllText(SettingsFile, SetIniKey(text, section, key, value).Replace("\n", "\r\n"), new UTF8Encoding(false));
                return true;
            }
            catch (Exception e) { ShowBanner(Tone.Error, L.T("Não deu certo"), e.Message, false); return false; }
        }

        // ------------------------------------------------------------ presets

        /// Settings with no box, which the presets set too: the first start's value; the best preset has the title's own.
        static readonly (string Key, string Low)[] Finer =
        {
            ("lighting_quality", "low"), ("mirror_quality", "low"), ("subsurface_scatter_quality", "low"), ("tessellation", "low"),
            ("texture_quality", "low"), ("alpha_transmission", "low"), ("deepsurface_quality", "low"), ("fur_display_quality", "low"),
            ("pom_quality", "low"), ("people_props_texture_limit", "low"), ("shadow_particle_shadows", "off"),
            ("water_lighting_quality", "low"), ("water_reflection_res_x", "256"), ("water_reflection_res_y", "128"),
            ("water_reflection_ssr", "off"), ("water_simulation_quality", "low"), ("water_surface_wave_sim_quality", "low"),
        };

        /// The ready-made sets of choices, by the box that shows each; "optisix" and "cuts" are the mod's.
        /// Saves, mods, the language, the FPS limit and what keeps the card stable are never in one.
        static readonly (string Button, string Name, string Tip, Dictionary<string, string> Values)[] Presets =
        {
            ("Preset1", "Sonho Lúcido", "Tudo no mais baixo possível: 960x540, escala 33%, todos os cortes do OptiSIX e geração de quadros FSR 2x.", new Dictionary<string, string>
            {
                ["CmbRes"] = "960x540", ["CmbUpscaler"] = "dittosr", ["CmbScale"] = "ultra performance", ["CmbFg"] = "fsr",
                ["CmbLod"] = "0.25", ["CmbCull"] = "4", ["CmbGrass"] = "0.25", ["CmbTexDist"] = "0.25", ["CmbTexDim"] = "1024", ["CmbVeh"] = "0",
                ["CmbGi"] = "low", ["CmbCrowd"] = "10", ["CmbTraffic"] = "10", ["CmbView"] = "300", ["CmbShadow"] = "no-sun", ["CmbCables"] = "tier1",
                ["optisix"] = "on", ["cuts"] = string.Join(",", Options.AllCuts),
                ["CmbBlur"] = "off", ["CmbFlares"] = "off", ["CmbVignette"] = "off", ["CmbGrain"] = "off", ["CmbTexDetail"] = "2 levels down",
                ["CmbSun"] = "low", ["CmbLocal"] = "low", ["CmbSoft"] = "low", ["CmbReflection"] = "low", ["CmbFog"] = "low", ["CmbWater"] = "low",
                ["CmbParticles"] = "low", ["CmbTrees"] = "low", ["CmbDecals"] = "low", ["CmbPeople"] = "low", ["CmbCarTex"] = "low",
            }.With(Finer.Select(f => (f.Key, f.Low)))),
            // From here to the last, picture against frames; draws and people weigh more than pixels at low
            // settings (320x180 inside gave the same 13 to 20 fps as 512x288), so those are what steps up.
            // The light stays at medium: low flickered. OptiSIX is for the two light ones only (the player's rule).
            ("Preset2", "Desempenho", "Mais FPS, com imagem simples: 1280x720, escala 50%, rua quase vazia e sem sombra do sol.", new Dictionary<string, string>
            {
                ["CmbRes"] = "1280x720", ["CmbUpscaler"] = "dittosr", ["CmbScale"] = "performance", ["CmbFg"] = "off",
                ["CmbLod"] = "0.25", ["CmbCull"] = "4", ["CmbGrass"] = "0.25", ["CmbTexDist"] = "0.25", ["CmbTexDim"] = "2048", ["CmbVeh"] = "0",
                ["CmbGi"] = "medium", ["CmbCrowd"] = "10", ["CmbTraffic"] = "10", ["CmbView"] = "300", ["CmbShadow"] = "no-sun", ["CmbCables"] = "tier1",
                ["optisix"] = "on", ["cuts"] = Options.CutsClouds,
                ["CmbBlur"] = "off", ["CmbFlares"] = "off", ["CmbVignette"] = "off", ["CmbGrain"] = "off", ["CmbTexDetail"] = "2 levels down",
                ["CmbSun"] = "low", ["CmbLocal"] = "low", ["CmbSoft"] = "low", ["CmbReflection"] = "low", ["CmbFog"] = "low", ["CmbWater"] = "low",
                ["CmbParticles"] = "low", ["CmbTrees"] = "low", ["CmbDecals"] = "low", ["CmbPeople"] = "low", ["CmbCarTex"] = "low",
            }.With(Finer.Select(f => (f.Key, f.Low)))),
            ("Preset3", "Equilibrado", "Recomendado. O mais leve sem o OptiSIX: 1360x768, escala 58%, efeitos baixos e o mundo completo.", new Dictionary<string, string>
            {
                ["CmbRes"] = "1360x768", ["CmbUpscaler"] = "dittosr", ["CmbScale"] = "balanced", ["CmbFg"] = "off",
                ["CmbLod"] = "0.25", ["CmbCull"] = "4", ["CmbGrass"] = "0.5", ["CmbTexDist"] = "0.5", ["CmbTexDim"] = "2048", ["CmbVeh"] = "1",
                ["CmbGi"] = "medium", ["CmbCrowd"] = "100", ["CmbTraffic"] = "100", ["CmbView"] = "1500", ["CmbShadow"] = "normal", ["CmbCables"] = "off",
                ["optisix"] = "off", ["cuts"] = "",
                ["CmbBlur"] = "off", ["CmbFlares"] = "off", ["CmbVignette"] = "off", ["CmbGrain"] = "off", ["CmbTexDetail"] = "2 levels down",
                ["CmbSun"] = "low", ["CmbLocal"] = "low", ["CmbSoft"] = "low", ["CmbReflection"] = "low", ["CmbFog"] = "low", ["CmbWater"] = "low",
                ["CmbParticles"] = "low", ["CmbTrees"] = "low", ["CmbDecals"] = "low", ["CmbPeople"] = "medium", ["CmbCarTex"] = "medium",
            }.With(Finer.Select(f => (f.Key, f.Low)))),
            ("Preset4", "Qualidade", "Imagem melhor, menos FPS: 1360x768, escala 77%, efeitos médios, mais detalhe ao longe, sem o OptiSIX.", new Dictionary<string, string>
            {
                ["CmbRes"] = "1360x768", ["CmbUpscaler"] = "dittosr", ["CmbScale"] = "ultra quality", ["CmbFg"] = "off",
                ["CmbLod"] = "0.5", ["CmbCull"] = "2", ["CmbGrass"] = "0.75", ["CmbTexDist"] = "0.75", ["CmbTexDim"] = "2048", ["CmbVeh"] = "2",
                ["CmbGi"] = "medium", ["CmbCrowd"] = "100", ["CmbTraffic"] = "100", ["CmbView"] = "1500", ["CmbShadow"] = "normal", ["CmbCables"] = "off",
                ["optisix"] = "off", ["cuts"] = "",
                ["CmbBlur"] = "off", ["CmbFlares"] = "on", ["CmbVignette"] = "on", ["CmbGrain"] = "off", ["CmbTexDetail"] = "1 level down",
                ["CmbSun"] = "medium", ["CmbLocal"] = "medium", ["CmbSoft"] = "medium", ["CmbReflection"] = "medium", ["CmbFog"] = "medium", ["CmbWater"] = "medium",
                ["CmbParticles"] = "medium", ["CmbTrees"] = "medium", ["CmbDecals"] = "medium", ["CmbPeople"] = "medium", ["CmbCarTex"] = "medium",
            }.With(Finer.Select(f => (f.Key, "default")))),
            // The player's own pick (23/12/2026). Played for six minutes: 4.5 to 6.6 fps, 7.2 GB of the card's
            // 7.4 GB in use, no device removed. With OptiSIX off the crowd, traffic, view and cuts do nothing.
            ("Preset5", "Ultra qualidade", "A melhor imagem: 1920x1080 sem escala, texturas no máximo, efeitos altos e OptiSIX desligado. Bem mais lento.", new Dictionary<string, string>
            {
                ["CmbRes"] = "1920x1080", ["CmbUpscaler"] = "fsr", ["CmbScale"] = "native", ["CmbFg"] = "off",
                ["CmbLod"] = "1", ["CmbCull"] = "1", ["CmbGrass"] = "1", ["CmbTexDist"] = "1", ["CmbTexDim"] = "2048", ["CmbVeh"] = "4",
                ["CmbGi"] = "medium", ["CmbCrowd"] = "50", ["CmbTraffic"] = "50", ["CmbView"] = "1500", ["CmbShadow"] = "normal", ["CmbCables"] = "off",
                ["optisix"] = "off", ["cuts"] = "raytracing",
                ["CmbBlur"] = "off", ["CmbFlares"] = "on", ["CmbVignette"] = "on", ["CmbGrain"] = "off", ["CmbTexDetail"] = "default",
                ["CmbSun"] = "high", ["CmbLocal"] = "high", ["CmbSoft"] = "high", ["CmbReflection"] = "high", ["CmbFog"] = "high", ["CmbWater"] = "high",
                ["CmbParticles"] = "high", ["CmbTrees"] = "high", ["CmbDecals"] = "high", ["CmbPeople"] = "high", ["CmbCarTex"] = "high",
            }.With(Finer.Select(f => (f.Key, "default")))),
        };

        string BeforePreset => Path.Combine(root, "cache", "antes-do-preset.txt");

        string Chosen(string key, string settings)
        {
            if (key == "optisix") return options.OptiSix;
            if (key == "cuts") return options.Cuts;
            var choice = Choices.FirstOrDefault(c => c.Box == key);
            if (choice.Box != null) return choice.Get(options);
            var game = GameChoices.FirstOrDefault(c => c.Box == key);
            return GameValue(settings, game.Box != null ? game.Key : key);
        }

        static string GameValue(string settings, string key)
        {
            var m = Regex.Match(settings, @"(?m)^[ \t]*" + Regex.Escape(key) + @"[ \t]*=[ \t]*([^;#\r\n]*)");
            return m.Success ? m.Groups[1].Value.Trim() : "default";
        }

        string SettingsText() => File.Exists(SettingsFile) ? File.ReadAllText(SettingsFile) : SettingsSeed;

        void ShowPresets()
        {
            string settings;
            try { settings = SettingsText(); } catch (Exception) { return; }
            foreach (var preset in Presets)
            {
                var button = Get<Button>(preset.Button);
                bool on = preset.Values.All(v => Chosen(v.Key, settings) == v.Value);
                button.Content = L.T(preset.Name);
                button.IsEnabled = !running;
                button.BorderBrush = button.Foreground = on ? new SolidColorBrush(Color.FromRgb(0xFF, 0xC9, 0x33)) : (Brush)Window.FindResource("Ink");
                if (!on) button.BorderBrush = (Brush)Window.FindResource("Line");
                button.Tag = on;
                button.ToolTip = L.T(on ? "Em uso. Clique de novo para voltar às opções de antes." : preset.Tip);
            }
        }

        /// Puts a preset's choices in; a click on the one in use brings back what was there before it.
        void UsePreset(string button)
        {
            var preset = Presets.First(p => p.Button == button);
            if (running || CoreRunning()) { Say(L.T("Feche o jogo antes: ele grava o settings.ini enquanto roda.")); return; }
            Try(() =>
            {
                bool back = Get<Button>(button).Tag is bool on && on;
                var values = preset.Values;
                SeedSettings();
                var settings = SettingsText();
                if (back)
                {
                    if (!File.Exists(BeforePreset)) { Say(L.T("Este preset já está em uso.")); return; }
                    values = File.ReadAllLines(BeforePreset).Select(l => l.Split(new[] { '=' }, 2)).Where(p => p.Length == 2 && preset.Values.ContainsKey(p[0])).ToDictionary(p => p[0], p => p[1]);
                }
                else
                {
                    // From one preset to another, what was there before the first stays; only what it lacks is added.
                    // A preset with a few choices changed by hand still counts as that preset.
                    bool other = Presets.Any(p => p.Values.Count(v => Chosen(v.Key, settings) != v.Value) <= 6) && File.Exists(BeforePreset);
                    var kept = other ? File.ReadAllLines(BeforePreset).ToList() : new List<string>();
                    kept.AddRange(Presets.SelectMany(p => p.Values.Keys).Distinct().Where(k => !kept.Any(l => l.StartsWith(k + "="))).Select(k => k + "=" + Chosen(k, settings)).ToList());
                    Directory.CreateDirectory(Path.GetDirectoryName(BeforePreset));
                    File.WriteAllLines(BeforePreset, kept);
                }
                var text = settings.Replace("\r\n", "\n").Replace("\r", "\n");
                foreach (var v in values)
                {
                    var game = GameChoices.FirstOrDefault(c => c.Box == v.Key);
                    if (game.Box != null) text = SetIniKey(text, game.Section, game.Key, v.Value);
                    else if (Finer.Any(f => f.Key == v.Key)) text = SetIniKey(text, "[untested]", v.Key, v.Value);
                }
                File.WriteAllText(SettingsFile, text.Replace("\n", "\r\n"), new UTF8Encoding(false));
                foreach (var v in values)
                {
                    if (v.Key == "optisix") options.OptiSix = v.Value;
                    else if (v.Key == "cuts") options.Cuts = v.Value;
                    else { var choice = Choices.FirstOrDefault(c => c.Box == v.Key); if (choice.Box != null) choice.Set(options, v.Value); }
                }
                SaveOptions();
                Say(back ? L.T("As opções de antes do preset voltaram.") : L.T("Preset em uso: {0}. Clique de novo nele para voltar.", L.T(preset.Name)));
            });
            ShowOptions();
        }

        void ShowOptions()
        {
            loading = true;
            foreach (var choice in Choices)
            {
                var box = Get<ComboBox>(choice.Box);
                var value = choice.Get(options);
                box.SelectedItem = box.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == value);
            }
            // The title's own scaler always draws at two thirds: the scale is the other upscalers'.
            foreach (var name in new[] { "CmbScaleHome", "CmbScale" }) Get<ComboBox>(name).IsEnabled = options.Upscaler != "off";
            ShowGameChoices();
            loading = true;
            Get<TextBox>("BudgetBox").Text = options.StreamBudget;
            foreach (var cut in Options.AllCuts) Get<CheckBox>("OptCut_" + cut).IsChecked = options.HasCut(cut);
            bool six = options.OptiSix == "on";
            Get<CheckBox>("ChkSix").IsChecked = Get<CheckBox>("ChkSixHome").IsChecked = six;
            Get<FrameworkElement>("SixBody").IsEnabled = six;
            Get<CheckBox>("ChkMods").IsChecked = Get<CheckBox>("ChkMods2").IsChecked = options.Mods == "on";
            loading = false;
        }

        // ------------------------------------------------------------ the log box and the footer

        void Log(string line)
        {
            var box = Get<TextBox>("LogBox");
            box.AppendText((box.Text.Length > 0 ? "\r\n" : "") + line);
            box.ScrollToEnd();
        }

        /// What just happened: in the footer, seen from every page, and in the log box.
        void Say(string line)
        {
            var foot = Get<TextBlock>("FootText");
            foot.Text = line;
            foot.ToolTip = line;
            Log("> " + line);
        }

        string card;
        MatchNumbers match;

        void ReadLastMatch()
        {
            var log = Path.Combine(logs, "play.log");
            new Thread(() =>
            {
                var read = LogReader.Match(log);
                Window.Dispatcher.BeginInvoke(new Action(() => { match = read; ShowMatch(); }));
            }) { IsBackground = true }.Start();
        }

        void ShowMatch() =>
            Get<TextBlock>("LastMatch").Text = match == null ? L.T("Última partida: sem medição") :
                L.T("Última partida: {0} FPS, {1} ms por quadro", Number(match.Fps), Number(match.Ms)) + (match.CardMb > 0 ? L.T(", pico de {0} MB na placa", match.CardMb) : "");

        static string Number(double v)
        {
            var text = v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            return L.En ? text : text.Replace('.', ',');
        }

        /// The game's build, as its own MicrosoftGame.Config names it, or null.
        static string GameVersion(string folder)
        {
            try
            {
                var m = Regex.Match(File.ReadAllText(Path.Combine(folder, "MicrosoftGame.Config")), "<Identity\\s[^>]*\\bVersion=\"([0-9.]{3,20})\"");
                return m.Success ? m.Groups[1].Value : null;
            }
            catch (Exception) { return null; }
        }

        /// The card Windows draws with, by its driver's own record.
        static string CardName()
        {
            try
            {
                using var all = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}");
                string best = null;
                long most = 0;
                foreach (var name in all.GetSubKeyNames().Where(n => Regex.IsMatch(n, @"^\d{4}$")))
                {
                    using var one = all.OpenSubKey(name);
                    if (!(one?.GetValue("DriverDesc") is string desc) || !(one.GetValue("HardwareInformation.qwMemorySize") is long bytes) || bytes <= most) continue;
                    most = bytes;
                    best = desc + ", " + (bytes + (1L << 29) >> 30) + " GB";
                }
                return best;
            }
            catch (Exception) { return null; }
        }

        // ------------------------------------------------------------ starting points

        SaveStore saves;

        void WireSaves()
        {
            var box = Get<ComboBox>("CmbSave");
            box.SelectionChanged += (s, e) =>
            {
                if (loading || !(box.SelectedItem is ComboBoxItem item)) return;
                Try(() => saves.Choose((string)item.Tag));
                ShowSaves();
                Say(L.T("Começar em: {0}", SaveStore.Label(saves.Chosen)));
            };
            Get<Button>("SaveMenu").Click += (s, e) => SavesMenu((Button)s);
            Get<Button>("OpenSaves").Click += (s, e) => Open(saves.Live, true);
            Get<Button>("OpenCopies").Click += (s, e) => Open(saves.Copies, true);
            Get<Button>("PromptCancel").Click += (s, e) => Get<FrameworkElement>("Prompt").Visibility = Visibility.Collapsed;
            Get<Button>("PromptOk").Click += (s, e) => PromptDone();
            Get<TextBox>("PromptBox").KeyDown += (s, e) =>
            {
                if (e.Key == System.Windows.Input.Key.Enter) PromptDone();
                else if (e.Key == System.Windows.Input.Key.Escape) Get<FrameworkElement>("Prompt").Visibility = Visibility.Collapsed;
            };
        }

        void ShowSaves()
        {
            loading = true;
            var box = Get<ComboBox>("CmbSave");
            box.Items.Clear();
            foreach (var id in saves.Entries()) box.Items.Add(new ComboBoxItem { Tag = id, Content = SaveStore.Label(id) });
            box.SelectedItem = box.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == saves.Chosen);
            loading = false;
            var info = saves.Read(saves.Chosen);
            var title = Get<TextBlock>("SaveTitle");
            title.Text = info.Title ?? (saves.Chosen == SaveStore.NewGame ? L.T("Prólogo") : L.T("sem saves"));
            title.ToolTip = title.Text;
            Get<TextBlock>("SaveDate").Text = info.When == null ? "-" : info.When.Value.ToString("dd/MM/yyyy HH:mm") + (info.Count > 1 ? L.T(", {0} saves", info.Count) : "");
        }

        /// More saves made by players; what is downloaded there comes in with "Importar".
        const string SavesPage = "https://libertycity.net/files/gta-6/various-files/saves/";

        void SavesMenu(Button from)
        {
            var menu = new ContextMenu { PlacementTarget = from, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom, Style = (Style)Window.FindResource(typeof(ContextMenu)) };
            void Item(string text, Action act, bool on = true)
            {
                var item = new MenuItem { Header = text, IsEnabled = on, Style = (Style)Window.FindResource(typeof(MenuItem)) };
                item.Click += (s, e) => act();
                menu.Items.Add(item);
            }
            void Line() => menu.Items.Add(new Border { Height = 1, Margin = new Thickness(0, 3, 0, 3), Background = (Brush)Window.FindResource("Line"), IsHitTestVisible = false });
            var id = saves.Chosen;
            Item(L.T("Importar de um zip…"), () =>
            {
                var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "Zip|*.zip", Title = L.T("Escolha o zip do save") };
                if (dialog.ShowDialog(Window) == true) AskImport(dialog.FileName);
            });
            Item(L.T("Importar de uma pasta…"), () => { var dir = FolderPicker.Pick(Window, L.T("Escolha a pasta com o save"), null); if (dir != null) AskImport(dir); });
            Item(L.T("Guardar o momento atual…"), () => Ask(L.T("Nome deste ponto de início:"), Clean(saves.Read(saves.Active).Title), name => { saves.KeepNow(name); Added(name); }), !running && saves.Read(saves.Active).Count > 0);
            Line();
            Item(L.T("Recomeçar \"{0}\" do zero", SaveStore.Label(id)), () => Try(() => { saves.Restart(id); ShowSaves(); Say(L.T("\"{0}\" voltou ao começo. O que você jogou está em saves\\copias.", SaveStore.Label(id))); }), !running && SaveStore.HasOriginal(id));
            Item(L.T("Remover \"{0}\" da lista", SaveStore.Label(id)), () => Try(() => { saves.Remove(id); ShowSaves(); Say(L.T("\"{0}\" saiu da lista e está em saves\\copias.", id)); }), !running && id != SaveStore.NewGame && id != SaveStore.Mine);
            Line();
            Item(L.T("Procurar mais saves no site…"), () => OpenUrl(SavesPage));
            menu.IsOpen = true;
        }

        /// A title or a file's name as a name for a starting point.
        static string Clean(string text)
        {
            text = Regex.Replace(text ?? "", @"^\([^)]*\)\s*", "");
            text = string.Concat(text.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? ' ' : c));
            text = Regex.Replace(text, @"\s+", " ").Trim(' ', '.');
            return text.Length > 60 ? text.Substring(0, 60).Trim() : text;
        }

        void AskImport(string path) =>
            Ask(L.T("Nome deste ponto de início:"), Clean(Path.GetFileNameWithoutExtension(path)), name => { saves.Import(path, name); Added(name); });

        void Added(string name)
        {
            saves.Choose(name);
            ShowSaves();
            Say(L.T("Ponto de início adicionado: {0}", name));
        }

        Action<string> promptThen;

        void Ask(string question, string text, Action<string> then)
        {
            promptThen = then;
            Get<TextBlock>("PromptText").Text = question;
            var box = Get<TextBox>("PromptBox");
            box.Text = text;
            Get<FrameworkElement>("Prompt").Visibility = Visibility.Visible;
            box.Focus();
            box.SelectAll();
        }

        void PromptDone()
        {
            var name = Get<TextBox>("PromptBox").Text.Trim();
            if (!SaveStore.ValidName(name) || !saves.Free(name)) { Get<TextBlock>("PromptText").Text = L.T("Este nome já existe ou não serve para uma pasta. Escolha outro:"); return; }
            Get<FrameworkElement>("Prompt").Visibility = Visibility.Collapsed;
            Try(() => promptThen(name));
        }

        /// Runs something that touches files; its failure goes to the banner.
        bool Try(Action act)
        {
            try { act(); return true; }
            catch (Exception e) { ShowBanner(Tone.Error, L.T("Não deu certo"), e.Message, false); return false; }
        }

        // ------------------------------------------------------------ mods

        ModStore mods;

        void ShowMods()
        {
            var panel = Get<StackPanel>("ModRows");
            panel.Children.Clear();
            var rows = mods.List();
            foreach (var one in rows)
            {
                var row = one;
                var box = new CheckBox { IsChecked = row.On, IsEnabled = !running };
                System.Windows.Automation.AutomationProperties.SetName(box, row.Name);
                box.Click += (s, e) => { Try(() => { mods.Set(row, box.IsChecked == true); Say(L.T(row.On ? "{0}: desativado" : "{0}: ativado", row.Name)); }); ShowMods(); };
                var remove = new Button { Content = L.T("Remover"), IsEnabled = !running };
                remove.Click += (s, e) => { Try(() => { mods.Remove(row); Say(L.T("{0} saiu e está em mods\\removidos.", row.Name)); }); ShowMods(); };
                var line = ModRow(box, row.Name, L.T(row.Kind), row.File, L.T(!row.On ? "Desativado" : row.Spare ? "Dispensado" : row.Incomplete ? "Incompleto" : options.Mods == "on" ? "Ativo" : "Não carrega"), remove);
                if (row.Incomplete) line.ToolTip = L.T("Incompleto: falta o ViceHook.dll. Clique em Adicionar e escolha o .zip do mod.");
                if (row.Spare) line.ToolTip = L.T("O núcleo já carrega o ViceHook sozinho, então este arquivo fica de lado.");
                panel.Children.Add(line);
            }
            foreach (var known in ModStore.Catalog.Where(k => !rows.Any(r => r.Name.IndexOf(k.Match, StringComparison.OrdinalIgnoreCase) >= 0)))
            {
                var url = known.Url;
                var get = new Button { Content = L.T("Abrir site"), ToolTip = url };
                get.Click += (s, e) => OpenUrl(url);
                panel.Children.Add(ModRow(null, known.Name, L.T(known.Kind), "-", L.T("Não instalado"), get));
            }
            int on = options.Mods == "on" ? rows.Count(r => r.On && !r.Spare) : 0;
            Get<TextBlock>("StatusMods").Text = L.T("Mods: {0}", on);
            Get<Button>("ModAdd").IsEnabled = !running;
        }

        Border ModRow(CheckBox box, string name, string kind, string file, string state, Button button)
        {
            var grid = new Grid();
            foreach (var w in new[] { new GridLength(30), new GridLength(1.5, GridUnitType.Star), new GridLength(92), new GridLength(2, GridUnitType.Star), new GridLength(104), new GridLength(86) })
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = w });
            void Put(UIElement e, int column) { Grid.SetColumn(e, column); grid.Children.Add(e); }
            if (box != null) Put(box, 0);
            var muted = (Brush)Window.FindResource("Muted");
            int at = 1;
            foreach (var text in new[] { name, kind, file, state })
                Put(new TextBlock { Text = text, ToolTip = text.Length > 24 ? text : null, Foreground = at == 1 ? (Brush)Window.FindResource("Ink") : muted, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) }, at++);
            Put(button, 5);
            return new Border { Child = grid, Padding = new Thickness(14, 4, 14, 4), BorderThickness = new Thickness(0, 0, 0, 1), BorderBrush = (Brush)Window.FindResource("Line"), MinHeight = 34 };
        }

        void AddMod()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "Mods|*.asi;*.dll;*.zip", Title = L.T("Escolha o arquivo do mod") };
            if (dialog.ShowDialog(Window) == true) InstallMod(dialog.FileName);
        }

        void InstallMod(string file)
        {
            if (CoreRunning()) { ShowBanner(Tone.Warning, L.T("Feche o jogo antes de mexer nos mods."), "", false); return; }
            Try(() => Say(L.T("Mod instalado: {0}", string.Join(", ", mods.Add(file)))));
            ShowMods();
        }

        // ------------------------------------------------------------ the state of the game

        void ShowGame()
        {
            var play = Get<Button>("PlayButton");
            var folder = Get<TextBlock>("OptFolderText");
            folder.Text = game ?? L.T("Nenhuma pasta escolhida");
            folder.ToolTip = game;
            play.Content = L.T(game != null ? "Iniciar jogo" : "Escolher a pasta do jogo");
            var build = game == null ? null : GameVersion(game);
            Get<TextBlock>("StatusGame").Text = build == null ? "" : L.T("Jogo {0}", build);
            if (game != null) SetStatus(L.T("Pronto"), "Ok");
            else SetStatus(L.T("Falta a pasta do jogo"), "Error");
        }

        void ShowRunning()
        {
            Get<Button>("PlayButton").Content = L.T("Encerrar");
            SetStatus(L.T("Jogo em execução"), "Yellow");
        }

        void SetStatus(string text, string brush)
        {
            Get<TextBlock>("StatusText").Text = text;
            Get<System.Windows.Shapes.Ellipse>("StatusDot").Fill = (Brush)Window.FindResource(brush);
        }

        bool FirstRun()
        {
            var cache = Path.Combine(root, "cache");
            return !(Directory.Exists(cache) && Directory.EnumerateFileSystemEntries(cache).Any());
        }

        enum Tone { Info, Warning, Error }

        /// A warning or an error stays above the page until it is closed; plain news goes to the footer.
        void ShowBanner(Tone tone, string title, string text, bool logButtons)
        {
            if (tone == Tone.Info)
            {
                HideBanner();
                Say(title);
                foreach (var line in text.Split('\n').Where(l => l.Trim().Length > 0)) Log("  " + line);
                return;
            }
            var t = Get<TextBlock>("BannerTitle");
            t.Text = title;
            t.Foreground = (Brush)Window.FindResource(tone == Tone.Error ? "Error" : "Yellow");
            Get<TextBlock>("BannerText").Text = text;
            Get<TextBlock>("BannerText").Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
            Get<FrameworkElement>("BannerButtons").Visibility = logButtons ? Visibility.Visible : Visibility.Collapsed;
            Get<Border>("Banner").Visibility = Visibility.Visible;
            Get<TextBlock>("FootText").Text = "";
            Log("! " + title);
        }

        void HideBanner() => Get<Border>("Banner").Visibility = Visibility.Collapsed;

        // ------------------------------------------------------------ the game's folder

        string SavedGame(out string missing)
        {
            missing = null;
            try
            {
                var line = File.ReadLines(Path.Combine(root, GameDirFile)).FirstOrDefault();
                if (line == null) return null;
                line = line.Trim().Trim('﻿').Trim().Trim('"');
                if (line.Length == 0) return null;
                if (File.Exists(Path.Combine(line, GameExe))) return line;
                missing = line;
            }
            catch (Exception) { }
            return null;
        }

        /// The folder with the game in dir: dir itself or a folder right below it.
        static string FindGame(string dir)
        {
            if (File.Exists(Path.Combine(dir, GameExe))) return dir;
            try
            {
                return Directory.GetDirectories(dir).OrderBy(d => d, StringComparer.OrdinalIgnoreCase)
                    .FirstOrDefault(d => File.Exists(Path.Combine(d, GameExe)));
            }
            catch (Exception) { return null; }
        }

        bool PickGame()
        {
            var picked = FolderPicker.Pick(Window, L.T("Escolha a pasta do jogo (a que tem {0})", GameExe), game);
            if (picked == null)
            {
                if (game == null)
                    ShowBanner(Tone.Warning, L.T("Escolha a pasta do jogo para jogar"),
                        L.T("O Vagenis580 usa a sua própria cópia do jogo (build 1.0.2.1): a pasta onde está {0}.", GameExe), false);
                return false;
            }
            var found = FindGame(picked);
            if (found == null)
            {
                ShowBanner(Tone.Error, L.T("Esta pasta não tem o jogo"),
                    L.T("Não achei {0} em {1} nem nas pastas logo abaixo dela. Escolha a pasta que tem esse arquivo.", GameExe, picked), false);
                return false;
            }
            try { File.WriteAllText(Path.Combine(root, GameDirFile), found, new UTF8Encoding(false)); }
            catch (Exception e)
            {
                ShowBanner(Tone.Error, L.T("Não consegui guardar a pasta do jogo"),
                    L.T("Erro ao gravar {0}: {1} O lançador precisa de uma pasta onde possa gravar (evite Arquivos de Programas).", GameDirFile, e.Message), false);
                return false;
            }
            game = found;
            ShowGame();
            ShowBanner(Tone.Info, L.T("Pasta do jogo guardada"), found, false);
            return true;
        }

        // ------------------------------------------------------------ options

        sealed class Options
        {
            public string Console = "series-s", FrameRate = "30", StreamBudget = "2560", Language = "auto",
                MeshBankMb = "128", MeshBarrier = "default", MeshVs = "off", CopyQueue = "own", ComputeWaitMs = "50", MaxTexDim = "2048", FrameGen = "off", Pacing = "adaptive", GpuFaultDebug = "off",
                CardTimes = "off", Mods = "on",
                Resolution = "1664x936", Upscaler = "dittosr", UpscalerMode = "0.4", ObjectDetail = "0.25", SmallCull = "4",
                GrassLod = "0.25", TextureDistance = "0.5", VehicleHdCount = "2", OptiMode = "tier1",
                CrowdDensity = "25", TrafficDensity = "50", ViewDistance = "500", OptiSix = "on", ShadowBoost = "no-local", GiQuality = "medium",
                Exposure = "0.60", DisplayMode = "auto", PerfPanel = "auto", MouseSpeed = "auto", Prompts = "auto";

            public static readonly string[] Resolutions = { "default", "960x540", "1024x576", "1152x648", "1280x720", "1360x768", "1536x864", "1600x900", "1664x936", "1920x1080", "2560x1440", "3840x2160" };
            static readonly string[] Scales = { "ultra performance", "0.4", "performance", "balanced", "quality", "ultra quality", "native" };
            /// The upscaler's dispatch is what frame generation reads the frame's depth and motion from.
            public string FrameGenUsed => Upscaler == "off" ? "off" : FrameGen;

            // What the OptiSIX engine leaves out or simplifies, one name each, in the file's order.
            public const string CutsStandard = "contact,flares,coronas,postfx,water,trails,foliage,surfaces,raytracing,detail";
            public const string CutsClouds = CutsStandard + ",clouds,grass,textures";
            const string CutsPotato = CutsClouds + ",trees,peds";
            public static readonly string[] AllCuts = CutsPotato.Split(',');
            public string Cuts = CutsStandard;

            public bool HasCut(string cut) => Cuts.Split(',').Contains(cut);
            public void SetCut(string cut, bool on) => Cuts = string.Join(",", AllCuts.Where(c => c == cut ? on : HasCut(c)));
            /// Whether the engine runs with this cut: chosen, and OptiSIX is on.
            public bool Cutting(string cut) => OptiSix == "on" && HasCut(cut);

            /// The ready-made sets of cuts (the file's old engine_opti); "custom" is any other set.
            public string EngineOpti
            {
                get => Cuts == "" ? "off" : Cuts == CutsStandard ? "standard" : Cuts == CutsClouds ? "plus_clouds" : Cuts == CutsPotato ? "potato" : "custom";
                set => Cuts = value == "off" ? "" : value == "standard" ? CutsStandard : value == "plus_clouds" ? CutsClouds : CutsPotato;
            }

            public static Options Read(string file, out string error)
            {
                error = null;
                var o = new Options();
                if (!File.Exists(file)) return o;
                int n = 0;
                bool cutsRead = false;
                foreach (var raw in File.ReadAllLines(file))
                {
                    n++;
                    var line = Regex.Replace(raw, "[;#].*$", "").Trim().Trim('﻿');
                    if (line.Length == 0) continue;
                    var eq = line.IndexOf('=');
                    var key = eq < 0 ? line.ToLowerInvariant() : line.Substring(0, eq).Trim().ToLowerInvariant();
                    var value = eq < 0 ? "" : line.Substring(eq + 1).Trim().ToLowerInvariant();
                    if (key == "console" && (value == "series-s" || value == "series-x")) o.Console = value;
                    else if (key == "frame_rate" && (value == "30" || value == "40" || value == "60" || value == "120" || value == "240")) o.FrameRate = value;
                    else if (key == "stream_budget" && ValidBudget(value)) o.StreamBudget = value;
                    else if (key == "language" && (value == "auto" || value == "pt" || value == "en")) o.Language = value;
                    else if (key == "mesh_bank_mb" && (value == "64" || value == "96" || value == "128" || value == "192")) o.MeshBankMb = value;
                    else if (key == "mesh_barrier" && (value == "default" || value == "full")) o.MeshBarrier = value;
                    else if (key == "mesh_vs" && (value == "off" || value == "on")) o.MeshVs = value;
                    else if (key == "copy_queue" && (value == "own" || value == "shared")) o.CopyQueue = value;
                    else if (key == "compute_wait_ms" && (value == "50" || value == "0")) o.ComputeWaitMs = value;
                    else if (key == "max_tex_dim" && (value == "default" || value == "2048" || value == "1024")) o.MaxTexDim = value;
                    else if (key == "frame_gen" && (value == "off" || value == "ditto" || value == "fsr" || value == "mvfg")) o.FrameGen = value;
                    else if (key == "pacing" && (value == "adaptive" || value == "even" || value == "off")) o.Pacing = value;
                    else if (key == "resolution" && Resolutions.Contains(value)) o.Resolution = value;
                    else if (key == "upscaler" && (value == "off" || value == "fsr" || value == "dittosr")) o.Upscaler = value;
                    else if (key == "upscaler_mode" && Scales.Contains(value)) o.UpscalerMode = value;
                    else if (key == "exposure" && (value == "0.00" || value == "0.30" || value == "0.60" || value == "0.90" || value == "1.20")) o.Exposure = value;
                    else if (key == "display_mode" && (value == "auto" || value == "windowed" || value == "borderless")) o.DisplayMode = value;
                    else if (key == "perf_overlay" && (value == "auto" || value == "0" || value == "mini" || value == "1")) o.PerfPanel = value;
                    else if (key == "mouse_sensitivity" && (value == "auto" || value == "0.5" || value == "0.75" || value == "1" || value == "1.25" || value == "1.5" || value == "2" || value == "3")) o.MouseSpeed = value;
                    else if (key == "prompts" && (value == "auto" || value == "xbox" || value == "playstation" || value == "keys")) o.Prompts = value;
                    else if (key == "object_detail" && (value == "0.25" || value == "0.5" || value == "0.75" || value == "1")) o.ObjectDetail = value;
                    else if (key == "small_cull" && (value == "0" || value == "1" || value == "2" || value == "4")) o.SmallCull = value;
                    else if (key == "grass_lod" && (value == "0.25" || value == "0.5" || value == "0.75" || value == "1")) o.GrassLod = value;
                    else if (key == "texture_distance" && (value == "0.25" || value == "0.5" || value == "0.75" || value == "1")) o.TextureDistance = value;
                    else if (key == "vehicle_hd_count" && (value == "0" || value == "1" || value == "2" || value == "4")) o.VehicleHdCount = value;
                    // tier2 and tier3 are gone (see GameEnvironment): a file that names them gets tier1.
                    else if (key == "opti_mode" && (value == "off" || value == "tier1" || value == "tier2" || value == "tier3")) o.OptiMode = value == "off" ? "off" : "tier1";
                    else if (key == "crowd_density" && (value == "100" || value == "75" || value == "50" || value == "25" || value == "10")) o.CrowdDensity = value;
                    else if (key == "traffic_density" && (value == "100" || value == "75" || value == "50" || value == "25" || value == "10")) o.TrafficDensity = value;
                    else if (key == "view_distance" && (value == "1500" || value == "750" || value == "500" || value == "300")) o.ViewDistance = value;
                    else if (key == "engine_opti" && (value == "off" || value == "standard" || value == "plus_clouds" || value == "potato"))
                    {
                        // An older file's sets of cuts; optisix_cuts, where there is one, says it now.
                        if (!cutsRead) o.EngineOpti = value;
                    }
                    else if (key == "optisix" && (value == "on" || value == "off")) o.OptiSix = value;
                    else if (key == "optisix_cuts" && (value == "none" || value.Split(',').All(c => AllCuts.Contains(c.Trim()))))
                    {
                        cutsRead = true;
                        var named = value.Split(',').Select(c => c.Trim()).ToList();
                        o.Cuts = string.Join(",", AllCuts.Where(named.Contains));
                    }
                    else if (key == "shadow_boost" && (value == "normal" || value == "no-local" || value == "no-sun")) o.ShadowBoost = value;
                    else if (key == "gi_quality" && (value == "low" || value == "balanced" || value == "medium")) o.GiQuality = value;
                    else if (key == "gpu_fault_debug" && (value == "off" || value == "on")) o.GpuFaultDebug = value;
                    else if (key == "card_times" && (value == "off" || value == "on")) o.CardTimes = value;
                    else if (key == "mods" && (value == "off" || value == "on")) o.Mods = value;
                    else if (key == "phase_throttle") { } // gone (see GameEnvironment); older files still name it
                    else error = error ?? L.T("Linha {0} não vale: \"{1}\".", n, raw.Trim());
                }
                return o;
            }

            public static bool ValidBudget(string v) => v == "default" || Regex.IsMatch(v, "^[1-9][0-9]{0,6}$");

            public string Text() =>
                "; Opções do Vagenis580.exe: o lançador grava este arquivo.\r\n" +
                ";\r\n" +
                "; console: series-s (usa menos memória de vídeo, melhor para 8 GB) ou series-x.\r\n" +
                "; frame_rate: 30, 40, 60, 120 ou 240 (sem limite, na prática); vence o limite do menu F10.\r\n" +
                "; stream_budget: default, ou um número de MB menor que o do jogo (3977 no Series S,\r\n" +
                ";   6236 no Series X), como 2560 ou 2048, para uma RX 580 8 GB cuja memória enche.\r\n" +
                "; language: auto (a do Windows), pt ou en. / The launcher's language: auto, pt or en.\r\n" +
                "; mesh_bank_mb: 64, 96 ou 128 MB (padrão ideal: parts_a_batch ~40, sem stalls de barreira).\r\n" +
                "; upscaler: fsr (FSR 3.1.6), dittosr (DittoSR 0.7.1, leve na Polaris) ou off (o do próprio jogo, que\r\n" +
                ";   desenha sempre a 2/3 da resolução: upscaler_mode e frame_gen não valem).\r\n" +
                "; upscaler_mode: ultra performance (33%), 0.4, performance (50%), balanced (58%), quality (67%),\r\n" +
                ";   ultra quality (77%) ou native (100%, sem escala).\r\n" +
                "; resolution: default, 960x540, 1024x576, 1152x648, 1280x720, 1360x768, 1536x864, 1600x900,\r\n" +
                ";   1664x936, 1920x1080, 2560x1440 ou 3840x2160.\r\n" +
                "; exposure: brilho da imagem, 0.00, 0.30, 0.60 (padrão), 0.90 ou 1.20.\r\n" +
                "; display_mode: auto (o do menu F10), windowed ou borderless. perf_overlay: auto, 0, mini ou 1.\r\n" +
                "; mouse_sensitivity: auto (o do menu F10) ou 0.5 a 3. prompts: auto, xbox, playstation ou keys.\r\n" +
                "; mesh_barrier: default ou full (barreira UAV completa, mais estável contra device removed).\r\n" +
                "; mesh_vs: off (padrão) ou on (experimental: sem ganho de FPS na RX 580). A primeira abertura\r\n" +
                ";   depois de trocar demora mais, porque os shaders de malha são refeitos.\r\n" +
                "; copy_queue: own (padrão: as cópias da memória vão pela fila de cópia da placa, ao lado do\r\n" +
                ";   desenho) ou shared (na fila do desenho, uns 4 ms por quadro mais lento). Se a placa parar\r\n" +
                ";   com own, o lançador passa para shared sozinho e avisa.\r\n" +
                "; compute_wait_ms: 50 (padrão, sem travadas de 4+ s) ou 0 (espera completa).\r\n" +
                "; gpu_fault_debug: off ou on (ativa VKD3D_CONFIG=fault para diagnosticar travamentos da GPU).\r\n" +
                "; card_times: off ou on (grava perfil de tempo da GPU no play.log via LARP_CARD_TIMES=1).\r\n" +
                "; optisix: on ou off. off desliga o mod inteiro (população, horizonte, sombras e cortes abaixo) e\r\n" +
                ";   o jogo roda como veio; as escolhas ficam guardadas para quando voltar a on.\r\n" +
                "; optisix_cuts: o que o mod tira ou simplifica, separado por vírgulas (none = nada):\r\n" +
                ";   contact (sombras de contato), flares (reflexos de lente), coronas (brilho das luzes),\r\n" +
                ";   postfx (borrão de movimento, calor e bordas), water (espuma e poças), trails (marcas no chão),\r\n" +
                ";   foliage (sombra da grama e árvores simples), surfaces (relevo e decalques no mínimo),\r\n" +
                ";   raytracing (preparo de ray tracing, inútil na RX 580), detail (LOD de object_detail no motor),\r\n" +
                ";   clouds (nuvens), grass (grama), textures (texturas distantes), trees (árvores), peds (pessoas simples).\r\n" +
                "; mods: on ou off. off abre o jogo sem carregar nada da pasta mods.\r\n" +
                "; opti_mode: tier1 (padrão: não desenha a sombra dos cabos de poste) ou off.\r\n" +
                "; gi_quality: medium (padrão), balanced (a luz do medium com 1 amostra, para teste) ou low.\r\n" +
                ";   Com a luz em low superfícies lisas piscaram na RX 580, sem ganho medido de FPS.\r\n" +
                "\r\nconsole = " + Console + "\r\nframe_rate = " + FrameRate + "\r\nstream_budget = " + StreamBudget +
                "\r\nlanguage = " + Language + "\r\nmesh_bank_mb = " + MeshBankMb +
                "\r\nmesh_barrier = " + MeshBarrier + "\r\nmesh_vs = " + MeshVs + "\r\ncopy_queue = " + CopyQueue + "\r\ncompute_wait_ms = " + ComputeWaitMs + "\r\nmax_tex_dim = " + MaxTexDim +
                "\r\nframe_gen = " + FrameGen + "\r\npacing = " + Pacing + "\r\nresolution = " + Resolution + "\r\nupscaler = " + Upscaler + "\r\nupscaler_mode = " + UpscalerMode +
                "\r\nexposure = " + Exposure + "\r\ndisplay_mode = " + DisplayMode + "\r\nperf_overlay = " + PerfPanel +
                "\r\nmouse_sensitivity = " + MouseSpeed + "\r\nprompts = " + Prompts +
                "\r\nobject_detail = " + ObjectDetail + "\r\nsmall_cull = " + SmallCull + "\r\ngrass_lod = " + GrassLod +
                "\r\ntexture_distance = " + TextureDistance + "\r\nvehicle_hd_count = " + VehicleHdCount +
                "\r\nopti_mode = " + OptiMode +
                "\r\ncrowd_density = " + CrowdDensity +
                "\r\ntraffic_density = " + TrafficDensity +
                "\r\nview_distance = " + ViewDistance +
                "\r\noptisix = " + OptiSix +
                "\r\noptisix_cuts = " + (Cuts == "" ? "none" : Cuts) +
                "\r\nshadow_boost = " + ShadowBoost +
                "\r\ngi_quality = " + GiQuality +
                "\r\ngpu_fault_debug = " + GpuFaultDebug +
                "\r\ncard_times = " + CardTimes +
                "\r\nmods = " + Mods + "\r\n";
        }

        void SaveOptions()
        {
            try { File.WriteAllText(Path.Combine(root, "options.ini"), options.Text(), new UTF8Encoding(false)); }
            catch (Exception e) { ShowBanner(Tone.Error, L.T("Não consegui gravar o options.ini"), e.Message, false); }
        }

        void SaveBudget()
        {
            var box = Get<TextBox>("BudgetBox");
            var v = box.Text.Trim().ToLowerInvariant();
            if (v.Length == 0) v = "default";
            if (v == options.StreamBudget) return;
            if (!Options.ValidBudget(v))
            {
                box.Text = options.StreamBudget;
                Say(L.T("Streaming: use default ou um número de MB, como 2560."));
                return;
            }
            options.StreamBudget = v;
            SaveOptions();
            Say(L.T("Streaming (MB)") + ": " + v);
        }

        string SettingsFile => Path.Combine(root, "data", TitleId, "settings.ini");

        /// The package's lists of the pipelines the game really draws with (pipelines\*.txt) go into
        /// cache\pipelines, where the core reads them to compile those first. The core appends to its own
        /// lists as it plays, so only the keys it lacks are added, and nothing of its own is removed.
        void SeedPipelines()
        {
            var from = Path.Combine(root, "pipelines");
            if (!Directory.Exists(from)) return;
            var to = Path.Combine(root, "cache", "pipelines");
            foreach (var name in new[] { "drawn-pipelines.txt", "quad-pipelines.txt" })
            {
                var shipped = Path.Combine(from, name);
                if (!File.Exists(shipped)) continue;
                try
                {
                    Directory.CreateDirectory(to);
                    var target = Path.Combine(to, name);
                    var have = File.Exists(target) ? File.ReadAllText(target) : "";
                    var known = new HashSet<string>(have.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0), StringComparer.OrdinalIgnoreCase);
                    var add = new StringBuilder();
                    foreach (var line in File.ReadAllLines(shipped))
                    {
                        var key = line.Trim();
                        if (key.Length > 0 && known.Add(key)) add.Append(key).Append('\n');
                    }
                    if (add.Length == 0) continue;
                    if (have.Length > 0 && !have.EndsWith("\n")) add.Insert(0, '\n');
                    File.AppendAllText(target, add.ToString(), new UTF8Encoding(false));
                }
                catch (Exception) { } // a speed-up only: the core makes the lists itself as it plays
            }
        }

        void SeedSettings()
        {
            if (File.Exists(SettingsFile)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile));
            File.WriteAllText(SettingsFile, SettingsSeed.Replace("\r\n", "\n").Replace("\n", "\r\n"), new UTF8Encoding(false));
        }

        void SyncFrameGenSetting()
        {
            if (!File.Exists(SettingsFile)) return;
            try
            {
                var text = File.ReadAllText(SettingsFile);
                var updated = text.Replace("\r\n", "\n").Replace("\r", "\n");
                // Remove corrupted "$1..." lines left by the previous Regex "$1"+digit bug.
                updated = Regex.Replace(updated, @"(?m)^\s*\$1[^\n]*\n?", "");
                updated = SetIniKey(updated, "[picture]", "frame_generation", options.FrameGenUsed == "off" ? "off" : "2x");
                if (options.FrameGenUsed != "off") updated = SetIniKey(updated, "[picture]", "frame_generator", options.FrameGen);
                updated = SetIniKey(updated, "[picture]", "upscaler", options.Upscaler);
                updated = SetIniKey(updated, "[picture]", "upscaler_mode", options.UpscalerMode);
                if (options.Resolution != "default") updated = SetIniKey(updated, "[picture]", "resolution", options.Resolution);
                // The indirect light. Low with two samples a pixel took the RX 580 as long as medium did
                // (CS_Primary_*, 23/12/2026) and flat surfaces flickered in that build. v1.1.0, with one
                // sample, ran those passes in far less: `balanced` is medium with one, not yet played.
                updated = SetIniKey(updated, "[untested]", "global_illumination_quality", options.GiQuality == "low" ? "low" : "medium");
                updated = SetIniKey(updated, "[untested]", "ssro_sample_count", options.GiQuality == "medium" ? "2" : "1");
                // At 100% the distances are the title's own; under it, a quarter of them on top of the choice.
                bool full = options.TextureDistance == "1";
                updated = SetIniKey(updated, "[untested]", "texture_level_bias", full ? "default" : "0");
                updated = SetIniKey(updated, "[untested]", "texture_upgrades_a_frame", "5");
                updated = SetIniKey(updated, "[untested]", "lens_flares_screen_res_div_exponent", GameValue(updated, "lens_flares") == "on" ? "default" : "4");
                updated = SetIniKey(updated, "[untested]", "decoration_texture_shift", "1");
                updated = SetIniKey(updated, "[untested]", "object_detail_distance", options.ObjectDetail);
                updated = SetIniKey(updated, "[untested]", "small_cull_threshold", options.SmallCull);
                updated = SetIniKey(updated, "[untested]", "grass_lod", options.GrassLod);
                updated = SetIniKey(updated, "[untested]", "texture_distance_all", options.TextureDistance);
                updated = SetIniKey(updated, "[untested]", "texture_distance_high_mat", full ? "default" : "0.0625");
                updated = SetIniKey(updated, "[untested]", "texture_distance_medium_mat", full ? "default" : "0.125");
                updated = SetIniKey(updated, "[untested]", "texture_distance_low_mat", full ? "default" : "0.25");
                updated = SetIniKey(updated, "[untested]", "texture_distance_buildings", full ? "default" : "0.25");
                updated = SetIniKey(updated, "[untested]", "texture_distance_objects", full ? "default" : "0.25");
                updated = SetIniKey(updated, "[untested]", "texture_distance_hd_models", full ? "default" : "0.25");
                updated = SetIniKey(updated, "[untested]", "texture_distance_lone_hd", full ? "default" : "0.25");
                updated = SetIniKey(updated, "[untested]", "texture_distance_distant", full ? "default" : "1");
                updated = SetIniKey(updated, "[untested]", "texture_distance_far_1", full ? "default" : "2");
                updated = SetIniKey(updated, "[untested]", "texture_distance_far_2", full ? "default" : "4");
                updated = SetIniKey(updated, "[untested]", "texture_distance_far_3", full ? "default" : "8");
                updated = SetIniKey(updated, "[untested]", "texture_distance_far_4", full ? "default" : "16");
                updated = SetIniKey(updated, "[untested]", "vehicle_lod_bias", "0");
                updated = SetIniKey(updated, "[untested]", "damage_models_enabled", "on");
                updated = SetIniKey(updated, "[untested]", "world_height_shadow_quality", "0");
                updated = SetIniKey(updated, "[untested]", "vrs_enabled", "off");
                updated = SetIniKey(updated, "[untested]", "rt_local_shadows", "medium");
                updated = SetIniKey(updated, "[untested]", "vehicle_hd_count", options.VehicleHdCount);
                updated = updated.Replace("\n", "\r\n");
                if (updated != text) File.WriteAllText(SettingsFile, updated, new UTF8Encoding(false));
            }
            catch (Exception) { }
        }

        static string SetIniKey(string text, string section, string key, string value)
        {
            var rx = new Regex(@"(?m)^([ \t]*" + Regex.Escape(key) + @"[ \t]*=[ \t]*)[^\r\n]*");
            if (rx.IsMatch(text)) return rx.Replace(text, m => m.Groups[1].Value + value, 1);
            var secRx = new Regex(@"(?m)^([ \t]*" + Regex.Escape(section) + @"[ \t]*)$");
            if (secRx.IsMatch(text)) return secRx.Replace(text, m => m.Groups[1].Value + "\n" + key + " = " + value, 1);
            return text.TrimEnd() + "\n\n" + section + "\n" + key + " = " + value + "\n";
        }

        void ResetGraphics()
        {
            var button = Get<Button>("ResetGraphics");
            if (running)
            {
                Say(L.T("Feche o jogo antes: ele grava o settings.ini enquanto roda."));
                return;
            }
            if (resetConfirm == null)
            {
                // A second click within 5 s confirms.
                button.Content = L.T("Confirmar");
                resetConfirm = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
                resetConfirm.Tick += (s, e) => { resetConfirm.Stop(); resetConfirm = null; button.Content = L.T("Padrão RX 580"); };
                resetConfirm.Start();
                return;
            }
            resetConfirm.Stop();
            resetConfirm = null;
            button.Content = L.T("Padrão RX 580");
            try
            {
                string kept = null;
                if (File.Exists(SettingsFile))
                {
                    kept = SettingsFile + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".bak";
                    File.Move(SettingsFile, kept);
                }
                SeedSettings();
                ShowGameChoices();
                Say(L.T("Opções do F10 no padrão RX 580.") + (kept != null ? " " + L.T("As opções antigas ficaram em {0}.", Path.GetFileName(kept)) : ""));
            }
            catch (Exception e) { ShowBanner(Tone.Error, L.T("Não deu certo"), e.Message, false); }
        }

        void OpenSettings()
        {
            try { SeedSettings(); } catch (Exception) { }
            Open(SettingsFile, false);
        }

        // ------------------------------------------------------------ playing

        Dictionary<string, string> GameEnvironment()
        {
            var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (System.Collections.DictionaryEntry e in Environment.GetEnvironmentVariables())
            {
                var key = (string)e.Key;
                var upper = key.ToUpperInvariant();
                // Only the switches below: none taken over from the PC's environment.
                if (upper.StartsWith("LARP_") || upper.StartsWith("VKD3D_") || upper.StartsWith("DXVK_") || upper.StartsWith("RX580_")) continue;
                env[key] = (string)e.Value;
            }
            var set = new (string, string)[]
            {
                ("LARP_CACHE_DIR", Path.Combine(root, "cache")),
                ("LARP_DATA_DIR", Path.Combine(root, "data")),
                ("LARP_FRAME_RATE", options.FrameRate),
                ("LARP_FSR_PATH", Path.Combine(bin, "fsr")),
                ("LARP_DITTOSR_PATH", Path.Combine(bin, "dittosr")),
                // Keep LARP_DS_TRIGGERS on auto (not forced "1") so PlayStation trigger
                // hooks stay in standby on KB+M / XInput and auto-activate if a DualSense connects.
                ("LARP_PROMPTS", options.Prompts),
                ("LARP_TRAINER", "1"),
                // The game window's caption: "Americas Vagenis580 - Larp 10 fps" (a core without it ignores it).
                ("LARP_CAPTION_NAME", "Vagenis580 - Larp"),
                // D3D12 through vkd3d-proton (d3d12.dll, d3d12core.dll) and DXVK (dxgi.dll) in bin\.
                ("LARP_ALLOW_NO_RT", "1"),
                ("VKD3D_SHADER_MODEL", "6_6"),
                ("LARP_WINE_NO_SPARSE", "1"),
                ("LARP_WORKER_STACK_MB", "64"),
                ("LARP_GUARD_HOT", "20"),
                ("LARP_MENU_HOLD_MAX_S", "90"),
                ("LARP_INDIRECT_BUDGET", "24"),
                ("LARP_INDIRECT_MOST_DRAW", "20"),
                ("LARP_INDIRECT_DRAW_WORK", "23"),
                ("LARP_PIPELINE_WAIT_MS", "20"),
                ("LARP_PIPELINE_DROP_LATE", "1"),
                ("LARP_AMBIENT", "0.8"),
                ("LARP_AMBIENT_HOLD", "0.65"),
                ("LARP_AMBIENT_FLOOR", "0.11"),
                ("LARP_AMBIENT_SMOOTH", "0.12"),
                ("LARP_EXPOSURE", options.Exposure),
                // Polaris-safe level 1: skips only CSGenerateHairVB (pure RT BLAS hair VB);
                // keeps CS_ScreenProbes_TraceRays_BVH (level 2+) to avoid white screen on RX 580.
                ("LARP_RT_SKIP_DEAD", "1"),
                // Frente 10A (`LARP_PURGE_DXIL=1`): purge translated DXIL from RAM right after
                // warmup (~480 MB RAM saved on 16 GB PCs).
                ("LARP_PURGE_DXIL", "1"),
                // larp's allocator gives freed memory back to Windows after 200 ms (1000 by default) and
                // takes it page by page: less commit on 16 GB PCs (as kazin1898/Larp-Navi sets it).
                ("MIMALLOC_PURGE_DELAY", "200"),
                ("MIMALLOC_PAGE_COMMIT_ON_DEMAND", "1"),
                // Mesh programs as vertex shaders: off unless mesh_vs = on. On the RX 580 it gave no
                // FPS. The map's water and ground came out wrong without it because mesh_pull.rs read
                // two outputs of those programs in each other's place; it numbers them as the compute
                // part stores them now (`numbered`), so both modes draw the map alike.
                ("LARP_MESH_VS", options.MeshVs == "on" ? "1" : "0"),
                ("LARP_MESH_VS_MAX_KB", "32"),
                // Mesh emulation: 128 MB bank + 256 groups/draw keeps parts_a_batch ~40
                // (avoiding the 8x barrier stall seen when 64 MB + 1024 groups overflowed
                // the bank on 20-41 KB mesh_pull shaders); LARP_KEPT_MIPS_MB=384 keeps
                // VRAM ~220 MB below the previous 6.93 GB peak.
                ("LARP_MESH_BANK_MB", options.MeshBankMb),
                ("LARP_MESH_BATCH_GROUPS", "256"),
                ("LARP_MESH_BATCH", "128"),
                // Polaris queues & Frente D VRAM/RAM recovery stack:
                // - LARP_ONE_QUEUE=1: the title's compute work runs on the graphics queue, in order.
                //   larp's own copies keep a queue of theirs; `copy_queue` says which of the card's
                //   it is (VKD3D_CONFIG, below).
                // - LARP_VIEW_AGE=1 (Vodka PR #2424) + LARP_RESOLVE_CHECK=1 (Clancy v2.0.0):
                //   guards descriptor lifetime and MSAA resolves without pinning old alias pools.
                // - LARP_MEM_RECOVER=idle (Clancy v2.0.0) + LARP_KEPT_MIPS_MB=384: keeps VRAM
                //   ~650-950 MB below the 7.4 GB eviction cliff and returns spilled copies to VRAM.
                // - Disable third-party Vulkan overlay layers (OBS/RTSS) that cause TDR on amdvlk64.
                ("LARP_ONE_QUEUE", "1"),
                ("LARP_COLD_GUARD", "8"),
                ("LARP_VIEW_AGE", "1"),
                ("LARP_RESOLVE_CHECK", "1"),
                ("LARP_MEM_RECOVER", "idle"),
                ("LARP_KEPT_MIPS_MB", "160"),
                ("LARP_PACING", options.Pacing),
                ("DISABLE_VULKAN_OBS_CAPTURE", "1"),
                ("DISABLE_RTSS_LAYER", "1"),
                // With `pipeline_library_app_cache` OFF, AMD's safe cap of 8 workers (make.rs #208)
                // avoids the 4-minute menu wait of 4 workers while keeping menu RAM ~4 GB.
                ("LARP_PRELOAD_THREADS", Math.Max(2, Math.Min(Environment.ProcessorCount, 8)).ToString()),
                // Vagenis580: "err" avoids 20+ MB/session of Polaris 64KB->256KB alignment warning spam in vkd3d.log.
                ("VKD3D_DEBUG", "err"),
                ("VKD3D_LOG_FILE", Path.Combine(logs, "vkd3d.log")),
                ("DXVK_LOG_PATH", logs),
                ("DXVK_LOG_LEVEL", "error"),
            };
            foreach (var (k, v) in set) env[k] = v;
            if (options.MeshBarrier == "full") env["LARP_MESH_BARRIER"] = "full";
            if (options.ComputeWaitMs != "0") env["LARP_COMPUTE_WAIT_MS"] = options.ComputeWaitMs;
            if (options.MaxTexDim != "default") env["LARP_MAX_TEX_DIM"] = options.MaxTexDim;
            // auto: left to the F10 menu, which a variable would hold fixed.
            if (options.DisplayMode != "auto") env["LARP_DISPLAY_MODE"] = options.DisplayMode;
            if (options.PerfPanel != "auto") env["LARP_PERF_OVERLAY"] = options.PerfPanel;
            if (options.MouseSpeed != "auto") env["LARP_MOUSE_SENS"] = options.MouseSpeed;
            if (options.FrameGenUsed != "off")
            {
                env["LARP_FRAME_GENERATION"] = "2x";
                env["LARP_FRAME_GENERATOR"] = options.FrameGen;
            }
            if (options.Resolution != "default") env["LARP_RESOLUTION"] = options.Resolution;
            // Only with something to leave out: the core's shader manifest is made anew when this changes.
            if (options.Mods == "off" && mods.AnyInFolders()) env["LARP_NO_MODS"] = "1";
            if (options.CardTimes == "on" || Measure) env["LARP_CARD_TIMES"] = "1";
            if (Measure) env["LARP_CARD_TIMES_ALL"] = "1";
            // Frente C (Vagenis580 GPU Boost — static O(1) LARP_SKIP_PIPELINES in draw.rs):
            // NEVER use LARP_SKIP_PHASES on 8-worker subrender: returning 0 from phase_invoke skips
            // the title's phase-completion semaphore and triggers the 30 s watchdog (+0x23cf683) on frame 1!
            // NEVER skip volumetric distance-field/clear/cluster shaders (skip_fogvol / skip_cloudbake),
            // PS_Blit/PS_Bink (corrupts wanted-stars HUD & TV blits), or PS_PedTextured_Eight_Decals
            // (drops pedestrian draws and caused 189 ms GPU volumetric raymarch stalls on PresetUltraLow!).
            // The rule for a cut here is optisix.rs's: only what nothing reads afterwards. The power
            // lines' shadows (6 shaders) are draws into shadow maps cleared and drawn by others: fine.
            // Tiers 2 and 3 also skipped compute shaders whose buffers are read later: the vertices of
            // cut decals (CS_ProjDecalCut 3e28ebd6128bd351, 0.07 ms a frame in v1.1.0's GPU profile),
            // the particle trails' tangents and light (e91575ce58238137, 69c072bfde147108) and the
            // hits on people (eeed82b877b44b5f, e6a32775a6bb91c8). Those buffers kept old contents.
            if (options.OptiSix == "on" && options.OptiMode == "tier1")
                env["LARP_SKIP_PIPELINES"] =
                    "7eefb872d56bb1d8,32c5e0e62380b489,eab4a88c7de802ef,8c5512c9589ff899,4c7bfa5c7bc65187,fc5d110dd4d27520";
            // Native OptiSIX engine hooks (apps/larp/src/optisix.rs, build 1.0.2.1 only,
            // zero cache invalidation via RUNTIME_ONLY_PREFIXES = "LARP_OPTISIX_").
            // optisix = off: none of them is set, and the engine runs as the title has it.
            if (options.OptiSix == "on")
            {
                if (options.CrowdDensity != "100") env["LARP_OPTISIX_CROWD"] = options.CrowdDensity;
                if (options.TrafficDensity != "100") env["LARP_OPTISIX_TRAFFIC"] = options.TrafficDensity;
                if (options.ViewDistance != "1500") env["LARP_OPTISIX_VIEW_DIST"] = options.ViewDistance;
                if (options.ShadowBoost != "normal") env["LARP_OPTISIX_SHADOWS"] = options.ShadowBoost;
            }
            // NEVER set LARP_OPTISIX_NO_SSR=1 on Polaris/non-RT: skipping 0x4D57CD
            // stops CS_TemporalResolve*_Opaque* and ambient.rs Role::Reflect (clamp_spec),
            // leaving uninitialized alias-pool VRAM garbage (neon-green arm blocks & red fireflies).
            foreach (var (cut, name) in new[]
            {
                ("contact", "NO_CONTACT_SHADOWS"), ("raytracing", "NO_RT_BUILD"), ("clouds", "NO_CLOUDS"), ("grass", "NO_GRASS"),
                ("textures", "TEX_REDUCE"), ("trees", "NO_TREES"), ("peds", "SIMPLE_PEDS"),
            })
                if (options.Cutting(cut)) env["LARP_OPTISIX_" + name] = "1";
            // The groups of optisix.rs's CLEAN_PASSES.
            var passes = new[] { "flares", "coronas", "postfx", "water", "trails", "foliage", "surfaces" }.Where(options.Cutting).ToArray();
            if (passes.Length > 0) env["LARP_OPTISIX_CLEAN_PASSES"] = string.Join(",", passes);
            if (options.Cutting("detail") && options.ObjectDetail != "1") env["LARP_OPTISIX_LOD"] = options.ObjectDetail;
            // phase_throttle (LARP_SKIP_PHASES + LARP_THROTTLE_PHASES) is gone: whole phases left out
            // stop the title's watchdog as said above, and the far cascades' memory is shared, so a
            // frame that does not draw them reads something else's picture as their depth.
            // Keep vkd3d-proton on its shared global pipeline cache on native Windows
            // (never `pipeline_library_app_cache`, which adds +4.5 GB commit & pagefile stutters on 16 GB PCs).
            // copy_queue = own: larp's copies (about 45 MB a frame) take the card's copy engine, beside the
            // drawing, as in v1.1.0. `single_queue` (copy_queue = shared) puts them in the middle of the
            // drawing: about 4.5 ms a frame on the RX 580 (measured 23/12/2026). It came in against
            // DEVICE_REMOVED, but nothing logged ties the removals to the copy engine; after one the
            // launcher goes back to it by itself (GameEnded).
            // `no_staggered_submit`: without it the card gets one command buffer at a time and drains.
            // Do NOT set `defer_resource_destruction` (pinned +874 MB alias pool across frame resets ->
            // 7.17 GB VRAM thrashing in Run 4) or `avoid_image_buffer_aliasing` (halves Polaris K$ cache).
            env["VKD3D_CONFIG"] = (options.CopyQueue == "shared" ? "single_queue," : "") + "no_staggered_submit,nodxr" +
                (options.GpuFaultDebug == "on" ? ",fault" : "");
            return env;
        }

        static string Quote(string arg) => arg.Length > 0 && arg.IndexOfAny(new[] { ' ', '\t', '"' }) < 0 ? arg : "\"" + arg.Replace("\"", "\\\"") + "\"";

        string CommandLine()
        {
            var args = new List<string> { Path.Combine(bin, CoreExe), "run", Path.Combine(game, GameExe), "--execute" };
            if (options.Console == "series-s") { args.Add("--console"); args.Add("series-s"); }
            if (options.StreamBudget != "default") { args.Add("--stream-budget"); args.Add(options.StreamBudget); }
            args.Add("--");
            args.Add("-skipToIIS");
            return string.Join(" ", args.Select(Quote));
        }

        void Play()
        {
            if (running || updating) return;
            if (game == null && !PickGame()) return;
            if (!File.Exists(Path.Combine(game, GameExe)))
            {
                var missing = game;
                game = null;
                ShowGame();
                ShowBanner(Tone.Warning, L.T("O jogo não está mais na pasta escolhida"), L.T("Não achei {0} em {1}. Mostre a pasta onde ele está agora.", GameExe, missing), false);
                return;
            }
            if (CoreRunning())
            {
                ShowBanner(Tone.Warning, L.T("O jogo já está aberto"), "", false);
                return;
            }
            try
            {
                SeedSettings();
                SyncFrameGenSetting();
                foreach (var d in new[] { "cache", "data", "logs" }) Directory.CreateDirectory(Path.Combine(root, d));
                SeedPipelines();
            }
            catch (Exception e)
            {
                ShowBanner(Tone.Error, L.T("Não consegui preparar as pastas do jogo"), L.T("{0} O lançador precisa de uma pasta onde possa gravar (evite Arquivos de Programas).", e.Message), false);
                return;
            }

            var cmdline = CommandLine();
            var env = GameEnvironment();
            if (dryRun)
            {
                var plan = new StringBuilder("command: " + cmdline + "\r\ncwd: " + root + "\r\nsave: " + saves.Chosen + "\r\n");
                foreach (var kv in env.Where(kv => kv.Key.StartsWith("LARP_") || kv.Key.StartsWith("VKD3D_") || kv.Key.StartsWith("DXVK_") || kv.Key.StartsWith("DISABLE_")).OrderBy(kv => kv.Key))
                    plan.Append("env: " + kv.Key + "=" + kv.Value + "\r\n");
                File.WriteAllText(Path.Combine(logs, "launch-plan.txt"), plan.ToString(), new UTF8Encoding(false));
                ShowBanner(Tone.Info, L.T("Teste sem jogo (--dry-run)"), L.T("O comando foi gravado em logs\\launch-plan.txt; o jogo não foi aberto."), false);
                return;
            }

            // The starting point goes in only now: until here nothing of the player's was touched.
            if (!Try(() =>
            {
                if (saves.Apply()) Log(L.T("Saves trocados para \"{0}\"; cópia dos anteriores em saves\\copias.", SaveStore.Label(saves.Active)));
                mods.Prepare(options.Mods == "on");
            })) { if (PlayAtOnce) PlayAtOnce = false; return; }

            // What this run was opened with, beside its log: options.ini may change before anyone reads it.
            try { File.WriteAllText(Path.Combine(logs, "options-used.ini"), options.Text(), new UTF8Encoding(false)); }
            catch (Exception) { }

            var log = Path.Combine(logs, "play.log");
            try { child = ChildProcess.Start(cmdline, root, env, log); }
            catch (Exception e)
            {
                var why = e is IOException ? L.T("Não consegui criar logs\\play.log: {0} O jogo ainda está aberto?", e.Message)
                                           : L.T("Erro ao abrir bin\\{0}: {1} O antivírus pode ter bloqueado ou apagado o arquivo.", CoreExe, e.Message);
                ShowBanner(Tone.Error, L.T("Não consegui abrir o jogo"), why, false);
                return;
            }

            running = true;
            stopping = false;
            HideBanner();
            ShowRunning();
            ShowMods();
            Say(L.T("Iniciando o jogo: {0}", SaveStore.Label(saves.Active)));
            Window.WindowState = WindowState.Minimized;

            var waiter = new Thread(() =>
            {
                uint code = child.WaitForExit();
                Window.Dispatcher.BeginInvoke(new Action(() => GameEnded(code, log)));
            }) { IsBackground = true };
            waiter.Start();
        }

        ChildProcess child;
        bool stopping;
        DispatcherTimer stopConfirm;

        /// "Encerrar": ends the game on a second click within 5 s, since what was not saved is lost.
        void Stop()
        {
            var button = Get<Button>("PlayButton");
            if (stopConfirm == null)
            {
                button.Content = L.T("Confirmar: encerrar");
                stopConfirm = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
                stopConfirm.Tick += (s, e) => { stopConfirm.Stop(); stopConfirm = null; if (running) ShowRunning(); };
                stopConfirm.Start();
                return;
            }
            stopConfirm.Stop();
            stopConfirm = null;
            stopping = true;
            child.Kill();
        }

        void GameEnded(uint code, string log)
        {
            running = false;
            var text = LogReader.Tail(log, 512 * 1024);
            var removed = LogReader.DeviceRemoved(text);
            // The card stopped with the copies on their own queue: the next run has them on the drawing's.
            var queueBack = removed && options.CopyQueue == "own";
            if (queueBack) { options.CopyQueue = "shared"; SaveOptions(); }
            if (PlayAtOnce) { Window.Close(); return; }
            ShowOptions(); // and what the F10 menu changed
            if (stopConfirm != null) { stopConfirm.Stop(); stopConfirm = null; }
            ShowGame();
            ShowSaves();
            ShowMods();
            ReadLastMatch();
            if (Window.WindowState == WindowState.Minimized) Window.WindowState = WindowState.Normal;
            Window.Activate();

            if (removed)
            {
                ShowBanner(Tone.Error, L.T("A placa de vídeo parou (device removed)"),
                    L.T("Problema conhecido na RX 580. O save continua: é só iniciar de novo.") +
                    (queueBack ? "\n\n" + L.T("Cópias da memória (aba Sistema) mudou de Fila própria para Junto, um pouco mais lento. Se a placa parar do mesmo jeito, pode voltar.") : ""), true);
            }
            else if (stopping) Say(L.T("Jogo encerrado pelo lançador"));
            else if (code != 0)
            {
                var codeText = code > 0x7FFFFFFF ? "0x" + code.ToString("X8") : code.ToString();
                var last = LogReader.LastError(text);
                ShowBanner(Tone.Error, L.T("O jogo fechou com um erro (código {0})", codeText),
                    (last != null ? L.T("Última mensagem do log: {0}", last) + "\n\n" : "") + L.T("O log completo está em logs\\play.log."), true);
            }
            else
                ShowBanner(Tone.Info, L.T("O jogo fechou"), "", false);
        }

        // ------------------------------------------------------------ logs

        void ZipLogs()
        {
            var note = Get<TextBlock>("ZipNote");
            try
            {
                var psi = new ProcessStartInfo(Path.Combine(bin, CoreExe), "zip-logs")
                {
                    UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = root,
                    RedirectStandardOutput = true, RedirectStandardError = true,
                };
                psi.EnvironmentVariables["LARP_DATA_DIR"] = Path.Combine(root, "data");
                using var p = Process.Start(psi);
                var output = p.StandardOutput.ReadToEndAsync();
                var errors = p.StandardError.ReadToEnd();
                p.WaitForExit();
                var said = (output.Result + errors).Trim();
                if (said.Contains("No log files found yet"))
                {
                    ShowBanner(Tone.Info, L.T("Ainda não há logs"), L.T("Os logs são criados quando o jogo abre. Jogue uma vez primeiro."), false);
                    return;
                }
                var zip = new[] { logs, Path.Combine(bin, "logs"), root }
                    .Where(Directory.Exists)
                    .SelectMany(d => Directory.GetFiles(d, "larp-logs-*.zip"))
                    .OrderByDescending(File.GetLastWriteTimeUtc)
                    .FirstOrDefault();
                if (p.ExitCode != 0 || zip == null)
                {
                    ShowBanner(Tone.Error, L.T("Não consegui juntar os logs"), L.T("bin\\{0} zip-logs disse: {1}", CoreExe, said), false);
                    return;
                }
                note.Text = L.T("Zip criado: {0}", zip);
                note.ToolTip = zip;
                Say(note.Text);
                Process.Start("explorer.exe", "/select,\"" + zip + "\"");
            }
            catch (Exception e)
            {
                ShowBanner(Tone.Error, L.T("Não consegui juntar os logs"), e.Message, false);
            }
        }

        // ------------------------------------------------------------ updates
        //
        // version.txt (first line, as "beta1") is this package's version. On start the launcher asks
        // GitHub for the repository's latest release (drafts and pre-releases are not "latest"); a
        // release whose tag has a higher number (beta2 > beta1) and an LMScenova-Larp*.zip asset is
        // offered. "Atualizar agora" downloads that zip into update\, checks its SHA-256 against the
        // digest GitHub gives for the asset, unpacks it into update\new\ and swaps the files in: each
        // replaced file moves to update\backup\ first (a running exe can be moved, not overwritten),
        // and a failure moves them all back. data\, saves\, mods\, cache\, logs\, game-dir.txt and an existing
        // options.ini are never touched. Then the new launcher starts (--after-update) and this one
        // closes. Offline, a private repository or any other failure of the check: nothing is said.
        // VAGENIS580_UPDATE_URL points the check at another release JSON (tests only).

        const string Repo = "JhonyGoncalves/Vagenis580";

        sealed class UpdateInfo { public string Tag, Url, Sha256, Name; }

        /// NOVIDADES.txt (CHANGELOG.txt in English): "== beta1.1 (date) ==" then "- " lines, a line that
        /// starts with spaces going on the item above.
        static string ChangelogFile(string root)
        {
            var en = Path.Combine(root, "CHANGELOG.txt");
            var pt = Path.Combine(root, "NOVIDADES.txt");
            return L.En && File.Exists(en) || !File.Exists(pt) ? en : pt;
        }

        static List<string> Changes(string root, string version)
        {
            var items = new List<string>();
            if (version == null) return items;
            try
            {
                bool inside = false;
                foreach (var raw in File.ReadAllLines(ChangelogFile(root), Encoding.UTF8))
                {
                    var head = Regex.Match(raw, @"^==\s*(\S+)");
                    if (head.Success) { if (inside) break; inside = head.Groups[1].Value.Equals(version, StringComparison.OrdinalIgnoreCase); continue; }
                    if (!inside) continue;
                    if (raw.StartsWith("- ")) items.Add(raw.Substring(2).Trim());
                    else if (raw.StartsWith("  ") && items.Count > 0 && raw.Trim().Length > 0) items[items.Count - 1] += " " + raw.Trim();
                }
            }
            catch (Exception) { }
            return items;
        }

        void OpenUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception e) { ShowBanner(Tone.Error, L.T("Não consegui abrir {0}", url), e.Message, false); }
        }

        static string LocalVersion(string root)
        {
            try
            {
                var v = File.ReadLines(Path.Combine(root, "version.txt")).FirstOrDefault()?.Trim();
                return v != null && Regex.IsMatch(v, @"^[A-Za-z0-9._-]{1,40}$") ? v : null;
            }
            catch (Exception) { return null; }
        }

        bool checking;
        string noteKey; // what the note beside the version says (Portuguese, as L.T takes it), or null

        void SetNote(string key)
        {
            noteKey = key;
            var note = Get<TextBlock>("LatestNote");
            note.Text = (LocalVersion(root) ?? "") + (key == null ? "" : "  " + L.T(key));
        }

        /// On start (manual = false) a failure says nothing; the button beside the version (manual) says
        /// what happened either way.
        void CheckUpdate(bool manual = false)
        {
            if (checking || updating) return;
            var local = LocalVersion(root);
            if (local == null)
            {
                if (manual) SetNote("Não sei a versão deste pacote (falta o version.txt).");
                return;
            }
            var test = Environment.GetEnvironmentVariable("VAGENIS580_UPDATE_URL");
            bool testing = !string.IsNullOrWhiteSpace(test);
            var api = testing ? test.Trim() : "https://api.github.com/repos/" + Repo + "/releases/latest";
            checking = true;
            var button = Get<Button>("CheckButton");
            button.IsEnabled = false;
            if (manual) SetNote("Procurando…");
            new Thread(() =>
            {
                UpdateInfo info = null;
                bool ok = false;
                try { info = ReadRelease(Fetch(api), testing); ok = true; }
                catch (Exception) { } // offline, rate limit, GitHub down
                Window.Dispatcher.BeginInvoke(new Action(() =>
                {
                    checking = false;
                    button.IsEnabled = true;
                    if (ok && info != null && IsNewer(info.Tag, local))
                    {
                        SetNote(null);
                        ShowUpdate(info);
                        if (manual) Get<ScrollViewer>("Scroller").ScrollToTop();
                    }
                    else if (ok) SetNote("✓ versão mais recente");
                    else if (manual) SetNote("Sem resposta do GitHub. Tente de novo.");
                }));
            }) { IsBackground = true }.Start();
        }

        static HttpWebRequest Request(string url, int timeoutMs)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "Vagenis580-launcher";
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            return req;
        }

        static string Fetch(string url)
        {
            var req = Request(url, 8000);
            req.Accept = "application/vnd.github+json";
            using var resp = req.GetResponse();
            using var r = new StreamReader(resp.GetResponseStream(), Encoding.UTF8);
            return r.ReadToEnd();
        }

        static UpdateInfo ReadRelease(string json, bool testing)
        {
            if (!(new JavaScriptSerializer().DeserializeObject(json) is Dictionary<string, object> release)) return null;
            if (!(release.TryGetValue("tag_name", out var t) && t is string tag && Regex.IsMatch(tag, @"^[A-Za-z0-9._-]{1,40}$"))) return null;
            if (!(release.TryGetValue("assets", out var a) && a is object[] assets)) return null;
            foreach (var o in assets)
            {
                if (!(o is Dictionary<string, object> asset)) continue;
                var name = asset.TryGetValue("name", out var n) ? n as string : null;
                var url = asset.TryGetValue("browser_download_url", out var u) ? u as string : null;
                if (name == null || url == null) continue;
                if (!name.StartsWith("Vagenis580", StringComparison.OrdinalIgnoreCase) || !name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) continue;
                if (!testing && !url.StartsWith("https://github.com/" + Repo + "/releases/download/", StringComparison.Ordinal)) continue;
                var digest = asset.TryGetValue("digest", out var d) ? d as string : null;
                var sha = digest != null && digest.StartsWith("sha256:", StringComparison.Ordinal) ? digest.Substring(7).ToLowerInvariant() : null;
                return new UpdateInfo { Tag = tag, Url = url, Sha256 = sha, Name = name };
            }
            return null;
        }

        /// Versions: betas (beta1) < pre-releases (1.0.0-pre.1 < 1.0.0-rc.1) < releases (1.0.0 < 1.0.1).
        public static bool IsNewer(string tag, string local)
        {
            var a = ParseVersion(tag);
            var b = ParseVersion(local);
            if (a == null || b == null) return false;
            if (a.Item1 != b.Item1) return a.Item1 > b.Item1;
            for (int i = 0; i < Math.Max(a.Item2.Count, b.Item2.Count); i++)
            {
                long x = i < a.Item2.Count ? a.Item2[i] : 0, y = i < b.Item2.Count ? b.Item2[i] : 0;
                if (x != y) return x > y;
            }
            if (a.Item3 != b.Item3) return a.Item3 > b.Item3;
            return a.Item4 > b.Item4;
        }

        /// (track: 0=legacy beta, 1=semver; core numbers; preRank: 0=pre, 1=alpha, 2=beta, 3=rc, 9=stable; preNum), or null.
        static Tuple<int, List<long>, int, long> ParseVersion(string v)
        {
            var m = Regex.Match(v ?? "", @"^(?:(beta)|v?)(\d{1,9}(?:\.\d{1,9}){0,3})(?:-(pre|alpha|beta|rc)\.?(\d{1,9})?)?$", RegexOptions.IgnoreCase);
            if (!m.Success) return null;
            int track = m.Groups[1].Success ? 0 : 1;
            var nums = m.Groups[2].Value.Split('.').Select(long.Parse).ToList();
            int preRank = 9;
            long preNum = 0;
            if (m.Groups[3].Success)
            {
                switch (m.Groups[3].Value.ToLowerInvariant())
                {
                    case "pre": preRank = 0; break;
                    case "alpha": preRank = 1; break;
                    case "beta": preRank = 2; break;
                    case "rc": preRank = 3; break;
                }
                if (m.Groups[4].Success) preNum = long.Parse(m.Groups[4].Value);
            }
            return Tuple.Create(track, nums, preRank, preNum);
        }

        void ShowUpdate(UpdateInfo info)
        {
            update = info;
            Get<TextBlock>("UpdateTitle").Text = L.T("Nova versão disponível: {0}", info.Tag);
            Get<TextBlock>("UpdateText").Text = L.T("Atualiza aqui mesmo: baixa o pacote novo e troca os arquivos. Seus jogos salvos, o cache e as suas opções continuam.");
            Get<FrameworkElement>("UpdateCard").Visibility = Visibility.Visible;
        }

        bool CoreRunning()
        {
            var bin = Path.Combine(root, "bin");
            foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(CoreExe)))
            {
                try { if (p.MainModule.FileName.StartsWith(bin, StringComparison.OrdinalIgnoreCase)) return true; }
                catch (Exception) { return true; } // can't tell: assume it is ours
            }
            return false;
        }

        void InstallUpdate()
        {
            if (update == null || updating) return;
            if (running || CoreRunning())
            {
                ShowBanner(Tone.Warning, L.T("Feche o jogo antes de atualizar"), L.T("A atualização troca os arquivos do bin, que o jogo usa enquanto está aberto."), false);
                return;
            }
            updating = true;
            var info = update;
            var button = Get<Button>("UpdateButton");
            var text = Get<TextBlock>("UpdateText");
            button.IsEnabled = false;
            Get<Button>("PlayButton").IsEnabled = false;
            text.Text = L.T("Baixando a {0}…", info.Tag);
            void Say(string s) => Window.Dispatcher.BeginInvoke(new Action(() => text.Text = s));

            new Thread(() =>
            {
                string error = null;
                try
                {
                    var dir = Path.Combine(root, "update");
                    Directory.CreateDirectory(dir);
                    var zip = Path.Combine(dir, "download.zip");
                    Download(info.Url, zip, pct => Say(L.T("Baixando a {0}… {1}%", info.Tag, pct)));
                    if (info.Sha256 != null && FileSha256(zip) != info.Sha256)
                        throw new InvalidDataException(L.T("O arquivo baixado não confere com o do GitHub (SHA-256). Tente de novo."));
                    Say(L.T("Instalando a {0}…", info.Tag));
                    Install(zip, dir);
                    try { File.Delete(zip); Directory.Delete(Path.Combine(dir, "new"), true); } catch (Exception) { }
                }
                catch (Exception e) { error = e.Message; }
                Window.Dispatcher.BeginInvoke(new Action(() => UpdateDone(info, error)));
            }) { IsBackground = true }.Start();
        }

        static void Download(string url, string file, Action<int> progress)
        {
            var req = Request(url, 30000);
            using var resp = req.GetResponse();
            long total = resp.ContentLength, got = 0;
            int last = -1;
            using var src = resp.GetResponseStream();
            using var dst = File.Create(file);
            var buffer = new byte[1 << 16];
            int n;
            while ((n = src.Read(buffer, 0, buffer.Length)) > 0)
            {
                dst.Write(buffer, 0, n);
                got += n;
                if (total > 0)
                {
                    int pct = (int)(got * 100 / total);
                    if (pct != last) { last = pct; progress(pct); }
                }
            }
            if (total > 0 && got != total) throw new IOException(L.T("O download parou no meio. Tente de novo."));
        }

        static string FileSha256(string file)
        {
            using var sha = SHA256.Create();
            using var s = File.OpenRead(file);
            return string.Concat(sha.ComputeHash(s).Select(b => b.ToString("x2")));
        }

        /// Unpacks the zip (its top folder dropped) into dir\new, then swaps the files in, with a way back.
        void Install(string zip, string dir)
        {
            var stage = Path.Combine(dir, "new");
            if (Directory.Exists(stage)) Directory.Delete(stage, true);
            Directory.CreateDirectory(stage);
            using (var archive = ZipFile.OpenRead(zip))
            {
                foreach (var entry in archive.Entries)
                {
                    var parts = entry.FullName.Replace('\\', '/').Split('/');
                    if (parts.Length < 2 || entry.FullName.EndsWith("/")) continue;
                    var inner = parts.Skip(1).ToArray();
                    if (inner.Any(p => p.Length == 0 || p == "." || p == ".." || p.Contains(':')))
                        throw new InvalidDataException(L.T("O zip tem um caminho estranho: {0}", entry.FullName));
                    var top = inner[0].ToLowerInvariant();
                    if (inner.Length > 1 && (top == "data" || top == "cache" || top == "logs" || top == "update" || top == "saves" || top == "mods")) continue;
                    if (inner.Length == 1 && top == "game-dir.txt") continue;
                    var target = Path.Combine(stage, Path.Combine(inner));
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    entry.ExtractToFile(target, true);
                }
            }
            if (!File.Exists(Path.Combine(stage, "Vagenis580.exe")) || !File.Exists(Path.Combine(stage, "version.txt")))
                throw new InvalidDataException(L.T("O zip baixado não parece ser do Vagenis580."));

            var backup = Path.Combine(dir, "backup");
            if (Directory.Exists(backup)) Directory.Delete(backup, true);
            Directory.CreateDirectory(backup);
            var placed = new List<string>();
            try
            {
                foreach (var file in Directory.EnumerateFiles(stage, "*", SearchOption.AllDirectories))
                {
                    var rel = file.Substring(stage.Length + 1);
                    var target = Path.Combine(root, rel);
                    if (rel.Equals("options.ini", StringComparison.OrdinalIgnoreCase) && File.Exists(target)) continue; // the player's options stay
                    if (File.Exists(target))
                    {
                        var keep = Path.Combine(backup, rel);
                        Directory.CreateDirectory(Path.GetDirectoryName(keep));
                        File.Move(target, keep);
                    }
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.Copy(file, target);
                    placed.Add(rel);
                }
            }
            catch (Exception)
            {
                foreach (var rel in placed)
                    try { File.Delete(Path.Combine(root, rel)); } catch (Exception) { }
                foreach (var file in Directory.EnumerateFiles(backup, "*", SearchOption.AllDirectories))
                {
                    var target = Path.Combine(root, file.Substring(backup.Length + 1));
                    try { if (!File.Exists(target)) File.Move(file, target); } catch (Exception) { }
                }
                throw;
            }
        }

        void UpdateDone(UpdateInfo info, string error)
        {
            updating = false;
            if (error != null)
            {
                Get<Button>("UpdateButton").IsEnabled = true;
                Get<Button>("PlayButton").IsEnabled = true;
                Get<TextBlock>("UpdateText").Text = L.T("A atualização não terminou. A versão atual continua como estava.");
                ShowBanner(Tone.Error, L.T("Não consegui atualizar para a {0}", info.Tag), L.T("{0} A versão atual continua como estava.", error), false);
                return;
            }
            try
            {
                Process.Start(new ProcessStartInfo(Path.Combine(root, "Vagenis580.exe"), "--after-update") { UseShellExecute = false, WorkingDirectory = root });
            }
            catch (Exception e)
            {
                ShowBanner(Tone.Warning, L.T("Atualizado para a {0}", info.Tag), L.T("Feche e abra o lançador de novo. ({0})", e.Message), false);
                return;
            }
            Window.Close();
        }

        /// update\ holds the download and the files the last update replaced: gone once a newer launcher runs.
        void CleanUpdateLeftovers()
        {
            var dir = Path.Combine(root, "update");
            if (!Directory.Exists(dir)) return;
            new Thread(() =>
            {
                for (int i = 0; i < 20; i++) // the old launcher may still be closing
                {
                    try { Directory.Delete(dir, true); return; }
                    catch (Exception) { Thread.Sleep(500); }
                }
            }) { IsBackground = true }.Start();
        }

        void Open(string path, bool create)
        {
            try
            {
                if (create) Directory.CreateDirectory(path);
                if (!File.Exists(path) && !Directory.Exists(path))
                {
                    ShowBanner(Tone.Warning, L.T("Não achei {0}", Path.GetFileName(path)), path, false);
                    return;
                }
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception e) { ShowBanner(Tone.Error, L.T("Não consegui abrir {0}", Path.GetFileName(path)), e.Message, false); }
        }

        [DllImport("shell32.dll")] static extern void SHChangeNotify(int id, uint flags, IntPtr a, IntPtr b);

        /// Windows keeps the icon it once saw at this path, also after the file changed. Once for each new
        /// launcher, it is told to read icons again (SHCNE_ASSOCCHANGED).
        void RefreshShellIcon()
        {
            try
            {
                var seen = Path.Combine(root, "cache", "launcher-icon.txt");
                var now = File.GetLastWriteTimeUtc(Assembly.GetExecutingAssembly().Location).Ticks.ToString();
                if (File.Exists(seen) && File.ReadAllText(seen) == now) return;
                Directory.CreateDirectory(Path.GetDirectoryName(seen));
                File.WriteAllText(seen, now);
                SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
            }
            catch (Exception) { } // the icon only
        }

        static BitmapSource LoadIcon()
        {
            try
            {
                using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("larp-rx580.ico");
                var decoder = new IconBitmapDecoder(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                return decoder.Frames.OrderByDescending(f => f.PixelWidth).First();
            }
            catch (Exception) { return null; }
        }
    }

    static class PresetValues
    {
        public static Dictionary<string, string> With(this Dictionary<string, string> values, IEnumerable<(string Key, string Value)> more)
        {
            foreach (var (key, value) in more) values[key] = value;
            return values;
        }
    }

    static class LogReader
    {
        /// The log's last max bytes, without the terminal's colours.
        public static string Tail(string path, long max)
        {
            try
            {
                using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                f.Seek(Math.Max(0, f.Length - max), SeekOrigin.Begin);
                using var r = new StreamReader(f, Encoding.UTF8);
                return Regex.Replace(r.ReadToEnd(), "\u001b\\[[0-9;?]*[@-~]", "");
            }
            catch (Exception) { return ""; }
        }

        /// The last match's numbers, as tests\medir.py reads them: the middle frame rate of what was played
        /// (menus, loading and the open map draw little and are left out), and the card's memory at its fullest.
        public static MatchNumbers Match(string path)
        {
            try
            {
                var frames = new Regex(@"([\d.]+) fps, ([\d.]+) ms/frame .*?, (\d+) draws/frame; dropped");
                var memory = new Regex(@"card's own in use (\d+) MB of a budget");
                var fps = new List<double>();
                var ms = new List<double>();
                int most = 0;
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var r = new StreamReader(f, Encoding.UTF8);
                for (string line; (line = r.ReadLine()) != null;)
                {
                    if (line.Contains(" ms/frame "))
                    {
                        var m = frames.Match(line);
                        if (!m.Success || int.Parse(m.Groups[3].Value) <= 800) continue;
                        fps.Add(double.Parse(m.Groups[1].Value, inv));
                        ms.Add(double.Parse(m.Groups[2].Value, inv));
                    }
                    else if (line.Contains("card's own in use"))
                    {
                        var m = memory.Match(line);
                        if (m.Success) most = Math.Max(most, int.Parse(m.Groups[1].Value));
                    }
                }
                if (fps.Count == 0) return null;
                fps.Sort();
                ms.Sort();
                return new MatchNumbers { Fps = fps[fps.Count / 2], Ms = ms[ms.Count / 2], CardMb = most };
            }
            catch (Exception) { return null; }
        }

        public static bool DeviceRemoved(string log) => log.Contains("host GPU device removed") || log.Contains("host GPU failure");

        /// larp's own "larp: ..." line, else the last ERROR line.
        public static string LastError(string log)
        {
            var lines = log.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
            var pick = lines.LastOrDefault(l => l.StartsWith("larp:") || l.StartsWith("Error:"))
                       ?? lines.LastOrDefault(l => l.Contains(" ERROR "));
            if (pick == null) return null;
            var at = pick.IndexOf(" ERROR ");
            var text = (at >= 0 ? pick.Substring(at + 7) : pick).Trim();
            return text.Length > 600 ? text.Substring(0, 600) + "…" : text;
        }
    }

    sealed class MatchNumbers { public double Fps, Ms; public int CardMb; }

    /// The game's process, started with CreateProcess so that its output goes straight into the log file
    /// (as launch-vkd3d.ps1 did), with no console: the game keeps running if the launcher is closed.
    sealed class ChildProcess
    {
        IntPtr process;

        public static ChildProcess Start(string commandLine, string dir, IDictionary<string, string> env, string logPath)
        {
            var sa = new SECURITY_ATTRIBUTES { nLength = Marshal.SizeOf(typeof(SECURITY_ATTRIBUTES)), bInheritHandle = true };
            var log = CreateFile(logPath, GENERIC_WRITE, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE, ref sa, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, IntPtr.Zero);
            if (log == INVALID_HANDLE) throw new IOException(new Win32Exception().Message);
            var nul = CreateFile("NUL", GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE, ref sa, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, IntPtr.Zero);
            try
            {
                var si = new STARTUPINFO { cb = Marshal.SizeOf(typeof(STARTUPINFO)), dwFlags = STARTF_USESTDHANDLES, hStdInput = nul, hStdOutput = log, hStdError = log };
                var block = new StringBuilder();
                foreach (var kv in env.OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase))
                    block.Append(kv.Key).Append('=').Append(kv.Value).Append('\0');
                block.Append('\0');
                var cmd = new StringBuilder(commandLine);
                if (!CreateProcess(null, cmd, IntPtr.Zero, IntPtr.Zero, true, CREATE_NO_WINDOW | CREATE_UNICODE_ENVIRONMENT | HIGH_PRIORITY_CLASS, block.ToString(), dir, ref si, out var pi))
                    throw new Win32Exception();
                CloseHandle(pi.hThread);
                return new ChildProcess { process = pi.hProcess };
            }
            finally
            {
                CloseHandle(log);
                if (nul != INVALID_HANDLE) CloseHandle(nul);
            }
        }

        public uint WaitForExit()
        {
            WaitForSingleObject(process, 0xFFFFFFFF);
            GetExitCodeProcess(process, out var code);
            CloseHandle(process);
            return code;
        }

        public void Kill() => TerminateProcess(process, 1);

        const uint GENERIC_READ = 0x80000000, GENERIC_WRITE = 0x40000000;
        const uint FILE_SHARE_READ = 1, FILE_SHARE_WRITE = 2, FILE_SHARE_DELETE = 4;
        const uint CREATE_ALWAYS = 2, OPEN_EXISTING = 3, FILE_ATTRIBUTE_NORMAL = 0x80;
        const uint STARTF_USESTDHANDLES = 0x100, CREATE_NO_WINDOW = 0x08000000, CREATE_UNICODE_ENVIRONMENT = 0x400, HIGH_PRIORITY_CLASS = 0x00000080;
        static readonly IntPtr INVALID_HANDLE = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential)]
        struct SECURITY_ATTRIBUTES { public int nLength; public IntPtr lpSecurityDescriptor; public bool bInheritHandle; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct STARTUPINFO
        {
            public int cb; public string lpReserved, lpDesktop, lpTitle;
            public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute;
            public uint dwFlags; public short wShowWindow, cbReserved2; public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct PROCESS_INFORMATION { public IntPtr hProcess, hThread; public int dwProcessId, dwThreadId; }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr CreateFile(string name, uint access, uint share, ref SECURITY_ATTRIBUTES sa, uint disposition, uint flags, IntPtr template);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool CreateProcess(string app, StringBuilder cmd, IntPtr pa, IntPtr ta, bool inherit, uint flags, string env, string dir, ref STARTUPINFO si, out PROCESS_INFORMATION pi);

        [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h, uint ms);
        [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr h, out uint code);
        [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr h, uint code);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    }

    /// The launcher's two languages. The texts are written in Portuguese (in the code and in MainWindow.xaml);
    /// English looks each one up here, {0} {1} standing for what changes. options.ini's language picks one:
    /// auto (the default) is Portuguese when Windows is in Portuguese, else English.
    static class L
    {
        public static bool En;

        public static void Init(string root)
        {
            var choice = "auto";
            try
            {
                foreach (var raw in File.ReadAllLines(Path.Combine(root, "options.ini")))
                {
                    var m = Regex.Match(raw, @"^\s*language\s*=\s*(\w+)", RegexOptions.IgnoreCase);
                    if (m.Success) choice = m.Groups[1].Value.ToLowerInvariant();
                }
            }
            catch (Exception) { }
            Set(choice);
        }

        public static void Set(string choice) =>
            En = choice == "en" || (choice != "pt" && !Portuguese());

        /// Windows in Portuguese, or set to Portuguese formats (Brazil with Windows in English).
        static bool Portuguese() =>
            System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "pt" ||
            System.Globalization.CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "pt";

        public static string T(string pt) => En && English.TryGetValue(pt, out var en) ? en : pt;
        public static string T(string pt, params object[] args) => string.Format(T(pt), args);

        static readonly Dictionary<string, string> English = new Dictionary<string, string>
        {
            ["Ligado"] = "On",
            ["Cortes prontos"] = "Ready-made cuts",
            ["Sombras de contato"] = "Contact shadows",
            ["Reflexos de lente"] = "Lens flares",
            ["Brilho das luzes"] = "Light glow",
            ["Borrão de movimento"] = "Motion blur",
            ["Espuma e poças"] = "Foam and puddles",
            ["Marcas no chão"] = "Ground marks",
            ["Folhagem simples"] = "Simple foliage",
            ["Relevo e decalques"] = "Relief and decals",
            ["Preparo de ray tracing"] = "Ray tracing setup",
            ["LOD no motor"] = "Engine LOD",
            ["Nuvens"] = "Clouds",
            ["Grama"] = "Grass",
            ["Texturas distantes"] = "Distant textures",
            ["Árvores"] = "Trees",
            ["Pessoas simples"] = "Simple people",
            ["Minimizar"] = "Minimize",
            ["Fechar"] = "Close",
            ["Licenças"] = "Licenses",
            ["Atualizar agora"] = "Update now",
            ["Salvar"] = "Save",
            ["Gráficos"] = "Graphics",
            ["Pasta do jogo"] = "Game folder",
            ["✓ versão mais recente"] = "✓ up to date",
            ["Procurando…"] = "Checking…",
            ["Sem resposta do GitHub. Tente de novo."] = "No answer from GitHub. Try again.",
            ["Não sei a versão deste pacote (falta o version.txt)."] = "This package's version is unknown (version.txt is missing).",
            ["O que mudou:"] = "What changed:",
            ["O Vagenis580 já está aberto (ou o jogo está rodando). Feche-o antes de abrir de novo."] = "Vagenis580 is already open (or the game is running). Close it before opening it again.",
            ["O lançador teve um erro inesperado e vai fechar:\n\n{0}\n\nOs detalhes estão em logs\\launcher-error.txt. Mande esse arquivo com o relato."] = "The launcher hit an unexpected error and will close:\n\n{0}\n\nThe details are in logs\\launcher-error.txt. Send that file with your report.",
            ["teste sem jogo (--dry-run)"] = "test without the game (--dry-run)",
            ["Falta o bin\\{0}"] = "bin\\{0} is missing",
            ["Não achei bin\\{0} ao lado do lançador, em {1}. Extraia o zip INTEIRO para uma pasta e abra o Vagenis580.exe de dentro dela (não direto de dentro do zip)."] = "bin\\{0} is not next to the launcher, in {1}. Extract the WHOLE zip to a folder and open Vagenis580.exe from inside it (not straight from inside the zip).",
            ["O options.ini tinha um erro"] = "options.ini had an error",
            ["{0} Usei o padrão no lugar; a próxima mudança em Opções grava o arquivo de novo."] = "{0} The defaults were used instead; the next change in Options writes the file again.",
            ["O jogo não está mais na pasta escolhida"] = "The game is no longer in the chosen folder",
            ["Não achei {0} em {1}. Mostre a pasta onde ele está agora."] = "{0} is not in {1}. Show the folder where it is now.",
            ["Atualizado para a {0}"] = "Updated to {0}",
            ["versão nova"] = "the new version",
            ["Seus jogos salvos, o cache e as suas opções continuam. A primeira vez depois de uma atualização pode ser mais lenta."] = "Your saves, the cache and your options stay. The first time after an update can be slower.",
            ["Nenhuma pasta escolhida"] = "No folder chosen",
            ["Escolher a pasta do jogo"] = "Choose the game folder",
            ["Escolha a pasta do jogo (a que tem {0})"] = "Choose the game folder (the one with {0})",
            ["Escolha a pasta do jogo para jogar"] = "Choose the game folder to play",
            ["O Vagenis580 usa a sua própria cópia do jogo (build 1.0.2.1): a pasta onde está {0}."] = "Vagenis580 uses your own copy of the game (build 1.0.2.1): the folder where {0} is.",
            ["Esta pasta não tem o jogo"] = "This folder doesn't have the game",
            ["Não achei {0} em {1} nem nas pastas logo abaixo dela. Escolha a pasta que tem esse arquivo."] = "{0} is not in {1} or in the folders right below it. Choose the folder that has that file.",
            ["Não consegui guardar a pasta do jogo"] = "Couldn't save the game folder",
            ["Erro ao gravar {0}: {1} O lançador precisa de uma pasta onde possa gravar (evite Arquivos de Programas)."] = "Error writing {0}: {1} The launcher needs a folder it can write to (avoid Program Files).",
            ["Pasta do jogo guardada"] = "Game folder saved",
            ["Linha {0} não vale: \"{1}\"."] = "Line {0} is not valid: \"{1}\".",
            ["Não consegui gravar o options.ini"] = "Couldn't write options.ini",
            ["Feche o jogo antes: ele grava o settings.ini enquanto roda."] = "Close the game first: it writes settings.ini while it runs.",
            ["As opções antigas ficaram em {0}."] = "The old settings were kept in {0}.",
            ["Não consegui preparar as pastas do jogo"] = "Couldn't prepare the game's folders",
            ["{0} O lançador precisa de uma pasta onde possa gravar (evite Arquivos de Programas)."] = "{0} The launcher needs a folder it can write to (avoid Program Files).",
            ["Teste sem jogo (--dry-run)"] = "Test without the game (--dry-run)",
            ["O comando foi gravado em logs\\launch-plan.txt; o jogo não foi aberto."] = "The command was written to logs\\launch-plan.txt; the game was not opened.",
            ["Não consegui criar logs\\play.log: {0} O jogo ainda está aberto?"] = "Couldn't create logs\\play.log: {0} Is the game still open?",
            ["Erro ao abrir bin\\{0}: {1} O antivírus pode ter bloqueado ou apagado o arquivo."] = "Error opening bin\\{0}: {1} The antivirus may have blocked or deleted the file.",
            ["Não consegui abrir o jogo"] = "Couldn't open the game",
            ["A placa de vídeo parou (device removed)"] = "The graphics card stopped (device removed)",
            ["Problema conhecido na RX 580. O save continua: é só iniciar de novo."] = "A known issue on the RX 580. The save stays: just start again.",
            ["O jogo fechou com um erro (código {0})"] = "The game closed with an error (code {0})",
            ["Última mensagem do log: {0}"] = "Last message in the log: {0}",
            ["O log completo está em logs\\play.log."] = "The full log is in logs\\play.log.",
            ["O jogo fechou"] = "The game closed",
            ["Ainda não há logs"] = "No logs yet",
            ["Os logs são criados quando o jogo abre. Jogue uma vez primeiro."] = "Logs are created when the game opens. Play once first.",
            ["Não consegui juntar os logs"] = "Couldn't collect the logs",
            ["bin\\{0} zip-logs disse: {1}"] = "bin\\{0} zip-logs said: {1}",
            ["Zip criado: {0}"] = "Zip created: {0}",
            ["Nova versão disponível: {0}"] = "New version available: {0}",
            ["Atualiza aqui mesmo: baixa o pacote novo e troca os arquivos. Seus jogos salvos, o cache e as suas opções continuam."] = "Updates right here: downloads the new package and swaps the files. Your saves, the cache and your options stay.",
            ["Feche o jogo antes de atualizar"] = "Close the game before updating",
            ["A atualização troca os arquivos do bin, que o jogo usa enquanto está aberto."] = "The update swaps the files in bin, which the game uses while it's open.",
            ["Baixando a {0}…"] = "Downloading {0}…",
            ["Baixando a {0}… {1}%"] = "Downloading {0}… {1}%",
            ["O arquivo baixado não confere com o do GitHub (SHA-256). Tente de novo."] = "The downloaded file doesn't match GitHub's (SHA-256). Try again.",
            ["Instalando a {0}…"] = "Installing {0}…",
            ["O download parou no meio. Tente de novo."] = "The download stopped halfway. Try again.",
            ["O zip tem um caminho estranho: {0}"] = "The zip has a strange path: {0}",
            ["O zip baixado não parece ser do Vagenis580."] = "The downloaded zip doesn't look like Vagenis580.",
            ["A atualização não terminou. A versão atual continua como estava."] = "The update didn't finish. The current version stays as it was.",
            ["Não consegui atualizar para a {0}"] = "Couldn't update to {0}",
            ["{0} A versão atual continua como estava."] = "{0} The current version stays as it was.",
            ["Feche e abra o lançador de novo. ({0})"] = "Close the launcher and open it again. ({0})",
            ["Não achei {0}"] = "{0} not found",
            ["Não consegui abrir {0}"] = "Couldn't open {0}",
            ["Desligado"] = "Off",
            ["Cópias da memória"] = "Memory copies",
            ["Fila própria"] = "Own queue",
            ["Junto"] = "Shared",
            ["Cópias da memória (aba Sistema) mudou de Fila própria para Junto, um pouco mais lento. Se a placa parar do mesmo jeito, pode voltar."] = "Memory copies (System tab) went from Own queue to Shared, a little slower. If the card stops all the same, you can change it back.",
            ["1920x1080: a imagem pode ficar branca por 1 a 2 minutos ao entrar no mundo."] = "1920x1080: the picture can turn white for 1 to 2 minutes when entering the world.",
            ["37%, capítulo 2"] = "37%, chapter 2",
            ["46%, capítulo 3"] = "46%, chapter 3",
            ["A cópia de {0} saiu incompleta."] = "The copy of {0} came out incomplete.",
            ["Abrir"] = "Open",
            ["Abrir pasta"] = "Open folder",
            ["Adaptado"] = "Adaptive",
            ["Adicionar .asi, .dll ou .zip"] = "Add .asi, .dll or .zip",
            ["Ajuda"] = "Help",
            ["Alterar"] = "Change",
            ["Aplica a Distância LOD também dentro do motor."] = "Applies LOD distance inside the engine too.",
            ["Arquivo"] = "File",
            ["Ativo"] = "Active",
            ["Atualização"] = "Update",
            ["Até onde o mundo é desenhado."] = "How far the world is drawn.",
            ["Até onde os objetos mantêm o detalhe."] = "How far objects keep their detail.",
            ["Baixa"] = "Low",
            ["Baixa: superfícies lisas podem piscar na RX 580."] = "Low: flat surfaces can flicker on the RX 580.",
            ["Banco de malhas"] = "Mesh bank",
            ["Barreiras"] = "Barriers",
            ["Biblioteca"] = "Library",
            ["Borrão de movimento, ar quente, bordas borradas e vinheta da mira."] = "Motion blur, heat haze, blurred edges and the aiming vignette.",
            ["Cancelar"] = "Cancel",
            ["Carregador"] = "Loader",
            ["Dispensado"] = "Not needed",
            ["O núcleo já carrega o ViceHook sozinho, então este arquivo fica de lado."] = "The core loads ViceHook by itself, so this file is left aside.",
            ["Carregar mods ao iniciar"] = "Load mods on start",
            ["Carros em detalhe"] = "Detailed cars",
            ["Começar em"] = "Start at",
            ["Começar em: {0}"] = "Start at: {0}",
            ["Completa"] = "Full",
            ["Confirmar"] = "Confirm",
            ["Confirmar: encerrar"] = "Confirm: end game",
            ["Corta até 1 px"] = "Cut up to 1 px",
            ["Corta até 2 px"] = "Cut up to 2 px",
            ["Corta até 4 px"] = "Cut up to 4 px",
            ["Cortes (marcado = sai do jogo)"] = "Cuts (checked = left out of the game)",
            ["Código"] = "Code",
            ["Código e licenças"] = "Code and licenses",
            ["Cópias dos saves"] = "Save backups",
            ["Desativado"] = "Disabled",
            ["Desenha todos"] = "Draw all",
            ["Desligada"] = "Off",
            ["Device removed: a placa para e o jogo fecha; o save continua."] = "Device removed: the card stops and the game closes; the save stays.",
            ["Diagnóstico de falha"] = "Fault diagnostics",
            ["Distância LOD"] = "LOD distance",
            ["Do jogo"] = "The game's",
            ["Encerrar"] = "End game",
            ["Equilibrada"] = "Balanced",
            ["Escala interna"] = "Render scale",
            ["Escolha a pasta com o save"] = "Choose the folder with the save",
            ["Escolha o arquivo do mod"] = "Choose the mod's file",
            ["Escolha o zip do save"] = "Choose the save's zip",
            ["Escolha outro nome."] = "Choose another name.",
            ["Escopada"] = "Scoped",
            ["Espuma da água e respingos em poças."] = "Water foam and splashes in puddles.",
            ["Este nome já existe ou não serve para uma pasta. Escolha outro:"] = "This name is taken or can't be a folder's. Choose another:",
            ["Este ponto está em uso no jogo. Escolha outro, inicie uma partida e depois remova."] = "This starting point is in use in the game. Choose another, start a match and then remove it.",
            ["Estável"] = "Stable",
            ["F10, Tinted see-through shadows: fecha o jogo. F10, nitidez do FSR: deixa a tela branca."] = "F10, Tinted see-through shadows: crashes the game. F10, FSR sharpening: turns the screen white.",
            ["Falta a pasta do jogo"] = "Game folder missing",
            ["Feche o jogo antes de mexer nos mods."] = "Close the game before changing mods.",
            ["Feche o jogo antes de mexer nos saves."] = "Close the game before changing saves.",
            ["Fila própria copia enquanto a placa desenha. Se a placa parar, volta sozinho para Junto."] = "Own queue copies while the card draws. If the card stops, it goes back to Shared by itself.",
            ["Gerar ZIP"] = "Make ZIP",
            ["Geração de quadros"] = "Frame generation",
            ["Geração de quadros: mais atraso no controle quando o FPS real é baixo."] = "Frame generation: more input lag when the real FPS is low.",
            ["Grande demais para ser um save."] = "Too big to be a save.",
            ["Grava a causa no vkd3d.log quando a placa para."] = "Writes the cause to vkd3d.log when the card stops.",
            ["Grava o tempo de cada efeito no play.log. Pesa um pouco."] = "Writes each effect's time to play.log. Costs a little.",
            ["Guardar o momento atual…"] = "Keep the current moment…",
            ["Halo em volta de postes e faróis."] = "Halo around street lamps and headlights.",
            ["Horizonte"] = "Horizon",
            ["Imagem"] = "Image",
            ["Importar de um zip…"] = "Import from a zip…",
            ["Importar de uma pasta…"] = "Import from a folder…",
            ["Iniciando o jogo: {0}"] = "Starting the game: {0}",
            ["Iniciar jogo"] = "Start game",
            ["Início do jogo"] = "Start of the game",
            ["Jogo em execução"] = "Game running",
            ["Jogo encerrado pelo lançador"] = "Game ended by the launcher",
            ["Já existe um arquivo {0} no destino."] = "There is already a file {0} there.",
            ["Ligada"] = "On",
            ["Limita a espera por shaders ainda não compilados."] = "Caps the wait for shaders not compiled yet.",
            ["Limite de FPS"] = "FPS limit",
            ["Luz"] = "Light",
            ["Luz global (GI)"] = "Global light (GI)",
            ["Medir passes da placa"] = "Time the card's passes",
            ["Memória e filas"] = "Memory and queues",
            ["Memória para texturas e modelos. 2560 é o testado em 8 GB; default usa o valor do jogo."] = "Memory for textures and models. 2560 is what was tested on 8 GB; default uses the game's value.",
            ["Meu jogo"] = "My game",
            ["Mod OptiSIX ligado"] = "OptiSIX mod on",
            ["Mod instalado: {0}"] = "Mod installed: {0}",
            ["Modo de malhas"] = "Mesh mode",
            ["Mods: carregam na próxima partida"] = "Mods: load in the next match",
            ["Mods: não carregam na próxima partida"] = "Mods: do not load in the next match",
            ["Mundo"] = "World",
            ["Máximo"] = "Maximum",
            ["Média"] = "Medium",
            ["Nenhum"] = "None",
            ["Nome"] = "Name",
            ["Nome deste ponto de início:"] = "Name of this starting point:",
            ["Não achei o arquivo do Menyoo dentro do zip."] = "Menyoo's file is not in the zip.",
            ["Não achei os saves de \"{0}\"."] = "The saves of \"{0}\" were not found.",
            ["Não carrega"] = "Not loaded",
            ["Não deu certo"] = "It didn't work",
            ["Não há nenhum mod .asi ou .dll neste zip."] = "There is no .asi or .dll mod in this zip.",
            ["Não há nenhum save completo do jogo (pastas SARC…) aí dentro."] = "There is no complete save of the game (SARC… folders) in there.",
            ["Não instalado"] = "Not installed",
            ["O jogo já está aberto"] = "The game is already open",
            ["O que mudou"] = "What changed",
            ["O zip é grande demais para um mod."] = "The zip is too big for a mod.",
            ["Objetos pequenos"] = "Small objects",
            ["OptiSIX desligado"] = "OptiSIX off",
            ["OptiSIX ligado"] = "OptiSIX on",
            ["Opções do F10"] = "F10 options",
            ["Opções do F10 no padrão RX 580."] = "F10 options back to the RX 580 defaults.",
            ["Padrão"] = "Default",
            ["Padrão + nuvens e grama"] = "Default + clouds and grass",
            ["Padrão RX 580"] = "RX 580 defaults",
            ["Partida"] = "Match",
            ["Pasta do jogo: {0}"] = "Game folder: {0}",
            ["Pasta dos saves"] = "Saves folder",
            ["Pedestres"] = "Pedestrians",
            ["Pegadas e marcas de pneu na areia e na lama."] = "Footprints and tyre marks in sand and mud.",
            ["Perfil de console"] = "Console profile",
            ["Personalizado"] = "Custom",
            ["Pessoas com o modelo simples."] = "People with the simple model.",
            ["Placa: {0}"] = "Card: {0}",
            ["Ponto de início adicionado: {0}"] = "Starting point added: {0}",
            ["População e alcance"] = "Population and range",
            ["Primeira abertura demorada: os shaders são compilados e ficam no cache."] = "Slow first start: the shaders are compiled and stay in the cache.",
            ["Primeira abertura: demora mais, os shaders ainda serão compilados."] = "First start: takes longer, the shaders are still to be compiled.",
            ["Principal"] = "Main",
            ["Problemas conhecidos"] = "Known issues",
            ["Pronto"] = "Ready",
            ["Prólogo"] = "Prologue",
            ["Qualidade"] = "Quality",
            ["Quanto da imagem a placa desenha antes do upscaler."] = "How much of the picture the card draws before the upscaler.",
            ["Quantos carros usam o modelo completo ao mesmo tempo."] = "How many cars use the full model at once.",
            ["Recomeçar \"{0}\" do zero"] = "Restart \"{0}\" from its beginning",
            ["Reflexos do sol e das luzes na lente."] = "Reflections of the sun and lights in the lens.",
            ["Registro"] = "Log",
            ["Registros"] = "Logs",
            ["Relevo das superfícies e decalques na qualidade mínima."] = "Surface relief and decals at the lowest quality.",
            ["Remover"] = "Remove",
            ["Remover \"{0}\" da lista"] = "Remove \"{0}\" from the list",
            ["Resolução"] = "Resolution",
            ["Ritmo de quadros"] = "Frame pacing",
            ["Saves trocados para \"{0}\"; cópia dos anteriores em saves\\copias."] = "Saves changed to \"{0}\"; a copy of the previous ones is in saves\\copias.",
            ["Sem postes e faróis"] = "No lamps or headlights",
            ["Sem sol"] = "No sun",
            ["Sem sombra da grama; árvores com menos detalhe."] = "No grass shadows; trees with less detail.",
            ["Series S usa menos memória da placa."] = "Series S uses less of the card's memory.",
            ["Sistema"] = "System",
            ["Situação"] = "Status",
            ["Sombra dos cabos"] = "Cable shadows",
            ["Sombra dos cabos dos postes."] = "Shadows of the power lines.",
            ["Sombra fina onde objetos e pessoas tocam o chão."] = "Thin shadow where objects and people touch the ground.",
            ["Sombras"] = "Shadows",
            ["Sombras e cortes prontos"] = "Shadows and ready-made cuts",
            ["Streaming: use default ou um número de MB, como 2560."] = "Streaming: use default or a number of MB, such as 2560.",
            ["São dois bancos deste tamanho na memória da placa."] = "There are two banks of this size in the card's memory.",
            ["Teste"] = "Test",
            ["Teste: sem ganho de FPS na RX 580; a primeira abertura depois de trocar demora mais."] = "Test: no FPS gain on the RX 580; the first start after changing it takes longer.",
            ["Teto de espera"] = "Wait cap",
            ["Teto de textura"] = "Texture cap",
            ["Texturas mais simples ao longe."] = "Simpler textures in the distance.",
            ["Tipo"] = "Type",
            ["Tira a grama."] = "Removes the grass.",
            ["Tira as nuvens volumétricas."] = "Removes the volumetric clouds.",
            ["Tira as árvores. Muda muito a imagem."] = "Removes the trees. Changes the picture a lot.",
            ["Trabalho de CPU que a RX 580 não usa. Não muda a imagem."] = "CPU work the RX 580 does not use. Does not change the picture.",
            ["Trecho"] = "Mission",
            ["Tráfego"] = "Traffic",
            ["Uniforme"] = "Even",
            ["Verificar"] = "Check",
            ["\"{0}\" saiu da lista e está em saves\\copias."] = "\"{0}\" left the list and is in saves\\copias.",
            ["\"{0}\" voltou ao começo. O que você jogou está em saves\\copias."] = "\"{0}\" is back to its beginning. What you played is in saves\\copias.",
            ["sem saves"] = "no saves",
            ["{0} saiu e está em mods\\removidos."] = "{0} is out and is in mods\\removidos.",
            ["{0} é um arquivo do próprio Vagenis580 e não pode ser trocado por um mod."] = "{0} is one of Vagenis580's own files and a mod cannot replace it.",
            ["{0}: ativado"] = "{0}: enabled",
            ["{0}: desativado"] = "{0}: disabled",
            ["Última partida: sem medição"] = "Last match: not measured",
            ["Última partida: {0} FPS, {1} ms por quadro"] = "Last match: {0} FPS, {1} ms a frame",
            ["Último save"] = "Last save",
            [", pico de {0} MB na placa"] = ", up to {0} MB on the card",
            ["Texturas ao longe"] = "Distant textures",
            ["Jogo {0}"] = "Game {0}",
            ["1 nível abaixo"] = "1 level down",
            ["2 níveis abaixo"] = "2 levels down",
            ["100% (sem escala)"] = "100% (no scaling)",
            ["100%, história completa"] = "100%, story complete",
            ["Keys, depois do prólogo"] = "Keys, after the prologue",
            ["Acima de 2 níveis abaixo a memória de 8 GB pode encher."] = "Above 2 levels down, 8 GB of card memory can fill up.",
            ["Alta"] = "High",
            ["Automático"] = "Automatic",
            ["Bordas da tela mais escuras."] = "Darker screen edges.",
            ["Borrão"] = "Motion blur",
            ["Borrão de movimento. O corte do OptiSIX também tira."] = "OptiSIX's cut removes it too.",
            ["Botões na tela"] = "Button prompts",
            ["Brilho"] = "Brightness",
            ["Campo de visão atrás do personagem. Mais largo mostra mais mundo e pesa mais."] = "Field of view behind the character. Wider shows more of the world and costs more.",
            ["Claro"] = "Bright",
            ["Completo"] = "Full",
            ["Decalques"] = "Decals",
            ["Detalhe de textura"] = "Texture detail",
            ["DittoSR pesa menos na RX 580. Desligado: o jogo desenha a 2/3 da resolução e a escala interna não vale."] = "DittoSR is lighter on the RX 580. Off: the game draws at 2/3 of the resolution and the internal scale has no effect.",
            ["Do menu F10"] = "From the F10 menu",
            ["Efeitos de tela"] = "Screen effects",
            ["Escuro"] = "Dark",
            ["Fumaça, fogo e poeira."] = "Smoke, fire and dust.",
            ["Granulação"] = "Film grain",
            ["Imagem mais fluida, com mais atraso no controle. Precisa do upscaler ligado."] = "Smoother picture, with more input delay. Needs the upscaler on.",
            ["Janela"] = "Window",
            ["Jogo"] = "Game",
            ["Neblina e raios"] = "Fog and light shafts",
            ["O corte do OptiSIX também tira."] = "OptiSIX's cut removes it too.",
            ["Painel de FPS"] = "FPS panel",
            ["Partículas"] = "Particles",
            ["Pequeno"] = "Small",
            ["Primeira pessoa"] = "First person",
            ["Reflexo de lente"] = "Lens flares",
            ["Reflexos"] = "Reflections",
            ["Sem limite"] = "No limit",
            ["Sem limite vai até 240, o máximo que o jogo aceita."] = "No limit goes up to 240, the most the game takes.",
            ["Sombra das luzes"] = "Shadows from lights",
            ["Sombra do sol"] = "Sun shadows",
            ["Sombra suave"] = "Soft shadows",
            ["Sujeira, pichações e marcas nas superfícies."] = "Dirt, graffiti and marks on surfaces.",
            ["Teclado"] = "Keyboard",
            ["Tela cheia sem borda"] = "Borderless full screen",
            ["Textura das pessoas"] = "People textures",
            ["Textura dos carros"] = "Vehicle textures",
            ["Um pouco claro"] = "Slightly bright",
            ["Um pouco escuro"] = "Slightly dark",
            ["Usa mais memória da placa."] = "Uses more card memory.",
            ["Velocidade do mouse"] = "Mouse speed",
            ["Vinheta"] = "Vignette",
            ["Visão a pé"] = "View on foot",
            ["Visão no carro"] = "View in vehicles",
            ["Água"] = "Water",
            ["Incompleto"] = "Incomplete",
            ["A pasta é grande demais para um mod."] = "The folder is too big for a mod.",
            ["Incompleto: falta o ViceHook.dll. Clique em Adicionar e escolha o .zip do mod."] = "Incomplete: ViceHook.dll is missing. Click Add and choose the mod's .zip.",
            ["Abrir site"] = "Open site",
            ["Para instalar: em Abrir site, baixe o .zip do mod. Depois clique em Adicionar e escolha esse .zip, sem extrair."] = "To install: click Open site and download the mod's .zip. Then click Add and choose that .zip, without extracting it.",
            ["65%, antes do banco"] = "65%, before the bank",
            ["Procurar mais saves no site…"] = "Find more saves on the site…",
            ["Sonho Lúcido"] = "Lucid Dream",
            ["Em uso. Clique de novo para voltar às opções de antes."] = "In use. Click again to go back to the options from before.",
            ["Tudo no mais baixo possível: 960x540, escala 33%, todos os cortes do OptiSIX e geração de quadros FSR 2x."] = "Everything as low as it goes: 960x540, 33% scale, every OptiSIX cut and FSR 2x frame generation.",
            ["Este preset já está em uso."] = "This preset is already in use.",
            ["As opções de antes do preset voltaram."] = "The options from before the preset are back.",
            ["Preset em uso: {0}. Clique de novo nele para voltar."] = "Preset in use: {0}. Click it again to go back.",
            ["Ultra qualidade"] = "Ultra quality",
            ["A melhor imagem: 1920x1080 sem escala, texturas no máximo, efeitos altos e OptiSIX desligado. Bem mais lento."] = "The best picture: 1920x1080 without scaling, full textures, high effects and OptiSIX off. Much slower.",
            ["Desempenho"] = "Performance",
            ["Mais FPS, com imagem simples: 1280x720, escala 50%, rua quase vazia e sem sombra do sol."] = "More FPS, plain picture: 1280x720, 50% scale, nearly empty streets and no sun shadow.",
            ["Equilibrado"] = "Balanced",
            ["Recomendado. O mais leve sem o OptiSIX: 1360x768, escala 58%, efeitos baixos e o mundo completo."] = "Recommended. The lightest without OptiSIX: 1360x768, 58% scale, low effects and the full world.",
            ["Imagem melhor, menos FPS: 1360x768, escala 77%, efeitos médios, mais detalhe ao longe, sem o OptiSIX."] = "Better picture, fewer FPS: 1360x768, 77% scale, medium effects, more detail far away, without OptiSIX.",
        };
    }

    /// The Windows folder picker (IFileOpenDialog with FOS_PICKFOLDERS).
    static class FolderPicker
    {
        public static string Pick(Window owner, string title, string start)
        {
            var dialog = (IFileOpenDialog)new FileOpenDialogRcw();
            try
            {
                dialog.GetOptions(out var fos);
                dialog.SetOptions(fos | 0x20 /*PICKFOLDERS*/ | 0x40 /*FORCEFILESYSTEM*/ | 0x800 /*PATHMUSTEXIST*/);
                dialog.SetTitle(title);
                dialog.SetOkButtonLabel(L.T("Usar esta pasta"));
                if (start != null && Directory.Exists(start))
                {
                    var iid = typeof(IShellItem).GUID;
                    if (SHCreateItemFromParsingName(start, IntPtr.Zero, ref iid, out var item) == 0) dialog.SetFolder(item);
                }
                var hwnd = owner != null ? new WindowInteropHelper(owner).Handle : IntPtr.Zero;
                if (dialog.Show(hwnd) != 0) return null; // cancelled
                dialog.GetResult(out var result);
                result.GetDisplayName(0x80058000 /*SIGDN_FILESYSPATH*/, out var path);
                return path;
            }
            catch (Exception) { return null; }
            finally { Marshal.ReleaseComObject(dialog); }
        }

        [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
        class FileOpenDialogRcw { }

        [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFileOpenDialog
        {
            [PreserveSig] int Show(IntPtr parent);
            void SetFileTypes(uint count, IntPtr specs);
            void SetFileTypeIndex(uint index);
            void GetFileTypeIndex(out uint index);
            void Advise(IntPtr events, out uint cookie);
            void Unadvise(uint cookie);
            void SetOptions(uint fos);
            void GetOptions(out uint fos);
            void SetDefaultFolder(IShellItem item);
            void SetFolder(IShellItem item);
            void GetFolder(out IShellItem item);
            void GetCurrentSelection(out IShellItem item);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
            void GetResult(out IShellItem item);
            void AddPlace(IShellItem item, int where);
            void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string ext);
            void Close(int hr);
            void SetClientGuid(ref Guid guid);
            void ClearClientData();
            void SetFilter(IntPtr filter);
            void GetResults(out IntPtr items);
            void GetSelectedItems(out IntPtr items);
        }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem
        {
            void BindToHandler(IntPtr bc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
            void GetParent(out IShellItem parent);
            void GetDisplayName(uint sigdn, [MarshalAs(UnmanagedType.LPWStr)] out string name);
            void GetAttributes(uint mask, out uint attributes);
            void Compare(IShellItem other, uint hint, out int order);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHCreateItemFromParsingName(string path, IntPtr bc, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IShellItem item);
    }
}
