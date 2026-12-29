using System.Windows;
using System.Windows.Media;

namespace StreemDask.Services;

public static class SystemIconFactory
{
    public static ImageSource? Create(string name)
    {
        var group = new DrawingGroup { ClipGeometry = new RectangleGeometry(new Rect(0, 0, 24, 24)) };
        var foreground = new SolidColorBrush(Color.FromRgb(232, 237, 245));
        var dark = new SolidColorBrush(Color.FromRgb(12, 15, 20));

        switch (name)
        {
            case "Screenshot":
                AddLine(group, foreground, 2, 8, 2, 2);
                AddLine(group, foreground, 2, 2, 8, 2);
                AddLine(group, foreground, 16, 2, 22, 2);
                AddLine(group, foreground, 22, 2, 22, 8);
                AddLine(group, foreground, 2, 16, 2, 22);
                AddLine(group, foreground, 2, 22, 8, 22);
                AddLine(group, foreground, 16, 22, 22, 22);
                AddLine(group, foreground, 22, 22, 22, 16);
                AddRectangle(group, foreground, 7, 7, 10, 10, 1.5);
                break;
            case "Settings":
                for (var angle = 0; angle < 360; angle += 45)
                {
                    var tooth = new RectangleGeometry(new Rect(10, 1, 4, 7))
                    {
                        Transform = new RotateTransform(angle, 12, 12)
                    };
                    group.Children.Add(new GeometryDrawing(foreground, null, tooth));
                }
                AddEllipse(group, foreground, 4, 4, 16, 16);
                AddEllipse(group, dark, 8, 8, 8, 8);
                break;
            case "Mute":
                AddSpeaker(group, foreground);
                AddLine(group, foreground, 16, 8, 22, 16);
                AddLine(group, foreground, 22, 8, 16, 16);
                break;
            case "Video":
                AddRectangle(group, foreground, 2, 5, 13, 14, 2);
                AddPolygon(group, foreground, (15, 9), (22, 5), (22, 19), (15, 15));
                AddEllipse(group, dark, 6, 8, 6, 8);
                break;
            case "Sound-":
                AddSpeaker(group, foreground);
                AddLine(group, foreground, 16, 12, 22, 12);
                break;
            case "Sound+":
                AddSpeaker(group, foreground);
                AddLine(group, foreground, 16, 12, 22, 12);
                AddLine(group, foreground, 19, 9, 19, 15);
                break;
            case "Bright-":
                AddSun(group, foreground);
                AddLine(group, foreground, 9, 19, 15, 19);
                break;
            case "Bright+":
                AddSun(group, foreground);
                AddLine(group, foreground, 9, 19, 15, 19);
                AddLine(group, foreground, 12, 16, 12, 22);
                break;
            case "Win Lock":
                AddEllipse(group, foreground, 6, 2, 12, 13);
                AddRectangle(group, dark, 8, 9, 8, 7);
                AddRectangle(group, foreground, 4, 10, 16, 12, 2);
                AddEllipse(group, dark, 10, 14, 4, 4);
                break;
            case "Sleep":
                var ring = new EllipseGeometry(new Rect(3, 3, 18, 18));
                group.Children.Add(new GeometryDrawing(null, new Pen(foreground, 2.2), ring));
                AddRectangle(group, dark, 9, 1, 6, 5);
                AddLine(group, foreground, 12, 2, 12, 12);
                break;
            default:
                return null;
        }

        group.Freeze();
        var image = new DrawingImage(group);
        image.Freeze();
        return image;
    }

    private static void AddSpeaker(DrawingGroup group, Brush brush) =>
        AddPolygon(group, brush, (2, 9), (7, 9), (12, 5), (12, 19), (7, 15), (2, 15));

    private static void AddSun(DrawingGroup group, Brush brush)
    {
        AddEllipse(group, brush, 8, 8, 8, 8);
        AddLine(group, brush, 12, 1, 12, 5);
        AddLine(group, brush, 12, 19, 12, 23);
        AddLine(group, brush, 1, 12, 5, 12);
        AddLine(group, brush, 19, 12, 23, 12);
        AddLine(group, brush, 4, 4, 6.5, 6.5);
        AddLine(group, brush, 17.5, 17.5, 20, 20);
        AddLine(group, brush, 18, 6, 20, 4);
        AddLine(group, brush, 4, 20, 6, 18);
    }

    private static void AddEllipse(DrawingGroup group, Brush brush, double x, double y, double width, double height) =>
        group.Children.Add(new GeometryDrawing(brush, null, new EllipseGeometry(new Rect(x, y, width, height))));

    private static void AddRectangle(DrawingGroup group, Brush brush, double x, double y, double width, double height, double radius = 0) =>
        group.Children.Add(new GeometryDrawing(brush, null, new RectangleGeometry(new Rect(x, y, width, height), radius, radius)));

    private static void AddLine(DrawingGroup group, Brush brush, double x1, double y1, double x2, double y2) =>
        group.Children.Add(new GeometryDrawing(null, new Pen(brush, 1.8), new LineGeometry(new Point(x1, y1), new Point(x2, y2))));

    private static void AddPolygon(DrawingGroup group, Brush brush, params (double X, double Y)[] points)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new Point(points[0].X, points[0].Y), true, true);
            context.PolyLineTo(points.Skip(1).Select(point => new Point(point.X, point.Y)).ToArray(), true, false);
        }
        geometry.Freeze();
        group.Children.Add(new GeometryDrawing(brush, null, geometry));
    }
}
