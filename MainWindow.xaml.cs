using System;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Media;

namespace REPOJumpscareApp;

public partial class MainWindow : Window
{
    private const int HotkeyId = 0x517;
    private const int WM_HOTKEY = 0x0312;

    // CTRL + ALT + Å
    private const uint MOD_CONTROL = 0x0002;
    private const uint MOD_ALT = 0x0001;
    private const uint VK_OEM_3 = 0xC0;

    private HwndSource? _source;
    private bool _playing;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool RegisterHotKey(
        IntPtr hWnd,
        int id,
        uint fsModifiers,
        uint vk);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(
        IntPtr hWnd,
        int id);

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
        Closed += OnClosed;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _source = (HwndSource)PresentationSource.FromVisual(this)!;
        _source.AddHook(WndProc);

        bool registered = RegisterHotKey(
            _source.Handle,
            HotkeyId,
            MOD_CONTROL | MOD_ALT,
            VK_OEM_3);

        if (!registered)
        {
            MessageBox.Show(
                "Ctrl + Alt + Å kunne ikke registreres.",
                "R.E.P.O. Jumpscare",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private IntPtr WndProc(
        IntPtr hwnd,
        int msg,
        IntPtr wParam,
        IntPtr lParam,
        ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            handled = true;

            Dispatcher.BeginInvoke(
                new Action(() => ShowJumpscare("jumpscare2.mp4")));
        }

        return IntPtr.Zero;
    }

    private void ShowJumpscare(string fileName)
    {
        if (_playing)
            return;

        var videoPath = Path.Combine(
            AppContext.BaseDirectory,
            fileName);

        if (!File.Exists(videoPath))
        {
            MessageBox.Show(
                $"{fileName} mangler ved siden af programmet.",
                "R.E.P.O. Jumpscare",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            return;
        }

        _playing = true;

        var overlay = new Window
        {
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            WindowState = WindowState.Maximized,
            Topmost = true,
            ShowInTaskbar = false,
            ShowActivated = true,
            Background = Brushes.Black
        };

        var media = new MediaElement
        {
            LoadedBehavior = MediaState.Manual,
            UnloadedBehavior = MediaState.Stop,
            Stretch = Stretch.Fill,
            Volume = 1.0,
            Source = new Uri(videoPath, UriKind.Absolute)
        };

        overlay.Content = media;

        media.MediaEnded += (_, _) =>
        {
            overlay.Close();
            _playing = false;
        };

        overlay.KeyDown += (_, ev) =>
        {
            if (ev.Key == System.Windows.Input.Key.Escape)
                overlay.Close();
        };

        overlay.Closed += (_, _) =>
        {
            _playing = false;
        };

        overlay.ContentRendered += (_, _) =>
        {
            overlay.Activate();
            overlay.Topmost = false;
            overlay.Topmost = true;
            media.Play();
        };

        overlay.ShowDialog();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        if (_source?.Handle is IntPtr h && h != IntPtr.Zero)
        {
            UnregisterHotKey(h, HotkeyId);
            _source.RemoveHook(WndProc);
        }
    }
}
