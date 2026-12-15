using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Listecky;

public partial class MainWindow : Window
{
    internal static readonly (string Name, string Hex)[] Colors =
    {
        ("Žlutá", "#FFE066"), ("Růžová", "#FFB3C7"), ("Mátová", "#A8E6CF"),
        ("Modrá", "#A6D8FF"), ("Oranžová", "#FFC98B"), ("Fialová", "#D4C1FF"),
    };

    readonly MainViewModel _vm = new();
    Note? _drag; Point _start, _origin, _grab;
    readonly Dictionary<Note, StickyWindow> _stickies = new();
    System.Windows.Forms.NotifyIcon? _tray;
    bool _exiting;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;
        try { Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/icon.ico")); } catch { }
        Board.Background = MakeBoard();
        Loaded += (_, _) => Dispatcher.BeginInvoke(Home, DispatcherPriority.ApplicationIdle);
        Closing += OnClosing;
        SetupTray();
        foreach (var n in _vm.Notes.Where(n => n.Detached).ToList()) OpenSticky(n);
    }

    // ---------- podklad s tečkovanou mřížkou ----------
    static ImageBrush MakeBoard()
    {
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xF3, 0xF1, 0xEC)), null, new Rect(0, 0, 32, 32));
            dc.DrawEllipse(new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xD4, 0xD0, 0xC6)), null, new Point(16, 16), 1.3, 1.3);
        }
        var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(32, 32, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv); rtb.Freeze();
        var br = new ImageBrush(rtb)
        {
            TileMode = TileMode.Tile, Stretch = Stretch.None,
            Viewport = new Rect(0, 0, 32, 32), ViewportUnits = BrushMappingMode.Absolute
        };
        br.Freeze();
        return br;
    }

    void Home()
    {
        double cx = 550, cy = 360;
        var vis = _vm.Notes.Where(n => !n.Detached).ToList();
        if (vis.Count > 0)
        {
            cx = (vis.Min(n => n.X) + vis.Max(n => n.X) + 210) / 2;
            cy = (vis.Min(n => n.Y) + vis.Max(n => n.Y) + 210) / 2;
        }
        Scroller.ScrollToHorizontalOffset(cx - Scroller.ViewportWidth / 2);
        Scroller.ScrollToVerticalOffset(cy - Scroller.ViewportHeight / 2);
    }

    // ---------- přidávání ----------
    void AddNote(string hex, Point pos, string text = "")
    {
        var n = _vm.Add(hex, pos, text);
        Dispatcher.BeginInvoke(() =>
        {
            if (Board.ItemContainerGenerator.ContainerFromItem(n) is DependencyObject c) FindChild<TextBox>(c)?.Focus();
        }, DispatcherPriority.Loaded);
    }

    void NewNote_Click(object sender, RoutedEventArgs e) => AddAtCenter((string)((Button)sender).Tag);

    void AddAtCenter(string hex)
    {
        var rnd = Random.Shared;
        var c = new Point(Scroller.HorizontalOffset + Scroller.ViewportWidth / 2,
                          Scroller.VerticalOffset + Scroller.ViewportHeight / 2);
        AddNote(hex, new Point(c.X - 105 + rnd.Next(-40, 40), c.Y - 105 + rnd.Next(-40, 40)));
    }

    void Board_PreviewDown(object sender, MouseButtonEventArgs e)
    {
        if (IsOnNote(e.OriginalSource as DependencyObject)) return;
        Keyboard.ClearFocus();
        _vm.Select(null);
        if (e.ClickCount == 2)
        {
            var p = e.GetPosition(Board);
            AddNote(Colors[0].Hex, new Point(p.X - 105, p.Y - 20));
            e.Handled = true;
        }
    }

    // ---------- lístek: výběr, tažení, menu ----------
    void Note_PreviewDown(object sender, MouseButtonEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not Note n) return;
        _vm.Select(n);
        _vm.BringToFront(n);
    }

    void Note_Down(object sender, MouseButtonEventArgs e)
    {
        var fe = (FrameworkElement)sender;
        if (fe.DataContext is not Note n) return;
        Keyboard.ClearFocus();
        _grab = e.GetPosition(fe); _drag = n; _start = e.GetPosition(Board); _origin = new Point(n.X, n.Y);
        fe.CaptureMouse();
    }

    void Note_Move(object sender, MouseEventArgs e)
    {
        var fe = (FrameworkElement)sender;
        if (_drag == null || !fe.IsMouseCaptured || e.LeftButton != MouseButtonState.Pressed) return;
        var p = e.GetPosition(Board);
        _drag.X = Math.Clamp(_origin.X + p.X - _start.X, 0, 2990);
        _drag.Y = Math.Clamp(_origin.Y + p.Y - _start.Y, 0, 1990);
    }

    void Note_Up(object sender, MouseButtonEventArgs e)
    {
        var n = _drag; _drag = null;
        ((FrameworkElement)sender).ReleaseMouseCapture();
        if (n == null) return;
        var p = e.GetPosition(this);
        if (!new Rect(-8, -40, ActualWidth + 16, ActualHeight + 48).Contains(p))
        {
            var dip = ToDip(PointToScreen(p));            // puštěno mimo okno => na plochu
            Detach(n, new Point(dip.X - _grab.X, dip.Y - _grab.Y));
        }
    }

    void Note_RightUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.DataContext is not Note n) return;
        _vm.Select(n);
        var m = new ContextMenu { PlacementTarget = fe };
        foreach (var (name, hex) in Colors)
        {
            var mi = new MenuItem
            {
                Header = name,
                Icon = new System.Windows.Shapes.Ellipse
                {
                    Width = 14, Height = 14, Fill = (Brush)new BrushConverter().ConvertFromString(hex)!
                }
            };
            mi.Click += (_, _) => n.Hex = hex;
            m.Items.Add(mi);
        }
        m.Items.Add(new Separator());
        var pop = new MenuItem { Header = "Vytáhnout na plochu" };
        pop.Click += (_, _) => Detach(n, ToDip(fe.PointToScreen(new Point(0, 0))));
        m.Items.Add(pop);
        var dup = new MenuItem { Header = "Duplikovat" };
        dup.Click += (_, _) => AddNote(n.Hex, new Point(n.X + 30, n.Y + 30), n.Text);
        var del = new MenuItem { Header = "Smazat" };
        del.Click += (_, _) => _vm.Remove(n);
        m.Items.Add(dup); m.Items.Add(del);
        m.IsOpen = true;
        e.Handled = true;
    }

    void Text_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        Keyboard.ClearFocus();
        Focus();
        e.Handled = true;
    }

    void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete && Keyboard.FocusedElement is not TextBox)
        {
            _vm.DeleteSelected(); e.Handled = true;
        }
        else if (e.Key == Key.N && Keyboard.Modifiers == ModifierKeys.Control)
        {
            AddAtCenter(Colors[0].Hex); e.Handled = true;
        }
    }

    // ---------- lístky na ploše ----------
    Point ToDip(Point px)
    {
        var ct = PresentationSource.FromVisual(this)?.CompositionTarget;
        return ct != null ? ct.TransformFromDevice.Transform(px) : px;
    }

    Point ViewCenter() => new(Scroller.HorizontalOffset + Scroller.ViewportWidth / 2,
                              Scroller.VerticalOffset + Scroller.ViewportHeight / 2);

    internal void Detach(Note n, Point screenDip)
    {
        n.DeskX = screenDip.X; n.DeskY = screenDip.Y; n.Detached = true;
        _vm.Select(null);
        OpenSticky(n);
    }

    void OpenSticky(Note n)
    {
        if (_stickies.ContainsKey(n)) return;
        var w = new StickyWindow(n, this);
        _stickies[n] = w;
        w.Show(); w.Activate();
    }

    internal void Attach(Note n)
    {
        if (_stickies.Remove(n, out var w)) { w.Quiet = true; w.Close(); }
        ReturnToBoard(n);
    }

    internal void OnStickyClosed(Note n) { _stickies.Remove(n); ReturnToBoard(n); }

    void ReturnToBoard(Note n)
    {
        var c = ViewCenter();
        n.X = Math.Clamp(c.X - 105 + Random.Shared.Next(-30, 30), 0, 2990);
        n.Y = Math.Clamp(c.Y - 105 + Random.Shared.Next(-30, 30), 0, 1990);
        n.Detached = false;
        _vm.BringToFront(n);
        ShowBoard();
        _vm.Select(n);
    }

    internal void DeleteNote(Note n)
    {
        if (_stickies.Remove(n, out var w)) { w.Quiet = true; w.Close(); }
        _vm.Remove(n);
        if (!IsVisible && !_vm.Notes.Any(x => x.Detached)) ShowBoard();
    }

    internal void ShowBoard()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    void SetupTray()
    {
        System.Drawing.Icon ico;
        try { ico = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? System.Drawing.SystemIcons.Application; }
        catch { ico = System.Drawing.SystemIcons.Application; }
        _tray = new System.Windows.Forms.NotifyIcon { Icon = ico, Text = "Lístečky", Visible = true };
        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add("Otevřít nástěnku", null, (_, _) => ShowBoard());
        menu.Items.Add("Ukončit", null, (_, _) => { _exiting = true; Close(); });
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => ShowBoard();
    }

    void OnClosing(object? sender, CancelEventArgs e)
    {
        _vm.Save();
        if (!_exiting && _vm.Notes.Any(n => n.Detached))
        {
            e.Cancel = true;   // lístky na ploše zůstanou žít, aplikace se schová do oznamovací oblasti
            Hide();
            return;
        }
        foreach (var w in _stickies.Values.ToList()) { w.Quiet = true; w.Close(); }
        _tray?.Dispose();
        Application.Current.Shutdown();
    }

    // ---------- pomocné ----------
    static bool IsOnNote(DependencyObject? d)
    {
        while (d != null)
        {
            if (d is ContentPresenter cp && cp.Content is Note) return true;
            d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
        }
        return false;
    }

    static T? FindChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var c = VisualTreeHelper.GetChild(parent, i);
            if (c is T t) return t;
            var r = FindChild<T>(c);
            if (r != null) return r;
        }
        return null;
    }
}
