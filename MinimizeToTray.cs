using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("MinimizeToTray")]
[assembly: AssemblyProduct("MinimizeToTray")]
[assembly: AssemblyDescription("Hide any window to the system tray with a hotkey")]
[assembly: AssemblyVersion("1.1.0")]
[assembly: AssemblyFileVersion("1.1.0")]

namespace MinimizeToTray
{
    enum Command { Hide, Restore, RestoreAll }

    static class Native
    {
        public const int SW_HIDE = 0, SW_SHOW = 5, SW_RESTORE = 9;
        public const int WM_GETICON = 0x007F;
        public const int GCLP_HICON = -14, GCLP_HICONSM = -34;
        public const uint MOD_NOREPEAT = 0x4000;

        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int cmd);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll")] public static extern short GetKeyState(int vk);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr hWnd, StringBuilder sb, int max);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hWnd, StringBuilder sb, int max);
        [DllImport("user32.dll")] public static extern IntPtr SendMessageTimeout(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out IntPtr result);
        [DllImport("user32.dll", EntryPoint = "GetClassLongPtrW")] static extern IntPtr GetClassLongPtr64(IntPtr hWnd, int index);
        [DllImport("user32.dll", EntryPoint = "GetClassLongW")] static extern uint GetClassLong32(IntPtr hWnd, int index);

        public static IntPtr GetClassLongPtr(IntPtr hWnd, int index)
        {
            return IntPtr.Size == 8 ? GetClassLongPtr64(hWnd, index) : new IntPtr(GetClassLong32(hWnd, index));
        }

