using Avalonia.Media;
using Avalonia;

namespace SpaceTraffic;

public class Shapes
{
    private static void DrawPoints(DrawingContext context, double[] px, double[] py, double scale, Point position, IBrush brush)
    {
        var points = new Point[px.Length];
        for (int i = 0; i < px.Length; i++)
        {
            points[i] = new Point(px[i] * scale + position.X, py[i] * scale + position.Y);
        }

        var geometry = new StreamGeometry();
        using (var gctx = geometry.Open())
        {
            gctx.BeginFigure(points[0], true);
            for (int i = 1; i < points.Length; i++)
            {
                gctx.LineTo(points[i]);
            }
            gctx.EndFigure(true);
        }

        context.DrawGeometry(brush, null, geometry);
    }

    public static void DrawArrowUp(DrawingContext context, double scale, Point position, IBrush brush)
    {
        double[] px = [0.4, 0.8, 0.6, 0.6, 0.2, 0.2, 0];
        double[] py = [0, 0.5, 0.5, 1, 1, 0.5, 0.5];

        DrawPoints(context, px, py, scale, position, brush);
    }

    public static void DrawArrowDown(DrawingContext context, double scale, Point position, IBrush brush)
    {
        double[] px = [0.4, 0.8, 0.6, 0.6, 0.2, 0.2, 0];
        double[] py = [1, 0.5, 0.5, 0, 0, 0.5, 0.5];

        DrawPoints(context, px, py, scale, position, brush);
    }
}