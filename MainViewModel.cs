using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Newtonsoft.Json;

namespace Listecky;

public class MainViewModel : ObservableObject
{
    static readonly string DataFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Listecky", "notes.json");

    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(400) };
    readonly Random _rnd = new();
    bool _loading; int _top = 1; string _search = ""; Note? _selected;

    public ObservableCollection<Note> Notes { get; } = new();
    public int Count => Notes.Count;
    public IRelayCommand DeleteSelectedCommand { get; }

    public string Search
    {
        get => _search;
        set { if (SetProperty(ref _search, value)) ApplyFilter(); }
    }

    public MainViewModel()
    {
        _timer.Tick += (_, _) => { _timer.Stop(); Save(); };
        Notes.CollectionChanged += OnNotes;
        DeleteSelectedCommand = new RelayCommand(DeleteSelected);
        Load();
    }

    public Note Add(string hex, Point pos, string text = "")
    {
        var n = new Note
        {
            X = Math.Clamp(pos.X, 0, 2990), Y = Math.Clamp(pos.Y, 0, 1990), Z = ++_top,
            Rotation = (_rnd.NextDouble() - 0.5) * 7, Hex = hex, Text = text
        };
        Notes.Add(n);
        Select(n);
        return n;
    }

    public void Select(Note? n)
    {
        if (_selected != null) _selected.IsSelected = false;
        _selected = n;
        if (n != null) n.IsSelected = true;
    }

    public void BringToFront(Note n) => n.Z = ++_top;

    public void Remove(Note n)
    {
        if (_selected == n) _selected = null;
        Notes.Remove(n);
    }

    public void DeleteSelected() { if (_selected != null) Remove(_selected); }

    void ApplyFilter()
    {
        var q = _search.Trim();
        foreach (var n in Notes)
            n.Dimmed = q.Length > 0 && !n.Text.Contains(q, StringComparison.CurrentCultureIgnoreCase);
    }

    void OnNotes(object? s, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems != null) foreach (Note n in e.NewItems) n.PropertyChanged += OnNote;
        if (e.OldItems != null) foreach (Note n in e.OldItems) n.PropertyChanged -= OnNote;
        OnPropertyChanged(nameof(Count));
        ScheduleSave();
    }

    void OnNote(object? s, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(Note.IsSelected) or nameof(Note.Dimmed) or nameof(Note.Opacity)) return;
        ScheduleSave();
    }

    void ScheduleSave() { if (!_loading) { _timer.Stop(); _timer.Start(); } }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(DataFile)!);
            var tmp = DataFile + ".tmp";
            File.WriteAllText(tmp, JsonConvert.SerializeObject(Notes, Formatting.Indented));
            File.Move(tmp, DataFile, true);
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Uložení selhalo: " + ex.Message); }
    }

    void Load()
    {
        _loading = true;
        try
        {
            if (File.Exists(DataFile))
                foreach (var n in JsonConvert.DeserializeObject<List<Note>>(File.ReadAllText(DataFile)) ?? new())
                {
                    Notes.Add(n);
                    _top = Math.Max(_top, n.Z);
                }
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine("Načtení selhalo: " + ex.Message); }
        _loading = false;
    }
}
