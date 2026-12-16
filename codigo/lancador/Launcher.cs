// Vagenis580.exe: the launcher of the larp RX 580 test build.
// Copyright (C) 2026 Vagenis580 / larp RX 580 port. GPL-3.0-or-later (see licencas\).
//
// In place of configure.cmd + series-s.cmd (configure.ps1, launch-vkd3d.ps1): picks the game's folder
// once (the Windows folder picker), keeps it in game-dir.txt, and starts bin\Scenova-Larp.exe (the larp) run with the
// RX 580 environment of launch-vkd3d.ps1, without a console, its output in logs\play.log. Errors show in the window.
// options.ini keeps the console, the frame rate and the stream budget. The first start writes data\7952987A\settings.ini
// with lighter settings when there is none.
//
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
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]
[assembly: AssemblyInformationalVersion("1.1.0")]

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
                var ui = new LauncherWindow(AppContext.BaseDirectory, args.Contains("--dry-run"), afterUpdate);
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
global_illumination_quality = low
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
damage_models_enabled = off
decal_quality = low
decoration_texture_shift = 0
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
small_cull_threshold = 4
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
ssro_sample_count = 1
tree_quality = low
tree_tessellation_enabled = off
imposter_quality = low
vehicle_lod_bias = -1
vehicle_texture_limit = low
vehicle_hd_count = 0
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
";

        public readonly Window Window;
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
            Get<RadioButton>(L.En ? "LangEn" : "LangPt").IsChecked = true;
            Get<RadioButton>("LangPt").Checked += (s, e) => SetLanguage("pt");
            Get<RadioButton>("LangEn").Checked += (s, e) => SetLanguage("en");
            var icon = LoadIcon();
            if (icon != null)
            {
                Window.Icon = icon;
                Get<Image>("TitleIcon").Source = icon;
                Get<Image>("SideLogo").Source = icon;
            }
            if (dryRun) Get<TextBlock>("SideVersion").Text = L.T("teste sem jogo (--dry-run)");

            Get<Button>("KnownToggle").Click += (s, e) =>
            {
                var list = Get<FrameworkElement>("KnownList");
                bool open = list.Visibility != Visibility.Visible;
                list.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
                ((Button)s).Content = L.T(open ? "Mostrar menos" : "Ver todos os problemas conhecidos");
            };

            Get<Button>("MinButton").Click += (s, e) => Window.WindowState = WindowState.Minimized;
            Get<Button>("CloseButton").Click += (s, e) => Window.Close();

            foreach (var page in new[] { "Home", "Options", "Report", "Licenses" })
            {
                var name = page;
                Get<RadioButton>("Nav" + page).Checked += (s, e) => ShowPage(name);
            }

            Get<Button>("PlayButton").Click += (s, e) => Play();
            Get<Button>("ChangeFolderButton").Click += (s, e) => PickGame();
            Get<Button>("OptChangeFolder").Click += (s, e) => PickGame();
            Get<Button>("BannerZip").Click += (s, e) => ZipLogs();
            Get<Button>("BannerLogs").Click += (s, e) => Open(logs, true);
            Get<Button>("ZipButton").Click += (s, e) => ZipLogs();
            Get<Button>("LogsButton").Click += (s, e) => Open(logs, true);
            Get<Button>("OpenLicenses").Click += (s, e) => Open(Path.Combine(root, "licencas"), false);
            Get<Button>("OpenCode").Click += (s, e) => Open(Path.Combine(root, "codigo"), false);
            // The newest release on GitHub, with its notes (the package's own NOVIDADES.txt stays next to the launcher).
            Get<Button>("OpenChanges").Click += (s, e) => OpenUrl("https://github.com/" + Repo + "/releases/latest");
            Get<Button>("UpdateNotes").Click += (s, e) => { if (update != null) OpenUrl("https://github.com/" + Repo + "/releases/tag/" + update.Tag); };
            Get<Button>("OpenReadme").Click += (s, e) => Open(Path.Combine(root, L.En && File.Exists(Path.Combine(root, "README.txt")) ? "README.txt" : "LEIAME.txt"), false);
            Get<Button>("OpenSettings").Click += (s, e) => OpenSettings();
            Get<Button>("ResetGraphics").Click += (s, e) => ResetGraphics();
            Get<Button>("BudgetSave").Click += (s, e) => SaveBudget();
            Get<TextBox>("BudgetBox").KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Enter) SaveBudget(); };

            // The console and the frame rate: the same choice on two pages.
            foreach (var pair in new[] { ("HomeSeriesS", "series-s"), ("OptSeriesS", "series-s"), ("HomeSeriesX", "series-x"), ("OptSeriesX", "series-x") })
            {
                var value = pair.Item2;
                Get<RadioButton>(pair.Item1).Checked += (s, e) => { if (!loading) { options.Console = value; SaveOptions(); ShowOptions(); } };
            }
            foreach (var fps in new[] { "30", "40", "60" })
            {
                var value = fps;
                Get<RadioButton>("HomeFps" + fps).Checked += (s, e) => { if (!loading) { options.FrameRate = value; SaveOptions(); ShowOptions(); } };
                Get<RadioButton>("OptFps" + fps).Checked += (s, e) => { if (!loading) { options.FrameRate = value; SaveOptions(); ShowOptions(); } };
            }
            foreach (var mb in new[] { "96", "128", "192" })
            {
                var value = mb;
                Get<RadioButton>("OptMeshBank" + mb).Checked += (s, e) => { if (!loading) { options.MeshBankMb = value; SaveOptions(); ShowOptions(); } };
            }
            Get<RadioButton>("OptBarrierDefault").Checked += (s, e) => { if (!loading) { options.MeshBarrier = "default"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptBarrierFull").Checked += (s, e) => { if (!loading) { options.MeshBarrier = "full"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptFaultOff").Checked += (s, e) => { if (!loading) { options.GpuFaultDebug = "off"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptFaultOn").Checked += (s, e) => { if (!loading) { options.GpuFaultDebug = "on"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptComputeCap50").Checked += (s, e) => { if (!loading) { options.ComputeWaitMs = "50"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptComputeCapOff").Checked += (s, e) => { if (!loading) { options.ComputeWaitMs = "0"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptTexDimDefault").Checked += (s, e) => { if (!loading) { options.MaxTexDim = "default"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptTexDim2048").Checked += (s, e) => { if (!loading) { options.MaxTexDim = "2048"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptTexDim1024").Checked += (s, e) => { if (!loading) { options.MaxTexDim = "1024"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptFgOff").Checked += (s, e) => { if (!loading) { options.FrameGen = "off"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptFgFsr").Checked += (s, e) => { if (!loading) { options.FrameGen = "fsr"; SaveOptions(); ShowOptions(); } };
            Get<Button>("PresetUltraLow").Click += (s, e) => ApplyPreset("1280x720", "ultra performance", "0.25", "4", "0.25", "0.25", "0", "1024");
            Get<Button>("PresetBalanced").Click += (s, e) => ApplyPreset("1664x936", "performance", "0.5", "4", "0.25", "0.5", "0", "2048");
            Get<Button>("PresetQuality").Click += (s, e) => ApplyPreset("1920x1080", "balanced", "0.75", "2", "0.5", "0.75", "2", "2048");
            Get<RadioButton>("OptResDefault").Checked += (s, e) => { if (!loading) { options.Resolution = "default"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptRes720").Checked += (s, e) => { if (!loading) { options.Resolution = "1280x720"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptRes936").Checked += (s, e) => { if (!loading) { options.Resolution = "1664x936"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptRes1080").Checked += (s, e) => { if (!loading) { options.Resolution = "1920x1080"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptFsrUltraPerf").Checked += (s, e) => { if (!loading) { options.UpscalerMode = "ultra performance"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptFsrPerf").Checked += (s, e) => { if (!loading) { options.UpscalerMode = "performance"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptFsrBal").Checked += (s, e) => { if (!loading) { options.UpscalerMode = "balanced"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptFsrQual").Checked += (s, e) => { if (!loading) { options.UpscalerMode = "quality"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptLod025").Checked += (s, e) => { if (!loading) { options.ObjectDetail = "0.25"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptLod050").Checked += (s, e) => { if (!loading) { options.ObjectDetail = "0.5"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptLod075").Checked += (s, e) => { if (!loading) { options.ObjectDetail = "0.75"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptLod100").Checked += (s, e) => { if (!loading) { options.ObjectDetail = "1"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptCull4").Checked += (s, e) => { if (!loading) { options.SmallCull = "4"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptCull2").Checked += (s, e) => { if (!loading) { options.SmallCull = "2"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptCull1").Checked += (s, e) => { if (!loading) { options.SmallCull = "1"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptCull0").Checked += (s, e) => { if (!loading) { options.SmallCull = "0"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptGrass025").Checked += (s, e) => { if (!loading) { options.GrassLod = "0.25"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptGrass050").Checked += (s, e) => { if (!loading) { options.GrassLod = "0.5"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptGrass075").Checked += (s, e) => { if (!loading) { options.GrassLod = "0.75"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptGrass100").Checked += (s, e) => { if (!loading) { options.GrassLod = "1"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptTexDist025").Checked += (s, e) => { if (!loading) { options.TextureDistance = "0.25"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptTexDist050").Checked += (s, e) => { if (!loading) { options.TextureDistance = "0.5"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptTexDist075").Checked += (s, e) => { if (!loading) { options.TextureDistance = "0.75"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptTexDist100").Checked += (s, e) => { if (!loading) { options.TextureDistance = "1"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptVeh0").Checked += (s, e) => { if (!loading) { options.VehicleHdCount = "0"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptVeh1").Checked += (s, e) => { if (!loading) { options.VehicleHdCount = "1"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptVeh2").Checked += (s, e) => { if (!loading) { options.VehicleHdCount = "2"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptVeh4").Checked += (s, e) => { if (!loading) { options.VehicleHdCount = "4"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptOptiOff").Checked += (s, e) => { if (!loading) { options.OptiMode = "off"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptOptiTier1").Checked += (s, e) => { if (!loading) { options.OptiMode = "tier1"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptOptiTier2").Checked += (s, e) => { if (!loading) { options.OptiMode = "tier2"; SaveOptions(); ShowOptions(); } };
            Get<RadioButton>("OptOptiTier3").Checked += (s, e) => { if (!loading) { options.OptiMode = "tier3"; SaveOptions(); ShowOptions(); } };

            options = Options.Read(Path.Combine(root, "options.ini"), out var optionsError);
            ShowOptions();
            game = SavedGame(out var missing);
            ShowGame();
            UpdateFirstRunCard();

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

            // The title bar shows this package's version (version.txt: beta1 -> "beta 1 · RX 580").
            var version = LocalVersion(root);
            if (version != null) Get<TextBlock>("VersionChip").Text = (char.IsDigit(version[0]) ? "v" + version : Regex.Replace(version, @"^([A-Za-z]+)(\d)", "$1 $2")) + " · RX 580";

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
            Window.ContentRendered += (s, e) => CheckUpdate();
        }

        // ------------------------------------------------------------ language

        // The window's own texts as MainWindow.xaml has them (in Portuguese), to translate either way.
        readonly Dictionary<System.Windows.Documents.Run, string> runs = new Dictionary<System.Windows.Documents.Run, string>();
        readonly Dictionary<ContentControl, string> contents = new Dictionary<ContentControl, string>();
        readonly Dictionary<FrameworkElement, string> tips = new Dictionary<FrameworkElement, string>();

        void CollectTexts(DependencyObject o)
        {
            if (o is TextBlock tb)
                foreach (var run in tb.Inlines.OfType<System.Windows.Documents.Run>()) runs[run] = run.Text;
            if (o is ContentControl cc && cc.Content is string c) contents[cc] = c;
            if (o is FrameworkElement fe && fe.ToolTip is string t) tips[fe] = t;
            foreach (var child in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>()) CollectTexts(child);
        }

        void TranslateTexts()
        {
            foreach (var kv in runs) kv.Key.Text = L.T(kv.Value);
            foreach (var kv in contents) kv.Key.Content = L.T(kv.Value);
            foreach (var kv in tips)
            {
                kv.Key.ToolTip = L.T(kv.Value);
                System.Windows.Automation.AutomationProperties.SetName(kv.Key, L.T(kv.Value)); // icon buttons: a name for screen readers
            }
        }

        /// The PT / EN switch in the title bar: kept in options.ini, applied at once.
        void SetLanguage(string choice)
        {
            if (loading || options == null) return;
            L.Set(choice);
            options.Language = choice;
            SaveOptions();
            TranslateTexts();
            // What the code wrote, written again in the new language.
            if (resetConfirm != null) { resetConfirm.Stop(); resetConfirm = null; }
            Get<FrameworkElement>("KnownList").Visibility = Visibility.Collapsed;
            if (dryRun) Get<TextBlock>("SideVersion").Text = L.T("teste sem jogo (--dry-run)");
            HideBanner();
            ShowGame();
            if (running)
            {
                Get<Button>("PlayButton").Content = L.T("Jogando…");
                SetStatus(L.T("Jogo aberto"), "Accent2");
            }
            if (update != null && !updating) ShowUpdate(update);
            if (noteKey != null) SetNote(noteKey);
        }

        // ------------------------------------------------------------ pages and state

        void ShowPage(string name)
        {
            foreach (var page in new[] { "Home", "Options", "Report", "Licenses" })
                Get<FrameworkElement>("Page" + page).Visibility = page == name ? Visibility.Visible : Visibility.Collapsed;
        }

        void ShowOptions()
        {
            loading = true;
            Get<RadioButton>("HomeSeriesS").IsChecked = Get<RadioButton>("OptSeriesS").IsChecked = options.Console == "series-s";
            Get<RadioButton>("HomeSeriesX").IsChecked = Get<RadioButton>("OptSeriesX").IsChecked = options.Console == "series-x";
            foreach (var fps in new[] { "30", "40", "60" })
                Get<RadioButton>("HomeFps" + fps).IsChecked = Get<RadioButton>("OptFps" + fps).IsChecked = options.FrameRate == fps;
            Get<TextBox>("BudgetBox").Text = options.StreamBudget;
            foreach (var mb in new[] { "96", "128", "192" })
                Get<RadioButton>("OptMeshBank" + mb).IsChecked = options.MeshBankMb == mb;
            Get<RadioButton>("OptBarrierDefault").IsChecked = options.MeshBarrier == "default";
            Get<RadioButton>("OptBarrierFull").IsChecked = options.MeshBarrier == "full";
            Get<RadioButton>("OptFaultOff").IsChecked = options.GpuFaultDebug == "off";
            Get<RadioButton>("OptFaultOn").IsChecked = options.GpuFaultDebug == "on";
            Get<RadioButton>("OptComputeCap50").IsChecked = options.ComputeWaitMs == "50";
            Get<RadioButton>("OptComputeCapOff").IsChecked = options.ComputeWaitMs == "0";
            Get<RadioButton>("OptTexDimDefault").IsChecked = options.MaxTexDim == "default";
            Get<RadioButton>("OptTexDim2048").IsChecked = options.MaxTexDim == "2048";
            Get<RadioButton>("OptTexDim1024").IsChecked = options.MaxTexDim == "1024";
            Get<RadioButton>("OptFgOff").IsChecked = options.FrameGen == "off";
            Get<RadioButton>("OptFgFsr").IsChecked = options.FrameGen == "fsr";
            Get<RadioButton>("OptResDefault").IsChecked = options.Resolution == "default";
            Get<RadioButton>("OptRes720").IsChecked = options.Resolution == "1280x720";
            Get<RadioButton>("OptRes936").IsChecked = options.Resolution == "1664x936";
            Get<RadioButton>("OptRes1080").IsChecked = options.Resolution == "1920x1080";
            Get<RadioButton>("OptFsrUltraPerf").IsChecked = options.UpscalerMode == "ultra performance";
            Get<RadioButton>("OptFsrPerf").IsChecked = options.UpscalerMode == "performance";
            Get<RadioButton>("OptFsrBal").IsChecked = options.UpscalerMode == "balanced";
            Get<RadioButton>("OptFsrQual").IsChecked = options.UpscalerMode == "quality";
            Get<RadioButton>("OptLod025").IsChecked = options.ObjectDetail == "0.25";
            Get<RadioButton>("OptLod050").IsChecked = options.ObjectDetail == "0.5";
            Get<RadioButton>("OptLod075").IsChecked = options.ObjectDetail == "0.75";
            Get<RadioButton>("OptLod100").IsChecked = options.ObjectDetail == "1";
            Get<RadioButton>("OptCull4").IsChecked = options.SmallCull == "4";
            Get<RadioButton>("OptCull2").IsChecked = options.SmallCull == "2";
            Get<RadioButton>("OptCull1").IsChecked = options.SmallCull == "1";
            Get<RadioButton>("OptCull0").IsChecked = options.SmallCull == "0";
            Get<RadioButton>("OptGrass025").IsChecked = options.GrassLod == "0.25";
            Get<RadioButton>("OptGrass050").IsChecked = options.GrassLod == "0.5";
            Get<RadioButton>("OptGrass075").IsChecked = options.GrassLod == "0.75";
            Get<RadioButton>("OptGrass100").IsChecked = options.GrassLod == "1";
            Get<RadioButton>("OptTexDist025").IsChecked = options.TextureDistance == "0.25";
            Get<RadioButton>("OptTexDist050").IsChecked = options.TextureDistance == "0.5";
            Get<RadioButton>("OptTexDist075").IsChecked = options.TextureDistance == "0.75";
            Get<RadioButton>("OptTexDist100").IsChecked = options.TextureDistance == "1";
            Get<RadioButton>("OptVeh0").IsChecked = options.VehicleHdCount == "0";
            Get<RadioButton>("OptVeh1").IsChecked = options.VehicleHdCount == "1";
            Get<RadioButton>("OptVeh2").IsChecked = options.VehicleHdCount == "2";
            Get<RadioButton>("OptVeh4").IsChecked = options.VehicleHdCount == "4";
            Get<RadioButton>("OptOptiOff").IsChecked = options.OptiMode == "off";
            Get<RadioButton>("OptOptiTier1").IsChecked = options.OptiMode == "tier1";
            Get<RadioButton>("OptOptiTier2").IsChecked = options.OptiMode == "tier2";
            Get<RadioButton>("OptOptiTier3").IsChecked = options.OptiMode == "tier3";
            loading = false;
        }

        void ShowGame()
        {
            var folder = Get<TextBlock>("FolderText");
            var play = Get<Button>("PlayButton");
            if (game != null)
            {
                folder.Text = game;
                folder.ToolTip = game;
                Get<TextBlock>("OptFolderText").Text = game;
                SetStatus(L.T("Pronto para jogar"), "Accent");
                play.Content = L.T("Jogar");
                play.Tag = Window.FindResource("IcoPlay");
                Get<Button>("ChangeFolderButton").Visibility = Visibility.Visible;
            }
            else
            {
                folder.Text = L.T("Nenhuma pasta escolhida");
                folder.ToolTip = null;
                Get<TextBlock>("OptFolderText").Text = L.T("Nenhuma pasta escolhida.");
                SetStatus(L.T("Mostre onde está o {0}", GameExe), "Error");
                play.Content = L.T("Escolher a pasta do jogo");
                play.Tag = Window.FindResource("IcoFolder");
                Get<Button>("ChangeFolderButton").Visibility = Visibility.Collapsed;
            }
        }

        void SetStatus(string text, string brush)
        {
            var color = (Brush)Window.FindResource(brush);
            var status = Get<TextBlock>("StatusText");
            status.Text = text;
            status.Foreground = color;
            Get<System.Windows.Shapes.Ellipse>("StatusDot").Fill = color;
        }

        void UpdateFirstRunCard()
        {
            var cache = Path.Combine(root, "cache");
            bool warm = Directory.Exists(cache) && Directory.EnumerateFileSystemEntries(cache).Any();
            Get<FrameworkElement>("FirstRunCard").Visibility = warm ? Visibility.Collapsed : Visibility.Visible;
        }

        enum Tone { Info, Warning, Error }

        void ShowBanner(Tone tone, string title, string text, bool logButtons)
        {
            var banner = Get<Border>("Banner");
            var conv = new BrushConverter();
            string bg, border, fg;
            switch (tone)
            {
                case Tone.Error: bg = "#2A1420"; border = "#7A3040"; fg = "#FF7A85"; break;
                case Tone.Warning: bg = "#2A2414"; border = "#6B5520"; fg = "#F3C969"; break;
                default: bg = "#12203A"; border = "#2E5BC0"; fg = "#C9DBFF"; break;
            }
            banner.Background = (Brush)conv.ConvertFromString(bg);
            banner.BorderBrush = (Brush)conv.ConvertFromString(border);
            var t = Get<TextBlock>("BannerTitle");
            t.Text = title;
            t.Foreground = (Brush)conv.ConvertFromString(fg);
            Get<TextBlock>("BannerText").Text = text;
            Get<TextBlock>("BannerText").Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
            Get<FrameworkElement>("BannerButtons").Visibility = logButtons ? Visibility.Visible : Visibility.Collapsed;
            banner.Visibility = Visibility.Visible;
            Get<ScrollViewer>("Scroller").ScrollToTop();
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
                    ShowBanner(Tone.Info, L.T("Escolha a pasta do jogo para jogar"),
                        L.T("O Vagenis580 não traz nenhum arquivo do jogo: ele usa a sua própria cópia (build 1.0.2.1). Clique em Escolher a pasta do jogo e mostre a pasta onde está {0}.", GameExe), false);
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
            ShowBanner(Tone.Info, L.T("Pasta do jogo guardada"), L.T("{0}. Agora é só clicar em Jogar.", found), false);
            return true;
        }

        // ------------------------------------------------------------ options

        sealed class Options
        {
            public string Console = "series-s", FrameRate = "30", StreamBudget = "2560", Language = "auto",
                MeshBankMb = "128", MeshBarrier = "default", ComputeWaitMs = "50", MaxTexDim = "2048", FrameGen = "off", GpuFaultDebug = "off",
                Resolution = "default", UpscalerMode = "performance", ObjectDetail = "0.5", SmallCull = "4",
                GrassLod = "0.25", TextureDistance = "0.5", VehicleHdCount = "0", OptiMode = "off";

            public static Options Read(string file, out string error)
            {
                error = null;
                var o = new Options();
                if (!File.Exists(file)) return o;
                int n = 0;
                foreach (var raw in File.ReadAllLines(file))
                {
                    n++;
                    var line = Regex.Replace(raw, "[;#].*$", "").Trim().Trim('﻿');
                    if (line.Length == 0) continue;
                    var eq = line.IndexOf('=');
                    var key = eq < 0 ? line.ToLowerInvariant() : line.Substring(0, eq).Trim().ToLowerInvariant();
                    var value = eq < 0 ? "" : line.Substring(eq + 1).Trim().ToLowerInvariant();
                    if (key == "console" && (value == "series-s" || value == "series-x")) o.Console = value;
                    else if (key == "frame_rate" && (value == "30" || value == "40" || value == "60")) o.FrameRate = value;
                    else if (key == "stream_budget" && ValidBudget(value)) o.StreamBudget = value;
                    else if (key == "language" && (value == "auto" || value == "pt" || value == "en")) o.Language = value;
                    else if (key == "mesh_bank_mb" && (value == "96" || value == "128" || value == "192")) o.MeshBankMb = value;
                    else if (key == "mesh_barrier" && (value == "default" || value == "full")) o.MeshBarrier = value;
                    else if (key == "compute_wait_ms" && (value == "50" || value == "0")) o.ComputeWaitMs = value;
                    else if (key == "max_tex_dim" && (value == "default" || value == "2048" || value == "1024")) o.MaxTexDim = value;
                    else if (key == "frame_gen" && (value == "off" || value == "fsr")) o.FrameGen = value;
                    else if (key == "resolution" && (value == "default" || value == "1280x720" || value == "1664x936" || value == "1920x1080")) o.Resolution = value;
                    else if (key == "upscaler_mode" && (value == "ultra performance" || value == "performance" || value == "balanced" || value == "quality")) o.UpscalerMode = value;
                    else if (key == "object_detail" && (value == "0.25" || value == "0.5" || value == "0.75" || value == "1")) o.ObjectDetail = value;
                    else if (key == "small_cull" && (value == "0" || value == "1" || value == "2" || value == "4")) o.SmallCull = value;
                    else if (key == "grass_lod" && (value == "0.25" || value == "0.5" || value == "0.75" || value == "1")) o.GrassLod = value;
                    else if (key == "texture_distance" && (value == "0.25" || value == "0.5" || value == "0.75" || value == "1")) o.TextureDistance = value;
                    else if (key == "vehicle_hd_count" && (value == "0" || value == "1" || value == "2" || value == "4")) o.VehicleHdCount = value;
                    else if (key == "opti_mode" && (value == "off" || value == "tier1" || value == "tier2" || value == "tier3")) o.OptiMode = value;
                    else if (key == "gpu_fault_debug" && (value == "off" || value == "on")) o.GpuFaultDebug = value;
                    else error = error ?? L.T("Linha {0} não vale: \"{1}\".", n, raw.Trim());
                }
                return o;
            }

            public static bool ValidBudget(string v) => v == "default" || Regex.IsMatch(v, "^[1-9][0-9]{0,6}$");

            public string Text() =>
                "; Opções do Vagenis580.exe: a página Opções do lançador grava este arquivo.\r\n" +
                ";\r\n" +
                "; console: series-s (usa menos memória de vídeo, melhor para 8 GB) ou series-x.\r\n" +
                "; frame_rate: 30, 40 ou 60 quadros por segundo; vence o limite do menu F10.\r\n" +
                "; stream_budget: default, ou um número de MB menor que o do jogo (3977 no Series S,\r\n" +
                ";   6236 no Series X), como 2560 ou 2048, para uma RX 580 8 GB cuja memória enche.\r\n" +
                "; language: auto (a do Windows), pt ou en. / The launcher's language: auto, pt or en.\r\n" +
                "; mesh_bank_mb: 96, 128 (padrão, 256 MB totais) ou 192 (384 MB totais) para emulação de mesh.\r\n" +
                "; mesh_barrier: default ou full (barreira UAV completa, mais estável contra device removed).\r\n" +
                "; compute_wait_ms: 50 (padrão, sem travadas de 4+ s) ou 0 (espera completa).\r\n" +
                "; gpu_fault_debug: off ou on (ativa VKD3D_CONFIG=fault para diagnosticar travamentos da GPU).\r\n" +
                "\r\nconsole = " + Console + "\r\nframe_rate = " + FrameRate + "\r\nstream_budget = " + StreamBudget +
                "\r\nlanguage = " + Language + "\r\nmesh_bank_mb = " + MeshBankMb +
                "\r\nmesh_barrier = " + MeshBarrier + "\r\ncompute_wait_ms = " + ComputeWaitMs + "\r\nmax_tex_dim = " + MaxTexDim +
                "\r\nframe_gen = " + FrameGen + "\r\nresolution = " + Resolution + "\r\nupscaler_mode = " + UpscalerMode +
                "\r\nobject_detail = " + ObjectDetail + "\r\nsmall_cull = " + SmallCull + "\r\ngrass_lod = " + GrassLod +
                "\r\ntexture_distance = " + TextureDistance + "\r\nvehicle_hd_count = " + VehicleHdCount +
                "\r\nopti_mode = " + OptiMode +
                "\r\ngpu_fault_debug = " + GpuFaultDebug + "\r\n";
        }

        void ApplyPreset(string res, string fsr, string lod, string cull, string grass, string texDist, string veh, string texDim)
        {
            options.Resolution = res;
            options.UpscalerMode = fsr;
            options.ObjectDetail = lod;
            options.SmallCull = cull;
            options.GrassLod = grass;
            options.TextureDistance = texDist;
            options.VehicleHdCount = veh;
            options.MaxTexDim = texDim;
            SaveOptions();
            ShowOptions();
            ShowBanner(Tone.Info, L.T("Preset gráfico aplicado"),
                L.T("Resolução {0}, FSR {1}, LOD {2}, Culling {3}, Grama {4}, Texturas {5} px. Vale a partir do próximo Jogar.", res, fsr, lod, cull, grass, texDim), false);
        }

        void SaveOptions()
        {
            try { File.WriteAllText(Path.Combine(root, "options.ini"), options.Text(), new UTF8Encoding(false)); }
            catch (Exception e) { ShowBanner(Tone.Error, L.T("Não consegui gravar o options.ini"), e.Message, false); }
        }

        void SaveBudget()
        {
            var v = Get<TextBox>("BudgetBox").Text.Trim().ToLowerInvariant();
            if (v.Length == 0) v = "default";
            var note = Get<TextBlock>("BudgetNote");
            if (!Options.ValidBudget(v))
            {
                note.Text = L.T("Use default ou um número de MB, como 2000.");
                note.Foreground = (Brush)Window.FindResource("Error");
                return;
            }
            options.StreamBudget = v;
            SaveOptions();
            ShowOptions();
            note.Text = L.T("Salvo: {0}. Vale a partir do próximo Jogar.", v);
            note.Foreground = (Brush)Window.FindResource("Accent");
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
                updated = SetIniKey(updated, "[picture]", "frame_generation", options.FrameGen == "fsr" ? "2x" : "off");
                updated = SetIniKey(updated, "[picture]", "upscaler_mode", options.UpscalerMode);
                updated = SetIniKey(updated, "[picture]", "lens_flares", "off");
                updated = SetIniKey(updated, "[picture]", "vignette", "off");
                updated = SetIniKey(updated, "[picture]", "film_grain", "off");
                if (options.Resolution != "default") updated = SetIniKey(updated, "[picture]", "resolution", options.Resolution);
                updated = SetIniKey(updated, "[untested]", "lens_flares_screen_res_div_exponent", "4");
                updated = SetIniKey(updated, "[untested]", "object_detail_distance", options.ObjectDetail);
                updated = SetIniKey(updated, "[untested]", "small_cull_threshold", options.SmallCull);
                updated = SetIniKey(updated, "[untested]", "grass_lod", options.GrassLod);
                updated = SetIniKey(updated, "[untested]", "texture_distance_all", options.TextureDistance);
                updated = SetIniKey(updated, "[untested]", "texture_distance_high_mat", "0.0625");
                updated = SetIniKey(updated, "[untested]", "texture_distance_medium_mat", "0.125");
                updated = SetIniKey(updated, "[untested]", "texture_distance_low_mat", "0.25");
                updated = SetIniKey(updated, "[untested]", "texture_distance_buildings", "0.25");
                updated = SetIniKey(updated, "[untested]", "texture_distance_objects", "0.25");
                updated = SetIniKey(updated, "[untested]", "texture_distance_hd_models", "0.25");
                updated = SetIniKey(updated, "[untested]", "texture_distance_lone_hd", "0.25");
                updated = SetIniKey(updated, "[untested]", "vehicle_lod_bias", "-1");
                updated = SetIniKey(updated, "[untested]", "damage_models_enabled", "off");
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
            var note = Get<TextBlock>("GraphicsNote");
            if (running)
            {
                note.Text = L.T("Feche o jogo antes: ele grava o settings.ini enquanto roda.");
                return;
            }
            if (resetConfirm == null)
            {
                // A second click within 5 s confirms.
                button.Content = L.T("Clique de novo para confirmar");
                resetConfirm = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
                resetConfirm.Tick += (s, e) => { resetConfirm.Stop(); resetConfirm = null; button.Content = L.T("Voltar às opções leves da RX 580"); };
                resetConfirm.Start();
                return;
            }
            resetConfirm.Stop();
            resetConfirm = null;
            button.Content = L.T("Voltar às opções leves da RX 580");
            try
            {
                string kept = null;
                if (File.Exists(SettingsFile))
                {
                    kept = SettingsFile + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".bak";
                    File.Move(SettingsFile, kept);
                }
                SeedSettings();
                note.Text = L.T("Pronto.") + (kept != null ? " " + L.T("As opções antigas ficaram em {0}.", Path.GetFileName(kept)) : "");
                note.Foreground = (Brush)Window.FindResource("Accent");
            }
            catch (Exception e)
            {
                note.Text = L.T("Não consegui: {0}", e.Message);
                note.Foreground = (Brush)Window.FindResource("Error");
            }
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
            int threads = Math.Max(4, Math.Min(12, Environment.ProcessorCount));
            var set = new (string, string)[]
            {
                ("LARP_CACHE_DIR", Path.Combine(root, "cache")),
                ("LARP_DATA_DIR", Path.Combine(root, "data")),
                ("LARP_FRAME_RATE", options.FrameRate),
                ("LARP_FSR_PATH", Path.Combine(bin, "fsr")),
                ("LARP_DS_TRIGGERS", "1"),
                ("LARP_PROMPTS", "auto"),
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
                ("LARP_AMBIENT_FLOOR", "0.09"),
                ("LARP_EXPOSURE", "0.60"),
                // Polaris-safe level 1: skips only CSGenerateHairVB (pure RT BLAS hair VB);
                // keeps CS_ScreenProbes_TraceRays_BVH (level 2+) to avoid white screen on RX 580.
                ("LARP_RT_SKIP_DEAD", "1"),
                // Mesh emulation: 128 MB bank (256 MB total, keeps safe VRAM headroom below the 7.2 GB
                // WDDM eviction cliff on RX 580 8 GB) + 256 groups/draw + 128 batch cap.
                ("LARP_MESH_BANK_MB", options.MeshBankMb),
                ("LARP_MESH_BATCH_GROUPS", "256"),
                ("LARP_MESH_BATCH", "128"),
                ("LARP_PRELOAD_THREADS", threads.ToString()),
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
            if (options.FrameGen == "fsr") env["LARP_FRAME_GENERATOR"] = "fsr";
            if (options.Resolution != "default") env["LARP_RESOLUTION"] = options.Resolution;
            // Note: never skip phase 18 (reflection map), 21..26 (shadow maps), 40/41 (rain/wetness
            // collision heightmap — causes foliage sparkle/bloom artifacts), or 74 (g-buffer decals).
            if (options.OptiMode == "tier1")
                env["LARP_SKIP_PHASES"] = "46,47,48,43,59,38,44";
            else if (options.OptiMode == "tier2")
                env["LARP_SKIP_PHASES"] = "46,47,48,43,59,38,44";
            else if (options.OptiMode == "tier3")
                env["LARP_SKIP_PHASES"] = "46,47,48,43,59,38,44,77";
            if (options.GpuFaultDebug == "on") env["VKD3D_CONFIG"] = "fault";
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
                var plan = new StringBuilder("command: " + cmdline + "\r\ncwd: " + root + "\r\n");
                foreach (var kv in env.Where(kv => kv.Key.StartsWith("LARP_") || kv.Key.StartsWith("VKD3D_") || kv.Key.StartsWith("DXVK_")).OrderBy(kv => kv.Key))
                    plan.Append("env: " + kv.Key + "=" + kv.Value + "\r\n");
                File.WriteAllText(Path.Combine(logs, "launch-plan.txt"), plan.ToString(), new UTF8Encoding(false));
                ShowBanner(Tone.Info, L.T("Teste sem jogo (--dry-run)"), L.T("O comando foi gravado em logs\\launch-plan.txt; o jogo não foi aberto."), false);
                return;
            }

            var log = Path.Combine(logs, "play.log");
            ChildProcess child;
            try { child = ChildProcess.Start(cmdline, root, env, log); }
            catch (Exception e)
            {
                var why = e is IOException ? L.T("Não consegui criar logs\\play.log: {0} O jogo ainda está aberto?", e.Message)
                                           : L.T("Erro ao abrir bin\\{0}: {1} O antivírus pode ter bloqueado ou apagado o arquivo.", CoreExe, e.Message);
                ShowBanner(Tone.Error, L.T("Não consegui abrir o jogo"), why, false);
                return;
            }

            running = true;
            Get<Button>("PlayButton").IsEnabled = false;
            Get<Button>("PlayButton").Content = L.T("Jogando…");
            SetStatus(L.T("Jogo aberto"), "Accent2");
            ShowBanner(Tone.Info, L.T("O jogo está aberto"), L.T("Esta janela fica minimizada e volta quando o jogo fechar. A primeira vez pode demorar a mostrar a janela do jogo."), false);
            Window.WindowState = WindowState.Minimized;

            var waiter = new Thread(() =>
            {
                uint code = child.WaitForExit();
                Window.Dispatcher.BeginInvoke(new Action(() => GameEnded(code, log)));
            }) { IsBackground = true };
            waiter.Start();
        }

        void GameEnded(uint code, string log)
        {
            running = false;
            Get<Button>("PlayButton").IsEnabled = true;
            ShowGame();
            UpdateFirstRunCard();
            if (Window.WindowState == WindowState.Minimized) Window.WindowState = WindowState.Normal;
            Window.Activate();

            var text = LogReader.Tail(log, 512 * 1024);
            if (LogReader.DeviceRemoved(text))
            {
                ShowBanner(Tone.Error, L.T("A placa de vídeo parou (device removed)"),
                    L.T("É um problema conhecido: na RX 580 a placa às vezes para entre 6 e 13 minutos de jogo, com a memória de vídeo quase cheia. O jogo salvo continua lá: é só jogar de novo. Para ajudar, junte os logs e mande o zip com o relato."), true);
            }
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
                    note.Text = L.T("Ainda não há logs: jogue uma vez primeiro.");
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
                note.Foreground = (Brush)Window.FindResource("Accent");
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
        // and a failure moves them all back. data\, cache\, logs\, game-dir.txt and an existing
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
            note.Text = key == null ? "" : L.T(key);
            note.Visibility = key == null ? Visibility.Collapsed : Visibility.Visible;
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
                    if (inner.Length > 1 && (top == "data" || top == "cache" || top == "logs" || top == "update")) continue;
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
                if (!CreateProcess(null, cmd, IntPtr.Zero, IntPtr.Zero, true, CREATE_NO_WINDOW | CREATE_UNICODE_ENVIRONMENT, block.ToString(), dir, ref si, out var pi))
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

        const uint GENERIC_READ = 0x80000000, GENERIC_WRITE = 0x40000000;
        const uint FILE_SHARE_READ = 1, FILE_SHARE_WRITE = 2, FILE_SHARE_DELETE = 4;
        const uint CREATE_ALWAYS = 2, OPEN_EXISTING = 3, FILE_ATTRIBUTE_NORMAL = 0x80;
        const uint STARTF_USESTDHANDLES = 0x100, CREATE_NO_WINDOW = 0x08000000, CREATE_UNICODE_ENVIRONMENT = 0x400;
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
            // ---- the window (MainWindow.xaml)
            ["Minimizar"] = "Minimize",
            ["Fechar"] = "Close",
            ["Jogar"] = "Play",
            ["Opções"] = "Options",
            ["Relatar problema"] = "Report a problem",
            ["Licenças"] = "Licenses",
            ["Juntar os logs"] = "Collect the logs",
            ["Abrir a pasta de logs"] = "Open the logs folder",
            ["Atualizar agora"] = "Update now",
            ["Pronto para jogar"] = "Ready to play",
            ["Trocar"] = "Change",
            ["A primeira vez demora: o larp prepara os shaders enquanto você joga. Não feche no meio."] = "The first time is slow: larp prepares the shaders while you play. Don't close it halfway.",
            ["AJUSTES RÁPIDOS"] = "QUICK SETTINGS",
            ["Quadros por segundo"] = "Frames per second",
            ["Series S e 30 são os mais estáveis com 8 GB."] = "Series S and 30 are the most stable with 8 GB.",
            ["TECLAS NO JOGO"] = "IN-GAME KEYS",
            ["Opções do jogo e gráficos"] = "Game and graphics options",
            ["Desempenho (fps real)"] = "Performance (real fps)",
            ["Primeira pessoa"] = "First person",
            ["Na tela cinza do começo"] = "On the grey start screen",
            ["Versão experimental."] = "Experimental version.",
            ["Roda entre 9 e 18 fps (10 a 11 na cidade). Entre 6 e 13 minutos de jogo a placa pode parar, mas o jogo salvo continua lá."] = "Runs at 9 to 18 fps (10 to 11 in the city). Between 6 and 13 minutes in, the card may stop, but your save is still there.",
            ["•  Em 1920x1080 a imagem fica branca por 1 a 2 minutos depois de entrar no mundo e depois volta sozinha."] = "•  At 1920x1080 the picture turns white for 1 to 2 minutes after entering the world, then comes back by itself.",
            ["•  Quando a placa para (device removed), o jogo fecha e o lançador avisa. Abra de novo e, se puder, junte os logs."] = "•  When the card stops (device removed), the game closes and the launcher tells you. Open it again and, if you can, collect the logs.",
            ["•  Não ligue \"Tinted see-through shadows\" no menu F10: o jogo fecha."] = "•  Don't turn on \"Tinted see-through shadows\" in the F10 menu: the game crashes.",
            ["•  Deixe a nitidez do FSR desligada: num teste ela deixou a tela toda branca."] = "•  Keep FSR sharpening off: in a test it turned the whole screen white.",
            ["•  Testado só numa RX 580 de 8 GB. Use a sua própria cópia do jogo."] = "•  Tested only on an 8 GB RX 580. Use your own copy of the game.",
            ["Ver todos os problemas conhecidos"] = "See all known issues",
            ["Mostrar menos"] = "Show less",
            ["Valem a partir do próximo Jogar. As opções de gráficos ficam no próprio jogo, no menu F10."] = "They apply from the next Play. The graphics options are in the game itself, in the F10 menu.",
            ["Jogo"] = "Game",
            ["Series S (recomendado)"] = "Series S (recommended)",
            ["O jogo mira nesse valor. Na RX 580 ele quase nunca passa de 18, então 30 é o mais estável."] = "The game aims for this value. On the RX 580 it almost never goes above 18, so 30 is the most stable.",
            ["Memória para texturas e modelos (MB)"] = "Memory for textures and models (MB)",
            ["Salvar"] = "Save",
            ["Deixe em default. Só um número menor que o do jogo (3977 no Series S, 6236 no Series X) muda algo, como 2000, se a memória de vídeo encher."] = "Leave it at default. Only a number lower than the game's (3977 on Series S, 6236 on Series X), such as 2000, changes anything, if video memory fills up.",
            ["Gráficos"] = "Graphics",
            ["Na primeira vez o lançador cria o preset leve com que a RX 580 foi testada: FSR em desempenho, nitidez desligada, texturas dois níveis abaixo, sombras, reflexos, água e volumétricos no mínimo, e menos detalhe, grama e objetos pequenos ao longe. Mude o que quiser no F10."] = "The first time, the launcher creates the light preset the RX 580 was tested with: FSR on performance, sharpening off, textures two levels down, shadows, reflections, water and volumetrics at minimum, and less detail, grass and small objects in the distance. Change whatever you like in F10.",
            ["Voltar às opções leves da RX 580"] = "Back to the light RX 580 settings",
            ["Abrir o settings.ini"] = "Open settings.ini",
            ["Pasta do jogo"] = "Game folder",
            ["Trocar a pasta do jogo"] = "Change the game folder",
            ["Idioma"] = "Language",
            ["Cada relato ajuda a deixar o port melhor."] = "Every report helps make the port better.",
            ["Como relatar"] = "How to report",
            ["1.  Logo depois do problema, sem abrir o jogo de novo, clique em Juntar os logs. O zip sai na pasta logs, sem o seu nome de usuário do Windows."] = "1.  Right after the problem, without opening the game again, click Collect the logs. The zip goes into the logs folder, without your Windows user name.",
            ["2.  Mande o zip para quem te passou o Vagenis580, ou abra uma issue no GitHub."] = "2.  Send the zip to whoever gave you Vagenis580, or open an issue on GitHub.",
            ["3.  Diga a sua placa de vídeo, a versão do driver, o processador, e o que aconteceu (e depois de quanto tempo)."] = "3.  Tell them your graphics card, driver version, processor, and what happened (and after how long).",
            ["Licenças e código"] = "Licenses and code",
            ["Software livre. Os textos das licenças estão na pasta licencas e as mudanças feitas para a RX 580 estão na pasta codigo."] = "Free software. The license texts are in the licencas folder and the changes made for the RX 580 are in the codigo folder.",
            ["O que vem no pacote"] = "What's in the package",
            ["•  larp (github.com/larpcity/larp), com as mudanças para a RX 580: GPL-3.0-or-later."] = "•  larp (github.com/larpcity/larp), with the changes for the RX 580: GPL-3.0-or-later.",
            ["•  vkd3d-proton 3.2, modificado: LGPL-2.1-or-later."] = "•  vkd3d-proton 3.2, modified: LGPL-2.1-or-later.",
            ["•  AMD FidelityFX SDK (pasta fsr): MIT."] = "•  AMD FidelityFX SDK (fsr folder): MIT.",
            ["•  Microsoft Agility SDK (pasta D3D12) e runtime do Visual C++: licenças da Microsoft."] = "•  Microsoft Agility SDK (D3D12 folder) and the Visual C++ runtime: Microsoft licenses.",
            ["•  Este lançador: GPL-3.0-or-later."] = "•  This launcher: GPL-3.0-or-later.",
            ["Abrir a pasta licencas"] = "Open the licencas folder",
            ["Abrir a pasta codigo"] = "Open the codigo folder",
            ["Abrir o LEIAME"] = "Open the README",
            ["Abrir as novidades"] = "Open the changelog",
            ["Ver o que mudou"] = "See what changed",
            ["✓ versão mais recente"] = "✓ up to date",
            ["Procurar atualização"] = "Check for updates",
            ["Procurando…"] = "Checking…",
            ["Sem resposta do GitHub. Tente de novo."] = "No answer from GitHub. Try again.",
            ["Não sei a versão deste pacote (falta o version.txt)."] = "This package's version is unknown (version.txt is missing).",
            ["O que mudou:"] = "What changed:",

            // ---- messages (Launcher.cs)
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
            ["Nenhuma pasta escolhida."] = "No folder chosen.",
            ["Mostre onde está o {0}"] = "Show where {0} is",
            ["Escolher a pasta do jogo"] = "Choose the game folder",
            ["Escolha a pasta do jogo (a que tem {0})"] = "Choose the game folder (the one with {0})",
            ["Usar esta pasta"] = "Use this folder",
            ["Escolha a pasta do jogo para jogar"] = "Choose the game folder to play",
            ["O Vagenis580 não traz nenhum arquivo do jogo: ele usa a sua própria cópia (build 1.0.2.1). Clique em Escolher a pasta do jogo e mostre a pasta onde está {0}."] = "Vagenis580 includes no game files: it uses your own copy (build 1.0.2.1). Click Choose the game folder and show the folder where {0} is.",
            ["Esta pasta não tem o jogo"] = "This folder doesn't have the game",
            ["Não achei {0} em {1} nem nas pastas logo abaixo dela. Escolha a pasta que tem esse arquivo."] = "{0} is not in {1} or in the folders right below it. Choose the folder that has that file.",
            ["Não consegui guardar a pasta do jogo"] = "Couldn't save the game folder",
            ["Erro ao gravar {0}: {1} O lançador precisa de uma pasta onde possa gravar (evite Arquivos de Programas)."] = "Error writing {0}: {1} The launcher needs a folder it can write to (avoid Program Files).",
            ["Pasta do jogo guardada"] = "Game folder saved",
            ["{0}. Agora é só clicar em Jogar."] = "{0}. Now just click Play.",
            ["Linha {0} não vale: \"{1}\"."] = "Line {0} is not valid: \"{1}\".",
            ["Não consegui gravar o options.ini"] = "Couldn't write options.ini",
            ["Use default ou um número de MB, como 2000."] = "Use default or a number of MB, such as 2000.",
            ["Salvo: {0}. Vale a partir do próximo Jogar."] = "Saved: {0}. Applies from the next Play.",
            ["Feche o jogo antes: ele grava o settings.ini enquanto roda."] = "Close the game first: it writes settings.ini while it runs.",
            ["Clique de novo para confirmar"] = "Click again to confirm",
            ["Pronto."] = "Done.",
            ["As opções antigas ficaram em {0}."] = "The old settings were kept in {0}.",
            ["Não consegui: {0}"] = "Couldn't: {0}",
            ["Não consegui preparar as pastas do jogo"] = "Couldn't prepare the game's folders",
            ["{0} O lançador precisa de uma pasta onde possa gravar (evite Arquivos de Programas)."] = "{0} The launcher needs a folder it can write to (avoid Program Files).",
            ["Teste sem jogo (--dry-run)"] = "Test without the game (--dry-run)",
            ["O comando foi gravado em logs\\launch-plan.txt; o jogo não foi aberto."] = "The command was written to logs\\launch-plan.txt; the game was not opened.",
            ["Não consegui criar logs\\play.log: {0} O jogo ainda está aberto?"] = "Couldn't create logs\\play.log: {0} Is the game still open?",
            ["Erro ao abrir bin\\{0}: {1} O antivírus pode ter bloqueado ou apagado o arquivo."] = "Error opening bin\\{0}: {1} The antivirus may have blocked or deleted the file.",
            ["Não consegui abrir o jogo"] = "Couldn't open the game",
            ["Jogando…"] = "Playing…",
            ["Jogo aberto"] = "Game open",
            ["O jogo está aberto"] = "The game is open",
            ["Esta janela fica minimizada e volta quando o jogo fechar. A primeira vez pode demorar a mostrar a janela do jogo."] = "This window stays minimized and comes back when the game closes. The first time, the game window can take a while to show up.",
            ["A placa de vídeo parou (device removed)"] = "The graphics card stopped (device removed)",
            ["É um problema conhecido: na RX 580 a placa às vezes para entre 6 e 13 minutos de jogo, com a memória de vídeo quase cheia. O jogo salvo continua lá: é só jogar de novo. Para ajudar, junte os logs e mande o zip com o relato."] = "It's a known issue: on the RX 580 the card sometimes stops between 6 and 13 minutes into the game, with video memory nearly full. Your save is still there: just play again. To help, collect the logs and send the zip with your report.",
            ["O jogo fechou com um erro (código {0})"] = "The game closed with an error (code {0})",
            ["Última mensagem do log: {0}"] = "Last message in the log: {0}",
            ["O log completo está em logs\\play.log."] = "The full log is in logs\\play.log.",
            ["O jogo fechou"] = "The game closed",
            ["Ainda não há logs: jogue uma vez primeiro."] = "No logs yet: play once first.",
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
            ["Deixe em default ou teste 2560 / 2048 na RX 580 8 GB se a memória de vídeo encher (3977 no Series S, 6236 no Series X)."] = "Leave as default or try 2560 / 2048 on RX 580 8 GB if video memory fills up (3977 on Series S, 6236 on Series X).",
            ["RX 580 8 GB — Estabilidade e VRAM (Vagenis580)"] = "RX 580 8 GB — Stability & VRAM (Vagenis580)",
            ["Buffer de mesh emulation (por banco)"] = "Mesh emulation buffer (per bank)",
            ["96 MB (192 total)"] = "96 MB (192 total)",
            ["128 MB (256, padrão)"] = "128 MB (256, default)",
            ["192 MB (384 total)"] = "192 MB (384 total)",
            ["São 2 bancos fixos na VRAM. 128 MB economiza 128 MB de VRAM em relação à 1.2.0."] = "There are 2 fixed banks in VRAM. 128 MB saves 128 MB of VRAM compared to 1.2.0.",
            ["Barreira de sincronização dos mesh shaders"] = "Mesh shader synchronization barrier",
            ["Padrão (mais rápido)"] = "Default (faster)",
            ["Completa (mais estável)"] = "Full (more stable)",
            ["Teste Completa (LARP_MESH_BARRIER=full) se ocorrer travamento da placa (device removed)."] = "Try Full (LARP_MESH_BARRIER=full) if GPU hangs (device removed) occur.",
            ["Diagnóstico de falha da GPU (VKD3D_CONFIG=fault)"] = "GPU fault diagnostics (VKD3D_CONFIG=fault)",
            ["Desligado"] = "Off",
            ["Ligado (relato de crash)"] = "On (crash report)",
            ["Quando ligado, grava o endereço e a causa exata no vkd3d.log se a placa travar (pode reduzir um pouco o fps)."] = "When on, logs the exact fault address and cause to vkd3d.log on GPU hang (may slightly reduce fps).",
            ["Compilação de compute shaders (anti-travadas)"] = "Compute shader compilation (anti-stutter)",
            ["50 ms (padrão, sem travadas)"] = "50 ms (default, no freezes)",
            ["Completa (esperar)"] = "Full (blocking wait)",
            ["Limita a espera de compute shaders não-críticos a 50 ms (evita travadas de 4+ s na Polaris; culling continua esperando)."] = "Caps non-critical compute shader waits to 50 ms (avoids 4+ s freezes on Polaris; culling still waits).",
            ["NAVEGAÇÃO"] = "NAVIGATION",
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
