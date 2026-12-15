using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Listecky;

public partial class MainWindow : Window
{
    static readonly (string Name, string Hex)[] Colors =
    {
        ("Žlutá", "#FFE066"), ("Růžová", "#FFB3C7"), ("Mátová", "#A8E6CF"),
        ("Modrá", "#A6D8FF"), ("Oranžová", "#FFC98B"), ("Fialová", "#D4C1FF"),
    };

    readonly MainViewModel _vm = new();
    Note? _drag; Point _start, _origin;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;
        try { Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/icon.ico")); } catch { }
        Board.Background = MakeBoard();
        Loaded += (_, _) => Dispatcher.BeginInvoke(Home, DispatcherPriority.ApplicationIdle);
        Closing += (_, _) => _vm.Save();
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
        if (_vm.Notes.Count > 0)
        {
            cx = (_vm.Notes.Min(n => n.X) + _vm.Notes.Max(n => n.X) + 210) / 2;
            cy = (_vm.Notes.Min(n => n.Y) + _vm.Notes.Max(n => n.Y) + 210) / 2;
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
        _drag = n; _start = e.GetPosition(Board); _origin = new Point(n.X, n.Y);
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
        _drag = null;
        ((FrameworkElement)sender).ReleaseMouseCapture();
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
