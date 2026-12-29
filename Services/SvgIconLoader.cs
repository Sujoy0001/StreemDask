using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;
using StreemDask.Models;

namespace StreemDask.Services;

public static class SvgIconLoader
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(8) };
    private static readonly ConcurrentDictionary<string, Lazy<Task<ImageSource?>>> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static Task<ImageSource?> LoadAsync(string source)
    {
        if (string.IsNullOrWhiteSpace(source)) return Task.FromResult<ImageSource?>(null);
        return Cache.GetOrAdd(source, static uri =>
            new Lazy<Task<ImageSource?>>(() => LoadCoreAsync(uri), LazyThreadSafetyMode.ExecutionAndPublication)).Value;
    }

    public static async Task LoadIntoAsync(AppEntry entry)
    {
        try
        {
            entry.IconImage = await LoadAsync(entry.Icon);
        }
        catch (Exception)
        {
            entry.IconImage = null;
        }
    }

    private static async Task<ImageSource?> LoadCoreAsync(string source)
    {
        byte[] bytes;
        string? contentType = null;

        if (source.StartsWith("pack://application:,,,/", StringComparison.OrdinalIgnoreCase))
        {
            var resource = Application.GetResourceStream(new Uri(source, UriKind.Absolute))
                           ?? throw new FileNotFoundException("The SVG resource could not be found.", source);
            using var resourceStream = resource.Stream;
            using var memory = new MemoryStream();
            await resourceStream.CopyToAsync(memory);
            bytes = memory.ToArray();
            contentType = "image/svg+xml";
        }
        else if (source.StartsWith("asset:", StringComparison.OrdinalIgnoreCase))
        {
            var assetName = source["asset:".Length..];
            if (string.IsNullOrWhiteSpace(assetName) || Path.GetFileName(assetName) != assetName)
                throw new InvalidDataException("The local icon asset name is invalid.");

            source = Path.Combine(AppContext.BaseDirectory, "Assets", "Icons", assetName);
            bytes = await File.ReadAllBytesAsync(source);
        }
        else if (Uri.TryCreate(source, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            using var response = await Client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();
            contentType = response.Content.Headers.ContentType?.MediaType;
            bytes = await response.Content.ReadAsByteArrayAsync();
        }
        else if (File.Exists(source))
        {
            bytes = await File.ReadAllBytesAsync(source);
        }
        else
        {
            return null;
        }

        var isSvg = string.Equals(contentType, "image/svg+xml", StringComparison.OrdinalIgnoreCase) ||
                    source.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) ||
                    (Uri.TryCreate(source, UriKind.Absolute, out var sourceUri) &&
                     sourceUri.Host.EndsWith("simpleicons.org", StringComparison.OrdinalIgnoreCase));

        return isSvg ? ParseSvg(bytes) : ParseBitmap(bytes);
    }

    private static ImageSource ParseSvg(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        var root = XDocument.Load(stream).Root ?? throw new InvalidDataException("The SVG file has no root element.");
        var viewBox = (string?)root.Attribute("viewBox");
        var viewBoxParts = viewBox?.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
        if (viewBoxParts is not { Length: 4 } ||
            !double.TryParse(viewBoxParts[0], CultureInfo.InvariantCulture, out var x) ||
            !double.TryParse(viewBoxParts[1], CultureInfo.InvariantCulture, out var y) ||
            !double.TryParse(viewBoxParts[2], CultureInfo.InvariantCulture, out var width) ||
            !double.TryParse(viewBoxParts[3], CultureInfo.InvariantCulture, out var height) ||
            width <= 0 || height <= 0)
        {
            throw new InvalidDataException("The SVG file has an invalid viewBox.");
        }

        var scaleX = 96d / width;
        var scaleY = 96d / height;
        var group = new DrawingGroup { ClipGeometry = new RectangleGeometry(new Rect(0, 0, 96, 96)) };
        var rootFill = (string?)root.Attribute("fill");

        foreach (var path in root.Descendants().Where(element => element.Name.LocalName == "path"))
        {
            var data = (string?)path.Attribute("d");
            if (string.IsNullOrWhiteSpace(data)) continue;

            var fill = (string?)path.Attribute("fill") ?? rootFill;
            if (string.IsNullOrWhiteSpace(fill) || fill.Equals("currentColor", StringComparison.OrdinalIgnoreCase))
                fill = "#E5EAF2";

            var color = ColorConverter.ConvertFromString(fill) is Color parsedColor ? parsedColor : Color.FromRgb(229, 234, 242);
            var geometry = Geometry.Parse(data).Clone();
            geometry.Transform = new MatrixTransform(scaleX, 0, 0, scaleY, -x * scaleX, -y * scaleY);
            group.Children.Add(new GeometryDrawing(new SolidColorBrush(color), null, geometry));
        }

        if (group.Children.Count == 0) throw new InvalidDataException("The SVG file contains no path icons.");
        group.Freeze();
        var drawing = new DrawingImage(group);
        drawing.Freeze();
        return drawing;
    }

    private static ImageSource ParseBitmap(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }
}
