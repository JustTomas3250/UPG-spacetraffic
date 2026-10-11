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
    private Data data;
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

        var rect = new Rect(Bounds.Size);
        context.FillRectangle(Brushes.Black, rect);

        DrawDate(context);

        DrawAstroBodies(context);

        DrawSpaceShips(context);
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
            s.AddAngle(0.05);
        }

        InvalidateVisual();
    }

    public string GetDateString()
    {
        return date.GetDateTimeFormats()[0];
    }

    public double SizeToScreenSize(double fraction)
    {
        return Bounds.Size.Width > Bounds.Size.Height ? Bounds.Size.Height / fraction : Bounds.Size.Width / fraction;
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
                    b.GetParent().x + b.GetWholeOrbitRadius() * Math.Cos(a),
                    b.GetParent().y + b.GetWholeOrbitRadius() * Math.Sin(a)
                );
            }

            double size = scale * b.GetSize();

            if (size < 1)
                size = 1;

            context.DrawEllipse(
                brush, 
                null, 
                new Rect(
                    b.x * scale + center.X - size, 
                    b.y * scale + center.Y - size,
                    size * 2, 
                    size * 2
                )
            );

            DrawInfoWindowBodies(context, b, brush);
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

        double nameWidth = scale * b.GetSize();
        if (nameWidth < 7) nameWidth = 7;

        Point windowLD = new((b.x + b.GetSize() + 1) * scale + center.X, (b.y - b.GetSize() - 1) * scale + center.Y);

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
            new Point(b.x * scale + bodyEdge + center.X, b.y * scale - bodyEdge + center.Y),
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

    public void DrawSpaceShips(DrawingContext context)
    {
        if (data.GetSpaceShips() == null) return;

        double shipSize = data.GetMinBodySize() / 1.5;

        var center = Bounds.Center;

        foreach (SpaceShip s in data.GetSpaceShips())
        {
            if (s.Docked())
            {
                double a = s.GetAngle() / 180.0 * Math.PI;
                double orbitRadius = s.GetStart().GetSize() * 2;

                s.SetPosition(
                    s.GetStart().x + orbitRadius * Math.Cos(a),
                    s.GetStart().y + orbitRadius * Math.Sin(a)
                );
            }

            context.DrawEllipse(
                Brushes.Magenta, 
                null, 
                new Rect(
                    (s.x - shipSize) * scale + center.X,
                    (s.y - shipSize) * scale + center.Y,
                    shipSize * scale * 2,
                    shipSize * scale * 2
                )
            );
        }
    }
}