using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Threading;
using Microsoft.VisualBasic;

namespace SpaceTraffic;

public partial class MainView: UserControl
{
    private DateTime date = new(2026, 9, 21);
    private Data data = null!;
    private double scale;

    private int t = 0;

    public MainView()
    {
        InitializeComponent();

        var timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(1)
        };
        timer.Tick += (_, _) => Animate();
        timer.Start();
    }

    public void LoadData(string scenario)
    {
        if (scenario == "") return;

        Console.WriteLine("Starting scenario " + scenario);

        data = new Data("../data/" + scenario);
        try
        {
            data.ReadData();
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        scale = Math.Min(Bounds.Width / (data.GetMaxOrbitRadius() * 2), Bounds.Height / (data.GetMaxOrbitRadius() * 2));
        if (scale > 10000) return;

        context.FillRectangle(Brushes.Black, new Rect(Bounds.Size));

        DrawDate(context);

        DrawTrajectories(context);

        DrawAstroBodies(context);

        foreach (SpaceShip s in data.GetSpaceShips())
        {
            DrawShipTraveled(context, s);
        }

        DrawSpaceShips(context);

        foreach (AstroBody b in data.GetBodies())
        {
            DrawInfoWindowBodies(context, b, GetBodyColor(b.GetAType()));
        }

        foreach (SpaceShip s in data.GetSpaceShips())
        {
            DrawInfoWindowShips(context, s);
        }
    }

    public void Animate()
    {
        t = (t + 1) % 1000;

        if (t == 0)
        {
            date = date.AddDays(1);
        }

        foreach (AstroBody b in data.GetBodies())
        {
            b.AddAngle(b.GetAngularSpeed() / 1000);
            if (t == 0)
            {
                b.Produce();
            }
        }

        foreach (SpaceShip s in data.GetSpaceShips())
        {
            s.MoveShip(s.GetSpeed() / 1000);
            if (t == 0)
            {
                s.ShipAction();
            }
        }

        InvalidateVisual();
    }

    public string GetDateString()
    {
        return date.GetDateTimeFormats()[0];
    }

    public void DrawDate(DrawingContext context)
    {
        var dateText = new FormattedText(
            GetDateString(),
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            Typeface.Default,
            scale,
            Brushes.White
        );

        context.DrawText(dateText, new Point(0, 0));
    }

    private void DrawTrajectories(DrawingContext context)
    {
        var center = Bounds.Center;
        Pen dashed = new(new SolidColorBrush(Color.FromArgb(50, 200, 200, 200)), 2, DashStyle.Dash);

        foreach (AstroBody b in data.GetBodies())
        {
            if (b.GetParent() != null)
            {
                context.DrawEllipse(
                    null,
                    dashed,
                    new Rect(
                        (b.GetParent().pos.X - b.GetWholeOrbitRadius()) * scale + center.X,
                        (b.GetParent().pos.Y - b.GetWholeOrbitRadius()) * scale + center.Y,
                        b.GetWholeOrbitRadius() * 2 * scale,
                        b.GetWholeOrbitRadius() * 2 * scale
                    )
                );
            }
        }
    }

    private void DrawShipTraveled(DrawingContext context, SpaceShip s)
    {
        if (s.GetTraveled().Count == 0) return;

        var center = Bounds.Center;
        Pen pen = new(new SolidColorBrush(Color.FromArgb(100, 255, 0, 255)), 2);
        Pen dashed = new(new SolidColorBrush(Color.FromArgb(100, 255, 0, 255)), 2, DashStyle.Dash);

        List<Point> p = s.GetTraveled();

        var points = new Point[p.Count + 1];
        for (int i = 0; i < p.Count; i++)
        {
            points[i] = new Point(p[i].X * scale + center.X, p[i].Y * scale + center.Y);
        }
        points[p.Count] = new Point(s.pos.X * scale + center.X, s.pos.Y * scale + center.Y);

        var geometry = new StreamGeometry();
        using (var gctx = geometry.Open())
        {
            gctx.BeginFigure(points[0], true);
            for (int i = 1; i < points.Length; i++)
            {
                gctx.LineTo(points[i]);
            }
            gctx.EndFigure(false);
        }

        context.DrawGeometry(null, pen, geometry);

        context.DrawLine(
            dashed, 
            new Point(
                s.pos.X * scale + center.X, 
                s.pos.Y * scale + center.Y
            ),
            new Point(
                s.GetEnd().pos.X * scale + center.X, 
                s.GetEnd().pos.Y * scale + center.Y
            )
        );
    }

    public void DrawAstroBodies(DrawingContext context)
    {
        if (data.GetBodies() == null) return;

        var center = Bounds.Center;

        foreach (AstroBody b in data.GetBodies())
        {
            var brush = GetBodyColor(b.GetAType());

            if (b.GetParent() == null)
            {
                b.SetPosition(0, 0);
            }
            else
            {
                double a = b.GetAngle() / 180.0 * Math.PI;

                b.SetPosition(
                    b.GetParent().pos.X + b.GetWholeOrbitRadius() * Math.Cos(a),
                    b.GetParent().pos.Y + b.GetWholeOrbitRadius() * Math.Sin(a)
                );
            }

            double size = scale * b.GetSize();

            if (size < 1)
                size = 1;

            context.DrawEllipse(
                brush, 
                null, 
                new Rect(
                    b.pos.X * scale + center.X - size, 
                    b.pos.Y * scale + center.Y - size,
                    size * 2, 
                    size * 2
                )
            );
        }
    }

    public void DrawSpaceShips(DrawingContext context)
    {
        if (data.GetSpaceShips() == null) return;

        double shipSize = data.GetMinBodySize() / 1.5;

        var center = Bounds.Center;

        foreach (SpaceShip s in data.GetSpaceShips())
        {
            if (s.docked)
            {
                double a = s.GetAngle() / 180.0 * Math.PI;
                double orbitRadius = s.GetStart().GetSize() * 1.5;

                s.SetPosition(
                    s.GetStart().pos.X + orbitRadius * Math.Cos(a),
                    s.GetStart().pos.Y + orbitRadius * Math.Sin(a)
                );
            }

            context.DrawEllipse(
                Brushes.Magenta, 
                null, 
                new Rect(
                    (s.pos.X - shipSize) * scale + center.X,
                    (s.pos.Y - shipSize) * scale + center.Y,
                    shipSize * scale * 2,
                    shipSize * scale * 2
                )
            );
        }
    }

    private IBrush GetBodyColor(string type)
    {
        if (type.Equals("star")) return Brushes.Yellow;
        if (type.Equals("planet")) return Brushes.Blue;
        if (type.Equals("moon")) return Brushes.Gray;
        if (type.Equals("asteroid")) return Brushes.Green;

        return Brushes.Black;
    }

    private void DrawInfoWindowBodies(DrawingContext context, AstroBody b, IBrush brush)
    {
        var center = Bounds.Center;

        double maxWidth;

        double nameWidth = scale * 0.5;
        if (nameWidth < 7) nameWidth = 7;

        Point windowLD = new((b.pos.X + b.GetSize()) * scale + center.X, (b.pos.Y - b.GetSize()) * scale + center.Y);

        var name = PrepareName(b.GetName(), nameWidth, brush);
        maxWidth = name.Width;

        var whStr = PrepareWhStr(b.GetWarehouseStr(), nameWidth * 0.75);

        if (whStr.Width > maxWidth) maxWidth = whStr.Width;

        double height = name.Height + whStr.Height + (!b.WithoutProducts() ? maxWidth / 4 : 0);

        windowLD = TestWindowBounds(
                        windowLD, 
                        maxWidth, 
                        height
                    );

        height = windowLD.Y - height;

        if (!b.WithoutProducts())
            DrawWhBar(context, maxWidth, windowLD, b.GetWarehouseFraction());

        context.DrawText(whStr, new Point(windowLD.X + (maxWidth - whStr.Width) / 2, height + name.Height));

        context.DrawText(name, new Point(windowLD.X + (maxWidth - name.Width) / 2, height));

        double bodyEdge = Math.Sqrt(2) / 2 * b.GetSize() * scale;
        DrawInfoWindowOutline(
            context, 
            new Point(b.pos.X * scale + bodyEdge + center.X, b.pos.Y * scale - bodyEdge + center.Y),
            windowLD,
            new Point(windowLD.X, height),
            new Point(windowLD.X + maxWidth, windowLD.Y)
        );
    }

    private void DrawInfoWindowShips(DrawingContext context, SpaceShip s)
    {
        var center = Bounds.Center;

        double maxWidth;

        double nameWidth = scale * 0.5;
        if (nameWidth < 7) nameWidth = 7;

        Point windowLD = new((s.pos.X + 0.5) * scale + center.X, (s.pos.Y - 0.5) * scale + center.Y);

        var name = PrepareName(s.GetName(), nameWidth, Brushes.Magenta);
        maxWidth = name.Width;

        var whStr = PrepareWhStr(s.GetItemsStr(), nameWidth * 0.75);

        if (whStr.Width > maxWidth) maxWidth = whStr.Width;

        var dockedStr = new FormattedText(
                                s.GetDocedString(),
                                CultureInfo.CurrentCulture,
                                FlowDirection.LeftToRight,
                                Typeface.Default,
                                nameWidth * 0.75,
                                Brushes.White
                            );

        if (dockedStr.Width + dockedStr.Height > maxWidth) maxWidth = dockedStr.Width + dockedStr.Height;

        double height = name.Height + whStr.Height + maxWidth / 4 + dockedStr.Height;

        windowLD = TestWindowBounds(
                        windowLD, 
                        maxWidth, 
                        height
                    );

        height = windowLD.Y - height;

        DrawWhBar(context, maxWidth, windowLD, s.GetCapacityFraction());

        context.DrawText(whStr, new Point(windowLD.X + (maxWidth - whStr.Width) / 2, height + name.Height + dockedStr.Height));

        context.DrawText(dockedStr, new Point(windowLD.X, height + name.Height));

        if (s.docked)
        {
            if (s.loading)
                Shapes.DrawArrowUp(context, dockedStr.Height, new Point(windowLD.X + maxWidth - dockedStr.Height, height + name.Height), Brushes.Green);
            else Shapes.DrawArrowDown(context, dockedStr.Height, new Point(windowLD.X + maxWidth - dockedStr.Height, height + name.Height), Brushes.Red);
        }

        context.DrawText(name, new Point(windowLD.X + (maxWidth - name.Width) / 2, height));

        DrawInfoWindowOutline(
            context, 
            new Point(s.pos.X * scale + center.X, s.pos.Y * scale + center.Y),
            windowLD,
            new Point(windowLD.X, height),
            new Point(windowLD.X + maxWidth, windowLD.Y)
        );
    }

    private Point TestWindowBounds(Point wLD, double w, double h)
    {
        double rx = wLD.X;
        double ry = wLD.Y;

        if (wLD.X + w > Bounds.Width)
        {
            rx = Bounds.Width - w;
        }

        if (wLD.Y - h < 0)
        {
            ry = h;
        }

        return new Point(rx, ry);
    }

    private void DrawInfoWindowOutline(DrawingContext context, Point lineFrom, Point lineTo, Point windowFrom, Point windowTo)
    {
        Pen dashed = new(new SolidColorBrush(Color.FromArgb(200, 200, 200, 200)), 1, DashStyle.Dash);
        IBrush rectBrush = new SolidColorBrush(Color.FromArgb(69, 69, 69, 200));

        context.DrawLine(dashed, lineFrom, lineTo);
        context.DrawRectangle(rectBrush, dashed, new Rect(windowFrom, windowTo));
    }

    private FormattedText PrepareName(string name, double width, IBrush brush)
    {
        return new FormattedText(
            name,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            Typeface.Default,
            width,
            brush
        );
    }

    private FormattedText PrepareWhStr(string str, double width)
    {
        return new FormattedText(
            str,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            Typeface.Default,
            width,
            Brushes.White
        );
    }

    private double DrawWhBar(DrawingContext context, double width, Point windowLD, double fraction)
    {
        double height = width / 4;
        double outline = height / 8;

        Point rectStart = new(windowLD.X, windowLD.Y - height);
        Point rectEnd = new(windowLD.X + width, windowLD.Y);

        context.DrawRectangle(
            Brushes.Black, 
            new Pen(Brushes.White, outline), 
            new Rect(
                rectStart,
                rectEnd
            )
        );

        Point insideStart = new(rectStart.X + outline, rectStart.Y + outline);
        Point insideEnd = new(
            insideStart.X + (rectEnd.X - insideStart.X - outline) * fraction,
            rectEnd.Y - outline
        );

        IBrush color = Brushes.Red;
        if (fraction < 0.5)
            color = Brushes.Green;
        else if (fraction < 0.75)
            color = Brushes.Yellow;

        context.DrawRectangle(
            color,
            null,
            new Rect(
                insideStart,
                insideEnd
            )
        );

        return height;
    }
}