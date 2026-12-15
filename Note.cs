using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Newtonsoft.Json;

namespace Listecky;

public class Note : ObservableObject
{
    double _x, _y, _rot; int _z; string _text = "", _hex = "#FFE066"; bool _sel, _dim; Brush? _brush;

    bool _detached, _pinned; double _dx, _dy;
    public bool Detached { get => _detached; set => SetProperty(ref _detached, value); }
    public bool Pinned { get => _pinned; set => SetProperty(ref _pinned, value); }
    public double DeskX { get => _dx; set => SetProperty(ref _dx, value); }
    public double DeskY { get => _dy; set => SetProperty(ref _dy, value); }

    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public double X { get => _x; set => SetProperty(ref _x, value); }
    public double Y { get => _y; set => SetProperty(ref _y, value); }
    public int Z { get => _z; set => SetProperty(ref _z, value); }
    public double Rotation { get => _rot; set => SetProperty(ref _rot, value); }
    public string Text { get => _text; set => SetProperty(ref _text, value ?? ""); }
    public string Hex
    {
        get => _hex;
        set { if (SetProperty(ref _hex, value)) { _brush = null; OnPropertyChanged(nameof(Brush)); } }
    }

    [JsonIgnore] public bool IsSelected { get => _sel; set => SetProperty(ref _sel, value); }
    [JsonIgnore] public bool Dimmed { get => _dim; set { if (SetProperty(ref _dim, value)) OnPropertyChanged(nameof(Opacity)); } }
    [JsonIgnore] public double Opacity => _dim ? 0.25 : 1.0;
    [JsonIgnore] public Brush Brush => _brush ??= Make(_hex);

    static Brush Make(string hex)
    {
        var b = new SolidColorBrush((System.Windows.Media.Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }
}