        public static string WindowText(IntPtr hWnd)
        {
            var sb = new StringBuilder(512);
            GetWindowText(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        public static string ClassName(IntPtr hWnd)
        {
            var sb = new StringBuilder(256);
            GetClassName(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        public static bool IsWinDown()
        {
            return GetKeyState(0x5B) < 0 || GetKeyState(0x5C) < 0;
        }
    }

    class Hotkey
    {
        public const uint Alt = 1, Ctrl = 2, Shift = 4, Win = 8;

        public readonly uint Mods;
        public readonly Keys Key;

        public Hotkey(uint mods, Keys key)
        {
            Mods = mods;
            Key = key;
        }

        public static Hotkey Parse(string text)
        {
            uint mods = 0;
            Keys key = Keys.None;
            foreach (var raw in text.Split('+'))
            {
                var part = raw.Trim();
                switch (part.ToLowerInvariant())
                {
                    case "ctrl": mods |= Ctrl; break;
                    case "alt": mods |= Alt; break;
                    case "shift": mods |= Shift; break;
                    case "win": mods |= Win; break;
                    default: key = (Keys)Enum.Parse(typeof(Keys), part, true); break;
                }
            }
            if (key == Keys.None)
                throw new FormatException("no main key");
            return new Hotkey(mods, key);
        }

        public override string ToString()
        {
            var parts = new List<string>();
            if ((Mods & Ctrl) != 0) parts.Add("Ctrl");
            if ((Mods & Alt) != 0) parts.Add("Alt");
            if ((Mods & Shift) != 0) parts.Add("Shift");
            if ((Mods & Win) != 0) parts.Add("Win");
            parts.Add(Key.ToString());
            return string.Join("+", parts);
        }

        public override bool Equals(object obj)
        {
            var other = obj as Hotkey;
            return other != null && other.Mods == Mods && other.Key == Key;
        }

        public override int GetHashCode()
        {
            return (int)Key ^ ((int)Mods << 24);
        }
    }

    class Lang
    {
        public string Code, Name;
        public string NoHidden, Settings, Exit, Untitled, HideFailed, RegisterFailed, ConfigErrors, AlreadyRunning;
        public string SettingsTitle, HotkeysGroup, CmdHide, CmdRestore, CmdRestoreAll, Add, Remove, Language, Autostart, Cancel, AlreadyAssigned;
        public string CaptureTitle, CapturePrompt;

        public static readonly Lang Uk = new Lang
        {
            Code = "uk",
            Name = "Українська",
            NoHidden = "Немає згорнутих вікон",
            Settings = "Налаштування...",
            Exit = "Вихід",
            Untitled = "(без назви)",
            HideFailed = "Не вдалося сховати вікно. Якщо воно запущене від адміністратора — запусти MinimizeToTray теж від адміністратора.",
            RegisterFailed = "Не вдалося зареєструвати: {0}\nМожливо, їх уже зайняла інша програма.",
            ConfigErrors = "Не вдалося розібрати в MinimizeToTray.ini:",
            AlreadyRunning = "MinimizeToTray вже запущено.",
            SettingsTitle = "MinimizeToTray — налаштування",
            HotkeysGroup = "Гарячі клавіші",
            CmdHide = "Згорнути активне вікно в трей",
            CmdRestore = "Розгорнути останнє згорнуте",
            CmdRestoreAll = "Розгорнути всі",
            Add = "Додати...",
            Remove = "Видалити",
            Language = "Мова:",
            Autostart = "Запускати разом з Windows",
            Cancel = "Скасувати",
            AlreadyAssigned = "{0} вже призначено на \"{1}\".",
            CaptureTitle = "Нова комбінація",
            CapturePrompt = "Натисни потрібну клавішу або комбінацію.\nEsc — скасувати.",
        };

        public static readonly Lang En = new Lang
        {
            Code = "en",
            Name = "English",
            NoHidden = "No hidden windows",
            Settings = "Settings...",
            Exit = "Exit",
            Untitled = "(untitled)",
            HideFailed = "Couldn't hide the window. If it runs as administrator, run MinimizeToTray as administrator too.",
            RegisterFailed = "Couldn't register: {0}\nAnother program may already be using them.",
            ConfigErrors = "Couldn't parse in MinimizeToTray.ini:",
            AlreadyRunning = "MinimizeToTray is already running.",
            SettingsTitle = "MinimizeToTray — Settings",
            HotkeysGroup = "Hotkeys",
            CmdHide = "Hide active window to tray",
            CmdRestore = "Restore last hidden window",
            CmdRestoreAll = "Restore all",
            Add = "Add...",
            Remove = "Remove",
            Language = "Language:",
            Autostart = "Start with Windows",
            Cancel = "Cancel",
            AlreadyAssigned = "{0} is already assigned to \"{1}\".",
            CaptureTitle = "New hotkey",
            CapturePrompt = "Press a key or key combination.\nEsc to cancel.",
        };

        public static readonly Lang[] All = { Uk, En };

        public static Lang T = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "uk" ? Uk : En;

        public string Command(Command cmd)
        {
            switch (cmd)
            {
                case MinimizeToTray.Command.Hide: return CmdHide;
                case MinimizeToTray.Command.Restore: return CmdRestore;
                default: return CmdRestoreAll;
            }
        }

        public override string ToString()
        {
            return Name;
        }
    }

    class Config
    {
        static readonly string FilePath = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "MinimizeToTray.ini");

        public static readonly Dictionary<Command, string> Names = new Dictionary<Command, string>
        {
            { Command.Hide, "hide" },
            { Command.Restore, "restore" },
            { Command.RestoreAll, "restoreall" },
        };

        public readonly Dictionary<Command, List<Hotkey>> Bindings = new Dictionary<Command, List<Hotkey>>();
        public Lang Language = Lang.T;

        public Config()
        {
            foreach (Command cmd in Enum.GetValues(typeof(Command)))
                Bindings[cmd] = new List<Hotkey>();
        }

        static Config Default()
        {
            var c = new Config();
            c.Bindings[Command.Hide].Add(new Hotkey(Hotkey.Alt, Keys.F1));
            c.Bindings[Command.Restore].Add(new Hotkey(Hotkey.Alt, Keys.F2));
            c.Bindings[Command.RestoreAll].Add(new Hotkey(0, Keys.F10));
            return c;
        }

        public static Config Load(List<string> errors)
        {
            if (!File.Exists(FilePath))
            {
                var d = Default();
                d.Save();
                return d;
            }

            var c = new Config();
            foreach (var raw in File.ReadAllLines(FilePath, Encoding.UTF8))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#"))
                    continue;

                var kv = line.Split(new[] { '=' }, 2);
                var name = kv[0].Trim().ToLowerInvariant();
                if (kv.Length == 2 && name == "language")
                {
                    var lang = Lang.All.FirstOrDefault(l => l.Code == kv[1].Trim().ToLowerInvariant());
                    if (lang == null)
                        errors.Add(line);
                    else
                        c.Language = lang;
                    continue;
                }

                var cmd = Names.FirstOrDefault(p => p.Value == name);
                if (kv.Length != 2 || cmd.Value == null)
                {
                    errors.Add(line);
                    continue;
                }

                foreach (var part in kv[1].Split(','))
                {
                    if (part.Trim().Length == 0)
                        continue;
                    try
                    {
                        c.Bindings[cmd.Key].Add(Hotkey.Parse(part));
                    }
                    catch (Exception e)
                    {
                        if (!(e is FormatException || e is ArgumentException))
                            throw;
                        errors.Add(part.Trim() + " (" + e.Message + ")");
                    }
                }
            }
            return c;
        }

        public void Save()
        {
            var lines = new List<string>
            {
                "; MinimizeToTray settings. language: uk | en",
                "; Hotkeys: several per action, comma-separated. Modifiers: Ctrl, Alt, Shift, Win.",
                "; Key names come from System.Windows.Forms.Keys (F1, A, D1, NumPad0, Pause...).",
                "language=" + Language.Code,
            };
            foreach (var p in Bindings)
                lines.Add(Names[p.Key] + "=" + string.Join(", ", p.Value));
            File.WriteAllLines(FilePath, lines, Encoding.UTF8);
        }
    }

    class HotkeyWindow : NativeWindow, IDisposable
    {
        const int WM_HOTKEY = 0x0312;

        readonly Action<Command> onHotkey;
        readonly Dictionary<int, Command> ids = new Dictionary<int, Command>();
        int nextId = 1;

        public HotkeyWindow(Action<Command> onHotkey)
        {
            this.onHotkey = onHotkey;
            CreateHandle(new CreateParams { Parent = new IntPtr(-3) }); // HWND_MESSAGE
        }

        public bool Register(Hotkey hk, Command cmd)
        {
            int id = nextId++;
            if (!Native.RegisterHotKey(Handle, id, hk.Mods | Native.MOD_NOREPEAT, (uint)hk.Key))
                return false;
            ids[id] = cmd;
            return true;
        }

        public void UnregisterAll()
        {
            foreach (var id in ids.Keys)
                Native.UnregisterHotKey(Handle, id);
            ids.Clear();
        }

        protected override void WndProc(ref Message m)
        {
            Command cmd;
            if (m.Msg == WM_HOTKEY && ids.TryGetValue(m.WParam.ToInt32(), out cmd))
            {
                onHotkey(cmd);
                return;
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            UnregisterAll();
            DestroyHandle();
        }
    }

    class HiddenWindow
    {
        public readonly IntPtr Handle;
        public readonly string Title;
        public readonly NotifyIcon Icon;

        public HiddenWindow(IntPtr handle, string title, NotifyIcon icon)
        {
            Handle = handle;
            Title = title;
            Icon = icon;
        }
    }

    class TrayApp : ApplicationContext
    {
        static readonly string[] ShellClasses = { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd" };

        readonly HotkeyWindow hotkeys;
        readonly NotifyIcon mainIcon;
        readonly List<HiddenWindow> hidden = new List<HiddenWindow>();
        readonly System.Windows.Forms.Timer watcher = new System.Windows.Forms.Timer { Interval = 2000 };
        readonly uint ownPid = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        Config config;
        bool settingsOpen;

        public TrayApp()
        {
            var errors = new List<string>();
            config = Config.Load(errors);
            Lang.T = config.Language;
            if (errors.Count > 0)
                MessageBox.Show(Lang.T.ConfigErrors + "\n\n" + string.Join("\n", errors), "MinimizeToTray", MessageBoxButtons.OK, MessageBoxIcon.Warning);

            hotkeys = new HotkeyWindow(OnHotkey);

            mainIcon = new NotifyIcon { Icon = AppIcon(), Text = "MinimizeToTray", ContextMenuStrip = new ContextMenuStrip(), Visible = true };
            mainIcon.ContextMenuStrip.Opening += (s, e) => { BuildMenu(); e.Cancel = false; };
            mainIcon.DoubleClick += (s, e) => ShowSettings();

            // The app may show a hidden window itself (e.g. a messenger on a new message) or close it.
            watcher.Tick += (s, e) =>
            {
                foreach (var hw in hidden.ToList())
                    if (!Native.IsWindow(hw.Handle) || Native.IsWindowVisible(hw.Handle))
                        Forget(hw);
            };
            watcher.Start();

            RegisterAll();
        }

        void OnHotkey(Command cmd)
        {
            switch (cmd)
            {
                case Command.Hide: HideForeground(); break;
                case Command.Restore: if (hidden.Count > 0) Restore(hidden[hidden.Count - 1]); break;
                case Command.RestoreAll: RestoreAll(); break;
            }
        }

        void RegisterAll()
        {
            hotkeys.UnregisterAll();
            var failed = new List<string>();
            foreach (var p in config.Bindings)
                foreach (var hk in p.Value)
                    if (!hotkeys.Register(hk, p.Key))
                        failed.Add(hk.ToString());

            if (failed.Count > 0)
                mainIcon.ShowBalloonTip(5000, "MinimizeToTray",
                    string.Format(Lang.T.RegisterFailed, string.Join(", ", failed)),
                    ToolTipIcon.Warning);
        }

        void HideForeground()
        {
            var hwnd = Native.GetForegroundWindow();
            if (hwnd == IntPtr.Zero || ShellClasses.Contains(Native.ClassName(hwnd)))
                return;
            uint pid;
            Native.GetWindowThreadProcessId(hwnd, out pid);
            if (pid == ownPid || hidden.Any(h => h.Handle == hwnd))
                return;

            Native.ShowWindow(hwnd, Native.SW_HIDE);
            if (Native.IsWindowVisible(hwnd))
            {
                mainIcon.ShowBalloonTip(3000, "MinimizeToTray", Lang.T.HideFailed, ToolTipIcon.Warning);
                return;
            }

            var title = Native.WindowText(hwnd);
            if (title.Length == 0)
                title = Lang.T.Untitled;
            var icon = new NotifyIcon
            {
                Icon = WindowIcon(hwnd),
                Text = title.Length > 63 ? title.Substring(0, 60) + "..." : title,
                Visible = true,
            };
            var hw = new HiddenWindow(hwnd, title, icon);
            icon.MouseClick += (s, e) => Restore(hw);
            hidden.Add(hw);
        }

        void Forget(HiddenWindow hw)
        {
            hidden.Remove(hw);
            hw.Icon.Visible = false;
            hw.Icon.Dispose();
        }

        void Restore(HiddenWindow hw)
        {
            Forget(hw);
            if (!Native.IsWindow(hw.Handle))
                return;
            Native.ShowWindow(hw.Handle, Native.SW_SHOW);
            if (Native.IsIconic(hw.Handle))
                Native.ShowWindow(hw.Handle, Native.SW_RESTORE);
            Native.SetForegroundWindow(hw.Handle);
        }

        void RestoreAll()
        {
            for (int i = hidden.Count - 1; i >= 0; i--)
                Restore(hidden[i]);
        }

        static Icon WindowIcon(IntPtr hwnd)
        {
            const uint SMTO_ABORTIFHUNG = 2;
            IntPtr h = IntPtr.Zero;
            foreach (var type in new[] { 2, 0, 1 }) // ICON_SMALL2, ICON_SMALL, ICON_BIG
            {
                Native.SendMessageTimeout(hwnd, Native.WM_GETICON, new IntPtr(type), IntPtr.Zero, SMTO_ABORTIFHUNG, 200, out h);
                if (h != IntPtr.Zero)
                    return Icon.FromHandle(h);
            }
            h = Native.GetClassLongPtr(hwnd, Native.GCLP_HICONSM);
            if (h == IntPtr.Zero)
                h = Native.GetClassLongPtr(hwnd, Native.GCLP_HICON);
            return h == IntPtr.Zero ? SystemIcons.Application : Icon.FromHandle(h);
        }

        static Icon AppIcon()
        {
            using (var stream = typeof(TrayApp).Assembly.GetManifestResourceStream("app.ico"))
                return new Icon(stream, SystemInformation.SmallIconSize);
        }

        string HotkeysText(Command cmd)
        {
            return string.Join(", ", config.Bindings[cmd]);
        }

        void BuildMenu()
        {
            var items = mainIcon.ContextMenuStrip.Items;
            items.Clear();

            if (hidden.Count == 0)
                items.Add(new ToolStripMenuItem(Lang.T.NoHidden) { Enabled = false });
            foreach (var hw in hidden.ToList())
                items.Add(new ToolStripMenuItem(hw.Title, hw.Icon.Icon.ToBitmap(), (s, e) => Restore(hw)));

            items.Add(new ToolStripSeparator());
            items.Add(new ToolStripMenuItem(Lang.T.CmdRestoreAll, null, (s, e) => RestoreAll())
            {
                Enabled = hidden.Count > 0,
                ShortcutKeyDisplayString = HotkeysText(Command.RestoreAll),
            });
            items.Add(new ToolStripMenuItem(Lang.T.Settings, null, (s, e) => ShowSettings()));
            items.Add(new ToolStripSeparator());
            items.Add(new ToolStripMenuItem(Lang.T.Exit, null, (s, e) => Exit()));
        }

        void ShowSettings()
        {
            if (settingsOpen)
                return;
            settingsOpen = true;
            // Registered hotkeys are swallowed system-wide, so they would never reach the capture dialog.
            hotkeys.UnregisterAll();
            using (var form = new SettingsForm(config))
            {
                if (form.ShowDialog() == DialogResult.OK)
                {
                    config = form.Result;
                    Lang.T = config.Language;
                    config.Save();
                }
            }
            settingsOpen = false;
            RegisterAll();
        }

        void Exit()
        {
            watcher.Stop();
            RestoreAll();
            hotkeys.Dispose();
            mainIcon.Visible = false;
            mainIcon.Dispose();
            ExitThread();
        }
    }

    class SettingsForm : Form
    {
        readonly Dictionary<Command, ListBox> lists = new Dictionary<Command, ListBox>();

        public Config Result { get; private set; }

        public SettingsForm(Config config)
        {
            var T = Lang.T;
            Text = T.SettingsTitle;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(10);
            Shown += (s, e) => Activate();

            var hotkeyTable = new TableLayoutPanel { ColumnCount = 3, AutoSize = true, Dock = DockStyle.Fill };
            foreach (var p in config.Bindings)
            {
                var list = new ListBox { Width = 200, Height = 70 };
                foreach (var hk in p.Value)
                    list.Items.Add(hk);
                lists[p.Key] = list;

                var add = new Button { Text = T.Add, AutoSize = true };
                add.Click += (s, e) => AddHotkey(list);
                var remove = new Button { Text = T.Remove, AutoSize = true };
                remove.Click += (s, e) => { if (list.SelectedItem != null) list.Items.Remove(list.SelectedItem); };

                var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true };
                buttons.Controls.Add(add);
                buttons.Controls.Add(remove);

                hotkeyTable.Controls.Add(new Label { Text = T.Command(p.Key), AutoSize = true, Margin = new Padding(3, 6, 10, 3) });
                hotkeyTable.Controls.Add(list);
                hotkeyTable.Controls.Add(buttons);
            }
            var hotkeyGroup = new GroupBox { Text = T.HotkeysGroup, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(8) };
            hotkeyGroup.Controls.Add(hotkeyTable);

            var language = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
            language.Items.AddRange(Lang.All);
            language.SelectedItem = config.Language;
            var languageRow = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
            languageRow.Controls.Add(new Label { Text = T.Language, AutoSize = true, Margin = new Padding(3, 7, 3, 3) });
            languageRow.Controls.Add(language);

            var autostart = new CheckBox { Text = T.Autostart, AutoSize = true, Checked = Autostart.Enabled, Margin = new Padding(6, 6, 3, 3) };

            var ok = new Button { Text = "OK", DialogResult = DialogResult.OK };
            var cancel = new Button { Text = T.Cancel, DialogResult = DialogResult.Cancel, AutoSize = true };
            ok.Click += (s, e) =>
            {
                Result = Collect();
                Result.Language = (Lang)language.SelectedItem;
                Autostart.Enabled = autostart.Checked;
            };
            var bottom = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 10, 0, 0) };
            bottom.Controls.Add(cancel);
            bottom.Controls.Add(ok);

            var layout = new TableLayoutPanel { ColumnCount = 1, AutoSize = true };
            layout.Controls.Add(hotkeyGroup);
            layout.Controls.Add(languageRow);
            layout.Controls.Add(autostart);
            layout.Controls.Add(bottom);
            Controls.Add(layout);
            CancelButton = cancel;
        }

        void AddHotkey(ListBox target)
        {
            using (var capture = new CaptureForm())
            {
                if (capture.ShowDialog(this) != DialogResult.OK)
                    return;
                var hk = capture.Result;
                var owner = lists.FirstOrDefault(p => p.Value.Items.Contains(hk));
                if (owner.Value != null)
                {
                    MessageBox.Show(this, string.Format(Lang.T.AlreadyAssigned, hk, Lang.T.Command(owner.Key)), "MinimizeToTray");
                    return;
                }
                target.Items.Add(hk);
            }
        }

        Config Collect()
        {
            var c = new Config();
            foreach (var p in lists)
                c.Bindings[p.Key].AddRange(p.Value.Items.Cast<Hotkey>());
            return c;
        }
    }

