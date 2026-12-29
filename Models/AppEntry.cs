using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Windows.Media;

namespace StreemDask.Models;

public sealed class AppEntry : INotifyPropertyChanged
{
    private string _name = "New app";
    private string _subtitle = "Application";
    private string _shortcut = "APP";
    private string _icon = "https://www.google.com/s2/favicons?domain=example.com&sz=128";
    private string _target = "https://";
    private string _arguments = "";
    private ImageSource? _iconImage;
    private Brush _tileBrush = new SolidColorBrush(Color.FromRgb(23, 26, 32));
    private string _labelColor = "#F3F5F7";

    public string Name
    {
        get => _name;
        set
        {
            SetField(ref _name, value);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IconMark)));
        }
    }
    public string Subtitle { get => _subtitle; set => SetField(ref _subtitle, value); }
    public string Shortcut { get => _shortcut; set => SetField(ref _shortcut, value); }
    public string Icon { get => _icon; set => SetField(ref _icon, value); }
    public string Target { get => _target; set => SetField(ref _target, value); }
    public string Arguments { get => _arguments; set => SetField(ref _arguments, value); }
    [JsonIgnore]
    public Brush TileBrush
    {
        get => _tileBrush;
        set
        {
            if (ReferenceEquals(_tileBrush, value)) return;
            _tileBrush = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TileBrush)));
        }
    }
    [JsonIgnore]
    public string LabelColor { get => _labelColor; set => SetField(ref _labelColor, value); }
    [JsonIgnore]
    public string IconMark
    {
        get
        {
            var words = Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return words.Length > 1
                ? string.Concat(words.Take(2).Select(word => word[0])).ToUpperInvariant()
                : Name[..Math.Min(Name.Length, 2)].ToUpperInvariant();
        }
    }
    [JsonIgnore]
    public ImageSource? IconImage
    {
        get => _iconImage;
        set
        {
            if (ReferenceEquals(_iconImage, value)) return;
            _iconImage = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IconImage)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public AppEntry Copy() => new()
    {
        Name = Name,
        Subtitle = Subtitle,
        Shortcut = Shortcut,
        Icon = Icon,
        Target = Target,
        Arguments = Arguments
    };

    private void SetField(ref string field, string? value, [CallerMemberName] string? propertyName = null)
    {
        var normalized = value ?? "";
        if (field == normalized) return;
        field = normalized;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
