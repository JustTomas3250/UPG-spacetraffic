using Avalonia.Media;
using Avalonia;
using System;

namespace SpaceTraffic;

public class Shapes
{
    //zpracuje body obrázku a vrací streamgeometry
    private static StreamGeometry PrepareGeometry(double[] px, double[] py, double scale, Point position)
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

        return geometry;
    }

    //vykresluje šipku nahoru
    public static void DrawArrowUp(DrawingContext context, double scale, Point position, IBrush brush)
    {
        double[] px = [0.4, 0.8, 0.6, 0.6, 0.2, 0.2, 0];
        double[] py = [0, 0.5, 0.5, 1, 1, 0.5, 0.5];

        var geometry = PrepareGeometry(px, py, scale, position);

        context.DrawGeometry(brush, null, geometry);
    }

    //vykresluje šipku dolů
    public static void DrawArrowDown(DrawingContext context, double scale, Point position, IBrush brush)
    {
        double[] px = [0.4, 0.8, 0.6, 0.6, 0.2, 0.2, 0];
        double[] py = [1, 0.5, 0.5, 0, 0, 0.5, 0.5];

        var geometry = PrepareGeometry(px, py, scale, position);

        context.DrawGeometry(brush, null, geometry);
    }

    //vykresluje 1. typ lodě
    public static void DrawShip1(DrawingContext context, double scale, Point position, IBrush brush, double angle)
    {
        double[] px = [0, 0.5, 0, -0.5];
        double[] py = [0.5, -0.5, -0.25, -0.5];

        var geometry = PrepareGeometry(px, py, scale, position);

        geometry.Transform = new RotateTransform(angle, position.X, position.Y);

        context.DrawGeometry(brush, null, geometry);
    }
}