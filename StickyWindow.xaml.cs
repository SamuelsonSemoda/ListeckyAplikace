using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Listecky;

/// <summary>Lístek vytažený z nástěnky na plochu – samostatné okno bez rámečku.</summary>
public partial class StickyWindow : Window
{
    readonly Note _n;
    readonly MainWindow _main;
    public bool Quiet;   // true = zavírá ho hlavní okno, nevracet na nástěnku

    public StickyWindow(Note n, MainWindow main)
    {
        InitializeComponent();
        _n = n; _main = main; DataContext = n;
        Topmost = n.Pinned;
        UpdatePin();
        double vl = SystemParameters.VirtualScreenLeft, vt = SystemParameters.VirtualScreenTop;
        double vw = SystemParameters.VirtualScreenWidth, vh = SystemParameters.VirtualScreenHeight;
        Left = Math.Clamp(n.DeskX - 20, vl - 20, vl + vw - 140);
        Top = Math.Clamp(n.DeskY - 20, vt - 20, vt + vh - 140);
        LocationChanged += (_, _) => { _n.DeskX = Left + 20; _n.DeskY = Top + 20; };
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        if (!Quiet) _main.OnStickyClosed(_n);   // např. Alt+F4 => lístek se vrátí na nástěnku
    }

    void UpdatePin() => PinIcon.Foreground = _n.Pinned ? new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x3B, 0x82, 0xF6))
                                                       : new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x6E, 0x69, 0x5F));

    void Root_Down(object s, MouseButtonEventArgs e)
    {
        if (e.ButtonState != MouseButtonState.Pressed) return;
        try { DragMove(); } catch { }
    }

    void Hover_Enter(object s, MouseEventArgs e) => Tools.Opacity = 1;
    void Hover_Leave(object s, MouseEventArgs e) => Tools.Opacity = 0;

    void Pin_Click(object s, RoutedEventArgs e) { _n.Pinned = !_n.Pinned; Topmost = _n.Pinned; UpdatePin(); }
    void Back_Click(object s, RoutedEventArgs e) => _main.Attach(_n);
    void Del_Click(object s, RoutedEventArgs e) => _main.DeleteNote(_n);

    void Text_KeyDown(object s, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        Keyboard.ClearFocus(); Focus(); e.Handled = true;
    }

    void Root_RightUp(object s, MouseButtonEventArgs e)
    {
        var m = new ContextMenu();
        foreach (var (name, hex) in MainWindow.Colors)
        {
            var mi = new MenuItem
            {
                Header = name,
                Icon = new System.Windows.Shapes.Ellipse { Width = 14, Height = 14, Fill = (Brush)new BrushConverter().ConvertFromString(hex)! }
            };
            mi.Click += (_, _) => _n.Hex = hex;
            m.Items.Add(mi);
        }
        m.Items.Add(new Separator());
        var back = new MenuItem { Header = "Vrátit na nástěnku" };
        back.Click += (_, _) => _main.Attach(_n);
        var del = new MenuItem { Header = "Smazat" };
        del.Click += (_, _) => _main.DeleteNote(_n);
        m.Items.Add(back); m.Items.Add(del);
        m.IsOpen = true;
        e.Handled = true;
    }
}