    static class Autostart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Name = "MinimizeToTray";

        static string RunValue
        {
            get { return "\"" + Application.ExecutablePath + "\""; }
        }

        public static bool Enabled
        {
            get
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                    return key != null && RunValue.Equals(key.GetValue(Name) as string, StringComparison.OrdinalIgnoreCase);
            }
            set
            {
                using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value)
                        key.SetValue(Name, RunValue);
                    else
                        key.DeleteValue(Name, false);
                }
            }
        }
    }

    class CaptureForm : Form
    {
        const int WM_SYSCOMMAND = 0x0112, SC_KEYMENU = 0xF100;

        public Hotkey Result { get; private set; }

        public CaptureForm()
        {
            Text = Lang.T.CaptureTitle;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(20);
            Controls.Add(new Label { Text = Lang.T.CapturePrompt, AutoSize = true });
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            var key = keyData & Keys.KeyCode;
            if (key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu || key == Keys.LWin || key == Keys.RWin)
                return true;

            uint mods = 0;
            if ((keyData & Keys.Control) != 0) mods |= Hotkey.Ctrl;
            if ((keyData & Keys.Alt) != 0) mods |= Hotkey.Alt;
            if ((keyData & Keys.Shift) != 0) mods |= Hotkey.Shift;
            if (Native.IsWinDown()) mods |= Hotkey.Win;

            if (key == Keys.Escape && mods == 0)
            {
                DialogResult = DialogResult.Cancel;
                return true;
            }

            Result = new Hotkey(mods, key);
            DialogResult = DialogResult.OK;
            return true;
        }

        protected override void WndProc(ref Message m)
        {
            // Lone Alt or F10 would otherwise enter window-menu mode and eat the next key.
            if (m.Msg == WM_SYSCOMMAND && (m.WParam.ToInt32() & 0xFFF0) == SC_KEYMENU)
                return;
            base.WndProc(ref m);
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool created;
            using (new Mutex(true, "MinimizeToTray_SingleInstance", out created))
            {
                if (!created)
                {
                    MessageBox.Show(Lang.T.AlreadyRunning, "MinimizeToTray");
                    return;
                }
                Native.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayApp());
            }
        }
    }
}
