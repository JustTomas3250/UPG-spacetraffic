using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Threading;
using Microsoft.VisualBasic;

namespace SpaceTraffic;

public partial class MainView: UserControl
{
    private DateTime date = new(2026, 9, 21);   //datum od 21. 9. 2026
    private Data data = null!;  //data načtená ze scénáře (obsahuje všechny instance vesmírných těles, lodí a destinací)
    private double scale;   //násobič velikosti všech objektů
    private double textSize;    //základní velikost textu
    private int lastFrame;  //pomocná proměnná pro správné vykreslování animace
    private double lastSimulate;    //pomocná proměnná pro správné vykreslování siulace
    private string error;   //komentář možných errorů
    private Geometry[] timeBtns = new Geometry[5];  //pole 5 tlačítek pro změnu času
    private bool paused;    //zda je simulace pozastavena
    private double lastSimulateDelay;   //ukládá hodnotu, za jak dlouho se provede další simulační den (po zastavení a spuštění simulace)
    private double timeSpeed;   //rychlost simulace
    private readonly int frameRate; //počet ms po jaké době se zavolá funkce animace
    private ProdGraph? graph;   //instance třídy graf

    public MainView()
    {
        InitializeComponent();

        error = "";
        paused = false;
        timeSpeed = 1000;
        frameRate = 25;

        //časovač animace
        lastFrame = Environment.TickCount;
        lastSimulate = Environment.TickCount;
        var timerAnimate = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(frameRate)
        };
        timerAnimate.Tick += (_, _) => Animate();
        timerAnimate.Start();
    }

    //vytváří instanci Data, která zpracuje všechna data podle scénáře
    public void LoadData(string scenario)
    {
        Console.WriteLine("Starting scenario " + scenario);

        try
        {
            data = new Data("../data/" + scenario);
            data.ReadData();
        }
        catch (FileNotFoundException e)
        {
            error = "The scenario: '" + scenario + "' does not exist";
            Console.WriteLine(e);
        }
        catch (Exception e)
        {
            error = e.Message;
        }
    }

    //Vykreslování
    public override void Render(DrawingContext context)
    {
        base.Render(context);

        if (!error.Equals(""))
        {
            PrintError(context);
            return;
        }

        scale = Math.Min(Bounds.Width / (data.GetMaxOrbitRadius() * 2), Bounds.Height / (data.GetMaxOrbitRadius() * 2));

        textSize = Math.Min(Bounds.Width, Bounds.Height) / 50;
        if (textSize < 8) textSize = 8;
        if (textSize > 10000) return;

        context.FillRectangle(Brushes.Black, new Rect(Bounds.Size));

        DrawTime(context);

        DrawTrajectories(context);

        DrawAstroBodies(context);

        DrawSpaceShips(context);

        foreach (AstroBody b in data.GetBodies())
        {
            DrawInfoWindowBodies(context, b);
        }

        foreach (SpaceShip s in data.GetSpaceShips())
        {
            DrawInfoWindowShips(context, s);
        }

        DrawGraph(context);
    }

    //EventListener pro mačkání tlačítek
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        for (int i = 0; i < timeBtns.Length; i++)
        {
            if (timeBtns[i].FillContains(e.GetPosition(this)))
            {
                HandleTimeBtns(i);
                return;
            }
        }
        
        if (graph != null)
        {
            Geometry? g = graph.GetCloseBtn();
            if (g != null && g.FillContains(e.GetPosition(this)))
            {
                graph = null;
                return;
            }
        }

        foreach (AstroBody b in data.GetBodies())
        {
            if (b.GetGeometry().FillContains(e.GetPosition(this)))
            {
                HandleAstroBodyClick(b);
                return;
            }
        }


    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        Console.WriteLine(e.GetPosition(this));
    }

    //Akce po zmáčknutí tlačítek pro změnu času
    private void HandleTimeBtns(int i)
    {
        double step = Math.Sqrt(2);
        double nts;
        const double slowest = 70000;

        switch (i)
        {
            case 0: //nejpomalejší čas
                if (paused) break;

                nts = timeSpeed;
                while (true)
                {
                    if (nts > slowest)
                    {
                        timeSpeed = nts / step;
                        break;
                    }
                    nts *= step;
                }
                break;
            case 1: //zpomalit čas
                if (paused) break;

                nts = timeSpeed * step;
                if (nts < slowest)
                    timeSpeed = nts;
                break;
            case 2: //pozastavit čas
                paused = !paused;
                lastFrame = Environment.TickCount;
                double lsTemp = lastSimulate;
                lastSimulate = Environment.TickCount - lastSimulateDelay;
                lastSimulateDelay = Environment.TickCount - lsTemp;
                InvalidateVisual();
                break;
            case 3: //zrychlit čas
                if (paused) break;

                nts = timeSpeed / step;
                if (frameRate < nts)
                    timeSpeed = nts;
                break;
            case 4: //nejrychlejší čas
                if (paused) break;

                nts = timeSpeed;
                while (true)
                {
                    if (nts < frameRate)
                    {
                        timeSpeed = nts * step;
                        break;
                    }
                    nts /= step;
                }
                break;
        }
    }

    private void HandleAstroBodyClick(AstroBody b)
    {
        if (b.WithoutProducts()) return;

        graph = new ProdGraph(b, date);
    }

    //Vypíše error na obrazovku
    private void PrintError(DrawingContext context)
    {
        var err = new FormattedText(
            error,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            Typeface.Default,
            20,
            Brushes.Red
        );

        context.DrawText(err, new Point(Bounds.Center.X - err.Width / 2, Bounds.Center.Y - err.Height / 2));
    }

    //Každých 50 ms posune lodě a tělesa
    private void Animate()
    {
        if (paused) return;

        int tc = Environment.TickCount;
        double elapsed = (tc - lastFrame) / timeSpeed;
        lastFrame = tc;

        if (tc - lastSimulate >= timeSpeed)
        {
            lastSimulate += timeSpeed;
            Simulate();
        }

        foreach (AstroBody b in data.GetBodies())
        {
            b.AddAngle(b.GetAngularSpeed() * elapsed);
        }

        foreach (SpaceShip s in data.GetSpaceShips())
        {
            s.MoveShip(s.GetSpeed() * elapsed);
        }

        InvalidateVisual();
    }

    //každý simulační den aktualizuje lodě a tělesa
    private void Simulate()
    {
        if (paused) return;

        date = date.AddDays(1);

        foreach (AstroBody b in data.GetBodies())
        {
            b.Produce();
        }

        foreach (SpaceShip s in data.GetSpaceShips())
        {
            try
            {
                s.ShipAction();
            }
            catch (Exception e)
            {
                error = e.Message;
            }
        }

        graph?.AddWarehouse();
    }

    //vykresluje datum, rychlost simulace a tlačítka pro ovládání času
    private void DrawTime(DrawingContext context)
    {
        var dateText = new FormattedText(
            date.GetDateTimeFormats()[0],
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            Typeface.Default,
            textSize * 2,
            Brushes.White
        );

        string tst = Math.Round(timeSpeed / 1000, 2).ToString();
        string timeStr = "1 simulation day = " + tst + " second";
        if (timeSpeed >= 2000) timeStr += "s";
        if (paused)
            timeStr = "Paused";

        var timeText = new FormattedText(
            timeStr,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            Typeface.Default,
            textSize / 1.3,
            Brushes.White
        );

        Point endWindow = new(Math.Max(dateText.Width, timeText.Width) + 15, dateText.Height + 5 + timeText.Height);

        DrawInfoWindowOutline(context, new Point(5, 5), endWindow, 0);

        context.DrawText(dateText, new Point(10, 5));
        context.DrawText(timeText, new Point(10, dateText.Height));

        double btnHeight = dateText.Height + timeText.Height;
        double btnR = textSize;
        double space = dateText.Width / 5.0;

        timeBtns = new Geometry[5];

        for (int i = 0; i < timeBtns.Length; i++)
        {
            timeBtns[i] = new EllipseGeometry(new Rect(space * i + 5, btnHeight + btnR, btnR * 2, btnR * 2));
            //context.DrawGeometry(Brushes.Red, null, timeBtns[i]);
            Shapes.DrawTimeButtons(context, btnR * 2, new Point(space * i + 10 + btnR, btnHeight + btnR * 2), i, paused, Brushes.White, Brushes.Gray);
        }
    }

    //vykresluje trajektorie planet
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

    //vykresluje vesmírná tělesa
    private void DrawAstroBodies(DrawingContext context)
    {
        if (data.GetBodies() == null) return;

        var center = Bounds.Center;

        IBrush brush;

        foreach (AstroBody b in data.GetBodies())
        {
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

            if (b.GetAType().Equals("star"))
            {
                brush = new RadialGradientBrush()
                {
                    Center = new RelativePoint(b.pos.X * scale + Bounds.Center.X, b.pos.Y * scale + Bounds.Center.Y, RelativeUnit.Absolute),
                    RadiusX = new RelativeScalar(b.GetSize() * scale, RelativeUnit.Absolute),
                    RadiusY = new RelativeScalar(b.GetSize() * scale, RelativeUnit.Absolute),
                    GradientStops =
                    [
                        new GradientStop(Colors.White, 0),
                        new GradientStop(Colors.White, 0.5),
                        new GradientStop(Colors.Yellow, 1)
                    ]
                };

                var brushHalo = new RadialGradientBrush()
                {
                    Center = new RelativePoint(b.pos.X * scale + Bounds.Center.X, b.pos.Y * scale + Bounds.Center.Y, RelativeUnit.Absolute),
                    RadiusX = new RelativeScalar(b.GetSize() * scale * 2, RelativeUnit.Absolute),
                    RadiusY = new RelativeScalar(b.GetSize() * scale * 2, RelativeUnit.Absolute),
                    GradientStops =
                    [
                        new GradientStop(Colors.Yellow, 0.5),
                        new GradientStop(Color.FromArgb(0, 0, 0, 0), 1)
                    ]
                };

                context.DrawEllipse(
                    brushHalo,
                    null,
                    new Rect(
                            b.pos.X * scale + center.X - size * 2, 
                            b.pos.Y * scale + center.Y - size * 2,
                            size * 4, 
                            size * 4
                        )
                );
            }
            else
            {
                Vector v = -b.pos;
                v = v.Normalize();

                double offset = 0.25;
                Point c = new(
                    0.5 + v.X * offset,
                    0.5 + v.Y * offset
                );

                GradientStops gs = [];

                gs.Add(new(GetColorVariant(b.GetColor(), 50), 0));
                gs.Add(new(b.GetColor(), 0.4));
                gs.Add(new(GetColorVariant(b.GetColor(), -100), 1));

                brush = new RadialGradientBrush()
                {
                    Center = RelativePoint.Center,
                    RadiusX = new RelativeScalar(0.5, RelativeUnit.Relative),
                    RadiusY = new RelativeScalar(0.5, RelativeUnit.Relative),
                    GradientOrigin = new RelativePoint(c.X, c.Y, RelativeUnit.Relative),
                    GradientStops = gs
                };
            }

            b.SetGeometry(
                new EllipseGeometry(
                    new Rect(
                        b.pos.X * scale + center.X - size, 
                        b.pos.Y * scale + center.Y - size,
                        size * 2, 
                        size * 2
                    )
                )
            );

            context.DrawGeometry(brush,null, b.GetGeometry());
        }
    }

    //vykresluje vesmírné lodě
    private void DrawSpaceShips(DrawingContext context)
    {
        if (data.GetSpaceShips() == null) return;

        double shipSize = scale / 5;

        var center = Bounds.Center;

        foreach (SpaceShip s in data.GetSpaceShips())
        {
            if (s.docked)
            {
                double a = s.GetAngle() / 180.0 * Math.PI;
                double orbitRadius = s.GetOrbitRadius();

                s.SetPosition(
                    s.GetStart().pos.X + orbitRadius * Math.Cos(a),
                    s.GetStart().pos.Y + orbitRadius * Math.Sin(a)
                );
            }

            Shapes.DrawShip1(context, shipSize, s.pos * scale + center, Brushes.White, s.GetDirection());
        }
    }

    //vrací světlejší/tmavší barvy pro RadialGradient
    private Color GetColorVariant(Color c, int n)
    {
        byte r = (byte)(c.R + n);
        byte g = (byte)(c.G + n);
        byte b = (byte)(c.B + n);

        if (n < 0 && r > c.R) r = 0;
        if (n < 0 && g > c.G) g = 0;
        if (n < 0 && b > c.B) b = 0;

        if (n > 0 && r < c.R) r = 255;
        if (n > 0 && g < c.G) g = 255;
        if (n > 0 && b < c.B) b = 255;

        return Color.FromRgb(r, g, b);
    }

    //vykresluje info okna vesmírným tělesům
    private void DrawInfoWindowBodies(DrawingContext context, AstroBody b)
    {
        var center = Bounds.Center;

        double maxWidth;
        double margin = textSize / 5;

        var name = PrepareName(b.GetName(), textSize, Brushes.White);
        maxWidth = name.Width;

        var whStr = PrepareWhStr(b.GetWarehouseStr(), textSize * 0.75);

        if (whStr.Width > maxWidth) maxWidth = whStr.Width;

        double height = name.Height + whStr.Height;

        double barwidth = height / 5;

        double pointLenght = b.GetSize() / Math.Sqrt(2) + 0.5;
        Point windowLD = new((b.pos.X - pointLenght) * scale + center.X - maxWidth - barwidth, (b.pos.Y - pointLenght) * scale + center.Y);

        windowLD = TestWindowBounds(
                        windowLD, 
                        maxWidth, 
                        height
                    );

        if (!b.WithoutProducts())
            DrawWhBar(
                context,
                new Point(windowLD.X + maxWidth + margin * 2, windowLD.Y - height),
                new Point(windowLD.X + maxWidth + barwidth + margin * 2, windowLD.Y),
                b.GetWarehouseFraction()
            );

        double bodyEdge = Math.Sqrt(2) / 2 * b.GetSize() * scale;

        double barWidthForOutline = !b.WithoutProducts() ? barwidth : 0;
        DrawInfoWindowOutline(
            context, 
            new Point(b.pos.X * scale - bodyEdge + center.X, b.pos.Y * scale - bodyEdge + center.Y),
            new Point(windowLD.X + maxWidth + barwidth, windowLD.Y),
            new Point(windowLD.X, windowLD.Y - height),
            new Point(windowLD.X + maxWidth + barWidthForOutline + margin * 2, windowLD.Y),
            barWidthForOutline
        );

        context.DrawText(whStr, new Point(windowLD.X + margin, windowLD.Y - whStr.Height));

        context.DrawText(name, new Point(windowLD.X + margin, windowLD.Y - height));
    }

    //vykresluje info okna lodím
    private void DrawInfoWindowShips(DrawingContext context, SpaceShip s)
    {
        var center = Bounds.Center;

        double maxWidth;
        double margin = textSize / 5;

        Point windowLD = new((s.pos.X + 0.5) * scale + center.X, (s.pos.Y - 0.5) * scale + center.Y);

        var name = PrepareName(s.GetName(), textSize, Brushes.White);
        maxWidth = name.Width;

        var whStr = PrepareWhStr(s.GetItemsStr(), textSize * 0.75);

        if (whStr.Width > maxWidth) maxWidth = whStr.Width;

        var dockedStr = new FormattedText(
                                s.GetDocedString(),
                                CultureInfo.CurrentCulture,
                                FlowDirection.LeftToRight,
                                Typeface.Default,
                                textSize * 0.75,
                                Brushes.White
                            );

        if (s.docked && dockedStr.Width + dockedStr.Height > maxWidth)
            maxWidth = dockedStr.Width + dockedStr.Height;
        else if (dockedStr.Width > maxWidth)
            maxWidth = dockedStr.Width;
        
        double height = name.Height + whStr.Height + dockedStr.Height;

        windowLD = TestWindowBounds(
                        windowLD, 
                        maxWidth + height / 5, 
                        height
                    );

        double barwidth = height / 5;

        DrawWhBar(
            context,
            new Point(windowLD.X + maxWidth + margin * 2, windowLD.Y - height),
            new Point(windowLD.X + maxWidth + barwidth + margin * 2, windowLD.Y),
            s.GetCapacityFraction()
        );

        DrawInfoWindowOutline(
            context, 
            new Point(s.pos.X * scale + center.X, s.pos.Y * scale + center.Y),
            windowLD,
            new Point(windowLD.X, windowLD.Y - height),
            new Point(windowLD.X + maxWidth + barwidth + margin * 2, windowLD.Y),
            barwidth
        );

        context.DrawText(whStr, new Point(windowLD.X + margin, windowLD.Y - whStr.Height));

        context.DrawText(dockedStr, new Point(windowLD.X + margin, windowLD.Y - whStr.Height - dockedStr.Height));

        if (s.docked)
        {
            Point arrPos = new(windowLD.X + dockedStr.Width + margin, windowLD.Y - whStr.Height - dockedStr.Height);
            if (s.loading)
                Shapes.DrawArrowUp(context, dockedStr.Height, arrPos, Brushes.Green);
            else Shapes.DrawArrowDown(context, dockedStr.Height, arrPos, Brushes.Red);
        }
        
        context.DrawText(name, new Point(windowLD.X + margin, windowLD.Y - height));
    }

    //pokud je info okno mimo okno aplikace, posune ho aby bylo vidět
    private Point TestWindowBounds(Point wLD, double w, double h)
    {
        double rx = wLD.X;
        double ry = wLD.Y;

        if (wLD.X + w > Bounds.Width)
        {
            rx = Bounds.Width - w;
        }
        else if (wLD.X < 0)
        {
            rx = 0;
        }

        if (wLD.Y - h < 0)
        {
            ry = h;
        }

        return new Point(rx, ry);
    }

    //vykreslí pozadí, ohraničení info okna a čáru z objektu
    private void DrawInfoWindowOutline(DrawingContext context, Point windowFrom, Point windowTo, double barwidth)
    {
        Pen pen = new(Brushes.White, 2);
        IBrush rectBrush = new SolidColorBrush(Color.FromArgb(69, 69, 69, 200));

        double rad = textSize / 5;

        context.FillRectangle(rectBrush, new Rect(windowFrom, new Point(windowTo.X - barwidth, windowTo.Y)));

        var rect = new RectangleGeometry(new Rect(windowFrom, windowTo), rad, rad);

        context.DrawGeometry(null, pen, rect);
    }

    //vykreslí čáru z objektu k oknu a zavolá metodu pro vykreslení okna
    private void DrawInfoWindowOutline(DrawingContext context, Point lineFrom, Point lineTo, Point windowFrom, Point windowTo, double barwidth)
    {
        Pen dashed = new(Brushes.White, 1, DashStyle.Dash);
        
        context.DrawLine(dashed, lineFrom, lineTo);

        DrawInfoWindowOutline(context, windowFrom, windowTo, barwidth);
    }

    //připraví jméno objektu pro vykreslení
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

    //připraví zlomek počtu jednotek pro vykreslení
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

    //vykresluje teploměr počtu jednotek
    private void DrawWhBar(DrawingContext context, Point barFrom, Point barTo, double fraction)
    {
        Pen pen = new(Brushes.White, 2);

        Point barInsideFrom = new(
            barFrom.X,
            barTo.Y - (barTo.Y - barFrom.Y) * fraction
        );

        var rect = new RectangleGeometry(new Rect(barInsideFrom, barTo));

        var barBrush = new LinearGradientBrush()
        {
            StartPoint = new RelativePoint(0, barTo.Y, RelativeUnit.Absolute),
            EndPoint = new RelativePoint(0, barFrom.Y, RelativeUnit.Absolute),
            GradientStops =
            [
                new GradientStop(Colors.Green, 0),
                new GradientStop(Colors.Green, 0.4),
                new GradientStop(Colors.Yellow, 0.7),
                new GradientStop(Colors.Red, 1)
            ]
        };

        context.DrawGeometry(barBrush, null, rect);

        context.DrawLine(
            pen,
            barFrom,
            new Point(barFrom.X, barTo.Y)
        );
    }

    //vykresluje okno grafu
    private void DrawGraph(DrawingContext context)
    {
        if (graph == null) return;

        double width = textSize * 18;
        Point topLeft = new(Bounds.Width - width - 5, 5);

        var name = new FormattedText(
            graph.GetBodyName(),
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            Typeface.Default,
            textSize,
            Brushes.White
        );

        DrawInfoWindowOutline(context, topLeft, new Point(topLeft.X + width, topLeft.Y + name.Height + width), 0);

        context.DrawText(name, new Point(topLeft.X + (width - name.Width) / 2, topLeft.Y + name.Height / 2));

        double closeSize = textSize * 2;

        Shapes.DrawCross(
            context,
            closeSize, 
            new Point(
                topLeft.X + closeSize / 2, 
                topLeft.Y + closeSize / 2
            ),
            Brushes.White
        );
            
        graph.SetCloseBtn(new EllipseGeometry(new Rect(topLeft, new Point(topLeft.X + closeSize, topLeft.Y + closeSize))));

        double padding = textSize;
        DrawGraphBase(context, width - padding, new Point(topLeft.X + padding / 2, topLeft.Y + name.Height * 2));
    }

    //vykresluje graf
    private void DrawGraphBase(DrawingContext context, double width, Point position)
    {
        var penPivot = new Pen(Brushes.White, 2);

        double height = 0.75 * width;

        context.DrawRectangle(penPivot, new Rect(position, new Point(position.X + width, position.Y + height)));
    }
}