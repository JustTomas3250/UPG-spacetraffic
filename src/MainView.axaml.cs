using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Avalonia;
using LiveChartsCore.SkiaSharpView.VisualElements;

namespace SpaceTraffic;

public partial class MainView: UserControl
{
    private Data data = null!;  //data načtená ze scénáře (obsahuje všechny instance vesmírných těles, lodí a destinací)
    private string error;   //komentář možných errorů
    private bool paused;    //zda je simulace pozastavena
    private double shipSize;    //velikost lodě
    private ObjectWindow? selectedObject;   //instance na ObjectWindow pro vybrání objekt (loď nebo těleso)
    private DateTime date = new(2026, 9, 21);   //datum od 21. 9. 2026

    private int lastFrame;  //pomocná proměnná pro správné vykreslování animace
    private double lastSimulate;    //pomocná proměnná pro správné vykreslování siulace
    private double lastSimulateDelay;   //ukládá hodnotu, za jak dlouho se provede další simulační den (po zastavení a spuštění simulace)
    private double timeSpeed;   //rychlost simulace
    private readonly int frameRate; //počet ms po jaké době se zavolá funkce animace

    private Geometry[] timeBtns = new Geometry[5];  //pole 5 tlačítek pro změnu času
    private Geometry[] scaleBtns = new Geometry[2]; //tlačítka pro škálování mapy

    private double scale;   //násobič velikosti všech objektů
    private double textSize;    //základní velikost textu    
    private Point offset;   //posunutí celé mapy oproti středu
    private Point draggedFrom;  //pozice kurzoru odkud se posouvá
    private bool isDragging;    //true, pokud je myš stisknuta
    private double initialScale;    //původní zvětšení
    private double userScale;   //zvětšení podle uživatele (základní 1)
    private Point center;   //součet offsetu a Bounds.Center
    private bool isFollowing;   //true, pokud uživatel pronásleduje objekt
    private bool clearMode; //toggle pro přehledné zobrazení bez všech informačních oken (zbyde jen okno právě zakliklého objektu a datum)
    private CartesianChart? chart;  //odkaz na graf
    private double objectWindowTextsHeight; //výška všech textů v postranním informačním okně (pro správnou pozici grafu)
    private HeatMap? heatMap;   //odkaz na třídu kontrolující heat mapu
    private static readonly Cursor handCursor = new(StandardCursorType.Hand);
    private static readonly Cursor arrowCursor = new(StandardCursorType.Arrow);


    public MainView()
    {
        InitializeComponent();

        error = "";
        paused = false;
        timeSpeed = 1000;
        frameRate = 25;
        offset = new(0, 0);
        isDragging = false;
        userScale = 1;
        isFollowing = false;
        clearMode = false;
        objectWindowTextsHeight = 0;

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
            //Run.sh spouští z kořene projektu (data/), VS Code ze složky src (../data/)
            string path = File.Exists("data/" + scenario) ? "data/" + scenario : "../data/" + scenario;
            data = new Data(path);
            data.ReadData();
            heatMap = new(data);
            data.SetShipsVisual();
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

    public void LoadChart(CartesianChart chart)
    {
        this.chart = chart;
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

        initialScale = Math.Min(Bounds.Width / (data.GetMaxOrbitRadius() * 2), Bounds.Height / (data.GetMaxOrbitRadius() * 2));

        scale = initialScale * userScale;

        textSize = Math.Min(Bounds.Width, Bounds.Height) / 50;
        if (textSize < 8) textSize = 8;
        if (textSize > 10000) return;

        center = Bounds.Center + offset;

        shipSize = scale / 10;

        context.FillRectangle(Brushes.Black, new Rect(Bounds.Size));

        heatMap?.DrawHeatmap(context, center, scale);

        DrawTrajectories(context);

        DrawAstroBodies(context);

        DrawShipTrajectory(context);

        DrawSpaceShips(context);

        foreach (AstroBody b in data.GetBodies())
        {
            DrawInfoWindowBodies(context, b);
        }

        foreach (SpaceShip s in data.GetSpaceShips())
        {
            DrawInfoWindowShips(context, s);
        }

        DrawSelectedInfo(context);

        DrawLeftWindow(context);
    }

    private Action? ButtonActions(Point pos)
    {
        for (int i = 0; i < timeBtns.Length; i++)
        {
            if (timeBtns[i].FillContains(pos))
            {
                return () => HandleTimeBtns(i);
            }
        }

        for (int i = 0; i < scaleBtns.Length; i++)
        {
            if (scaleBtns[i].FillContains(pos))
            {
                return () => ChangeUserScale(1.1 - (i / 5.0));
            }
        }
        
        if (selectedObject != null)
        {
            Geometry? gs = selectedObject.GetCloseBtn();
            if (gs != null && gs.FillContains(pos))
            {
                return () => selectedObject = null;
            }

            Geometry? gf = selectedObject.GetFollowBtn();
            if (gf != null && gf.FillContains(pos))
            {
                return () => isFollowing = !isFollowing;
            }

            Geometry? gg = selectedObject.GetGraphButton();
            if (gg != null && gg.FillContains(pos))
            {
                return () =>
                {
                    selectedObject.showRelativeGraph = !selectedObject.showRelativeGraph;
                    PrepareChart();
                };
            }

            for (int i = 0; i < selectedObject.paramsBtns.Count; i++)
            {
                if (selectedObject.paramsBtns[i][0].FillContains(pos))
                {
                    return () => selectedObject.ChangeParam(i, 1);
                }
                if (selectedObject.paramsBtns[i][1].FillContains(pos))
                {
                    return () => selectedObject.ChangeParam(i, -1);
                }
            }
        }

        foreach (SpaceShip s in data.GetSpaceShips())
        {
            if (s.GetGeometry().FillContains(pos))
            {
                if (selectedObject != null && selectedObject.HasSpaceShip() && selectedObject.GetSpaceShip() == s)
                    break;

                return () =>
                {
                    selectedObject = new(s, date);
                    PrepareChart();
                    isFollowing = true;
                };
            }
        }

        foreach (AstroBody b in data.GetBodies())
        {
            if (b.GetGeometry().FillContains(pos))
            {
                if (b.WithoutProducts() || selectedObject != null && selectedObject.HasAstroBody() && selectedObject.GetAstroBody() == b)
                    break;
                
                return () =>
                {
                    selectedObject = new(b, date);
                    PrepareChart();
                    isFollowing = true;
                };
            }
        }

        return null;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        Point pos = e.GetPosition(this);
        var point = e.GetCurrentPoint(this);

        if (point.Properties.IsLeftButtonPressed)
        {
            var action = ButtonActions(pos);
            if (action != null)
            {
                action();
                return;
            }
        }

        if (point.Properties.IsRightButtonPressed)
        {
            isFollowing = false;
            draggedFrom = e.GetPosition(this);
            isDragging = true;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        if (isDragging)
        {
            double w = (scale * data.GetMaxOrbitRadius() * 2 + Bounds.Width) / 2;
            double h = (scale * data.GetMaxOrbitRadius() * 2 + Bounds.Height) / 2;

            if (offset.X > w)
                offset = new(w, offset.Y);
            else if (offset.X < -w)
                offset = new(-w, offset.Y);
            else if (offset.Y > h)
                offset = new(offset.X, h);
            else if (offset.Y < -h)
                offset = new(offset.X, -h);

            offset += e.GetPosition(this) - draggedFrom;
            draggedFrom = e.GetPosition(this);
            return;
        }

        Cursor = ButtonActions(e.GetPosition(this)) != null ? handCursor : arrowCursor;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        isDragging = false;
    }

    public void KeyPressed(KeyEventArgs e)
    {
        if (e.KeySymbol == null) return;

        if (e.KeySymbol.Equals("+"))    //zvětšení mapy
        {
            ChangeUserScale(1.1);
        }
        else if (e.KeySymbol.Equals("-"))   //zmenšení mapy
        {
            ChangeUserScale(0.9);
        }
        else if (e.Key == Key.R)    //reset zvětšení a polohy
        {
            userScale = 1;
            offset = new(0, 0);
            isFollowing = false;
        }
        else if (e.Key == Key.C)    //toggle módu bez popisků
        {
            clearMode = !clearMode;
        }
        else if (e.Key == Key.F)    //začne pronásledovat zvolený objekt
        {
            isFollowing = true;
        }
        else if (e.Key == Key.Space)    //zastaví čas
        {
            HandleTimeBtns(2);
        }
        else if (e.Key == Key.M)    //zobrazí mapu
        {
            heatMap?.show = !heatMap.show;
        }
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);

        ChangeUserScale(e.Delta.Y / 4 + 1);
    }

    //mění zvětšení aplikace a posouvá offset, aby se nezvětšovalo podle středu
    private void ChangeUserScale(double val)
    {
        double oldUserScale = userScale;
        userScale *= val;

        if (userScale > 25)
        {
            userScale = 25;
        }
        if (userScale < 0.1)
        {
            userScale = 0.1;
        }

        offset *= userScale / oldUserScale;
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

    //Vypíše error na obrazovku
    private void PrintError(DrawingContext context)
    {
        var err = NewText(error, 20, Brushes.Red);

        context.DrawText(err, new Point(Bounds.Center.X - err.Width / 2, Bounds.Center.Y - err.Height / 2));
    }

    //Každých 50 ms posune lodě a tělesa
    private void Animate()
    {
        if (selectedObject != null && isFollowing)
        {
            offset = -selectedObject.GetPosition() * initialScale * userScale;
        }

        ShowChart();

        if (paused) {
            InvalidateVisual();
            return;
        }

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

        heatMap?.Update();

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

        selectedObject?.AddItemsToGraph();
    }

    //vykresluje datum, rychlost simulace a tlačítka pro ovládání času
    private void DrawLeftWindow(DrawingContext context)
    {
        var dateText = NewText(date.GetDateTimeFormats()[0], textSize * 2);

        string tst = Math.Round(timeSpeed / 1000, 2).ToString();
        string timeStr = "1 simulation day = " + tst + " second";
        if (timeSpeed >= 2000) timeStr += "s";
        if (paused)
            timeStr = "Paused";

        var timeText = NewText(timeStr, textSize / 1.3);

        var scaleTitle = NewText("Scaling:", textSize);

        var hmTitle = NewText("Heat map legend:", textSize);

        var hmDesc = NewText("Relative ship traffic density", textSize / 1.5);

        FormattedText[] hmX = [
            NewText("low", textSize / 2),
            NewText("medium", textSize / 2),
            NewText("high", textSize / 2)
        ];

        double btnR = textSize;
        double space = dateText.Width / 5.0;

        double hmHeigth = textSize;

        Point infoWindowRD = new(
            Math.Max(dateText.Width, timeText.Width) + 15,
            dateText.Height + 10 + timeText.Height + btnR * 4 + scaleTitle.Height + hmTitle.Height + hmDesc.Height  + hmHeigth + hmX[0].Height
        );

        if (clearMode)
            infoWindowRD = new(dateText.Width + 15, dateText.Height + 5);

        DrawInfoWindowOutline(context, new(5, 5), infoWindowRD, 0);

        double height = 5;

        context.DrawText(dateText, new Point(10, height));

        height += dateText.Height;

        if (clearMode) return;

        context.DrawText(timeText, new Point(10, height));

        height += timeText.Height;

        timeBtns = new Geometry[5];

        for (int i = 0; i < timeBtns.Length; i++)
        {
            timeBtns[i] = new EllipseGeometry(new Rect(space * i + 10, height, btnR * 2, btnR * 2));
            //context.DrawGeometry(Brushes.Red, null, timeBtns[i]);
            Shapes.DrawTimeButtons(context, btnR * 2, new Point(space * i + 10 + btnR, height + btnR), i, paused, Brushes.White, Brushes.Gray);
        }
        height += 2 * btnR;

        context.DrawText(scaleTitle, new(10, height));
        height += scaleTitle.Height;

        scaleBtns[0] = new EllipseGeometry(new Rect(10, height, 2 * btnR, 2 * btnR));
        //context.DrawGeometry(Brushes.Red, null, scaleBtns[0]);
        Shapes.DrawPlus(context, btnR * 2, new(btnR + 10, height + btnR), Brushes.White);

        scaleBtns[1] = new EllipseGeometry(new Rect(10 + space, height, 2 * btnR, 2 * btnR));
        //context.DrawGeometry(Brushes.Red, null, scaleBtns[1]);
        Shapes.DrawMinus(context, btnR * 2, new(btnR + 10 + space, height + btnR), Brushes.White);

        height += 2 * btnR;

        context.DrawText(hmTitle, new(10, height));
        height += hmTitle.Height;

        context.DrawText(hmDesc, new(10, height));
        height += hmDesc.Height;

        context.DrawText(hmX[0], new(10, height));
        context.DrawText(hmX[1], new((infoWindowRD.X - 5 - hmX[1].Width) / 2.0, height));
        context.DrawText(hmX[2], new(infoWindowRD.X - hmX[2].Width, height - 5));
        height += hmX[0].Height;

        var hmBrush = new LinearGradientBrush()
        {
            StartPoint = new RelativePoint(5, 0, RelativeUnit.Absolute),
            EndPoint = new RelativePoint(infoWindowRD.X, 0, RelativeUnit.Absolute),
            GradientStops =
            [
                new GradientStop(Color.FromRgb(  0,   0,   0),     0),
                new GradientStop(Color.FromRgb(  0,   0, 255), 1/6.0),
                new GradientStop(Color.FromRgb(  0, 255, 255), 2/6.0),
                new GradientStop(Color.FromRgb(  0, 255,   0), 3/6.0),
                new GradientStop(Color.FromRgb(255, 255,   0), 4/6.0),
                new GradientStop(Color.FromRgb(255,   0,   0), 5/6.0),
                new GradientStop(Color.FromRgb(128,   0,   0),     1)
            ]
        };

        context.FillRectangle(hmBrush, new Rect(6, height, infoWindowRD.X - 7, hmHeigth));
    }

    //vykresluje trajektorie planet
    private void DrawTrajectories(DrawingContext context)
    {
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

            if (size < 2)
                size = 2;

            if (b.GetAType().Equals("star"))
            {
                brush = new RadialGradientBrush()
                {
                    Center = new RelativePoint(b.pos.X * scale + center.X, b.pos.Y * scale + center.Y, RelativeUnit.Absolute),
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
                    Center = new RelativePoint(b.pos.X * scale + center.X, b.pos.Y * scale + center.Y, RelativeUnit.Absolute),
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

    //vykreslení trajektorie lodi (pokud je vybrána)
    private void DrawShipTrajectory(DrawingContext context)
    {
        if (selectedObject == null || !selectedObject.HasSpaceShip() || selectedObject.GetSpaceShip().docked) return;

        IBrush c = new SolidColorBrush(new Color(170, 255, 0, 0));

        var s = selectedObject.GetSpaceShip();

        context.DrawLine(
            new Pen(c, 2, DashStyle.Dash),
            s.pos * scale + center,
            s.GetEnd().pos * scale + center
        );

        List<Point> r = s.GetRoute();
        r.Add(s.pos);

        for (int i = 0; i < r.Count - 1; i++)
        {
            context.DrawLine(new Pen(c, 2), r[i] * scale + center, r[i + 1] * scale + center);
        }
    }

    //vykresluje vesmírné lodě
    private void DrawSpaceShips(DrawingContext context)
    {
        if (data.GetSpaceShips() == null) return;

        if (shipSize < 2)
            shipSize = 2;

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

            var shipCenter = s.pos * scale + center;
            double circleSize = shipSize * Math.Sqrt(2);

            s.SetGeometry(new EllipseGeometry(new Rect(shipCenter.X - circleSize / 2.0, shipCenter.Y - circleSize / 2.0, circleSize, circleSize)));
            //context.DrawGeometry(Brushes.Red, null, s.GetGeometry());
            Shapes.DrawShip(context, shipSize, shipCenter, s.GetDirection(), s.GetShipType());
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
        if (clearMode && !(selectedObject != null && selectedObject.HasAstroBody() && selectedObject.GetAstroBody() == b)) return;

        double maxWidth;
        double margin = textSize / 5;

        var name = NewText(b.GetName(), textSize);
        maxWidth = name.Width;

        var whStr = NewText(b.GetWarehouseStr(), textSize * 0.75);

        if (whStr.Width > maxWidth) maxWidth = whStr.Width;

        double height = name.Height + whStr.Height;

        double barwidth = height / 5;

        double pointLenght = b.GetSize() / Math.Sqrt(2);
        double lineSIze = textSize;
        Point windowLD = new((b.pos.X - pointLenght) * scale + center.X - maxWidth - barwidth - lineSIze, (b.pos.Y - pointLenght) * scale + center.Y - lineSIze);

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
        if (clearMode && !(selectedObject != null && selectedObject.HasSpaceShip() && selectedObject.GetSpaceShip() == s)) return;

        double maxWidth;
        double margin = textSize / 5;

        double pointLenght = shipSize / Math.Sqrt(2);
        double lineSIze = textSize;
        Point windowLD = new(s.pos.X * scale + center.X + lineSIze + pointLenght, s.pos.Y * scale + center.Y - lineSIze - pointLenght);

        var name = NewText(s.GetName(), textSize);
        maxWidth = name.Width;

        var whStr = NewText(s.GetItemsStr(), textSize * 0.75);

        if (whStr.Width > maxWidth) maxWidth = whStr.Width;

        var dockedStr = NewText(s.GetDocedString(), textSize * 0.75);

        if (s.docked && dockedStr.Width + dockedStr.Height > maxWidth)
            maxWidth = dockedStr.Width + dockedStr.Height;
        else if (dockedStr.Width > maxWidth)
            maxWidth = dockedStr.Width;
        
        double height = name.Height + whStr.Height + dockedStr.Height;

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

    //vykreslí pozadí, ohraničení info okna a čáru z objektu
    private void DrawInfoWindowOutline(DrawingContext context, Point windowFrom, Point windowTo, double barwidth)
    {
        Pen pen = new(Brushes.White, 2);
        IBrush rectBrush = new SolidColorBrush(Color.FromArgb(120, 13, 95, 170));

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

    //vykresluje info vybraného objektu
    private void DrawSelectedInfo(DrawingContext context)
    {
        if (selectedObject == null || clearMode) return;

        double width = textSize * 22;
        Point topLeft = new(Bounds.Width - width - 5, 5);

        //vytvoření textů

        var name = NewText(selectedObject.GetName(), textSize * 1.5);

        List<FormattedText> infos = [];
        List<FormattedText> paramTexts = [];

        infos.Add(NewText("Following:", textSize));
        infos.Add(NewText("", textSize));

        if (selectedObject.HasSpaceShip())
        {
            SpaceShip s = selectedObject.GetSpaceShip();

            if (!s.docked)
            {
                infos.Add(NewText("Destination: " + s.GetEnd().GetName(), textSize));
                infos.Add(NewText("Departure: " + date.AddDays(-s.GetDepartureDays()).GetDateTimeFormats()[0], textSize));
                infos.Add(NewText("Arrival: " + date.AddDays(s.GetArrivalDays()).GetDateTimeFormats()[0], textSize));
            }
            else
            {
                infos.Add(NewText(s.loading ? "Loading" : "Unloading", textSize));
                infos.Add(NewText("On planet: " + s.GetStart().GetName(), textSize));
                infos.Add(NewText("", textSize));
            }

            paramTexts.Add(NewText("Speed: " + Math.Round(s.GetSpeed(), 2), textSize));
            paramTexts.Add(NewText("Capacity: " + s.GetCapacity(), textSize));
            paramTexts.Add(NewText("Transfer speed: " + s.GetTransferSpeed(), textSize));
            paramTexts.Add(NewText("Strategy: " + s.GetStrategy(), textSize));
            if (s.GetStrategy().Equals("MAX_LOADTIME"))
                paramTexts.Add(NewText("Max load days: " + s.GetsMaxLoadTimeString(), textSize));
        }
        else
        {
            AstroBody b = selectedObject.GetAstroBody();

            infos.Add(NewText("Type: " + b.GetAType(), textSize));
            infos.Add(NewText("Total recieved items: " + b.GetRecievedItems(), textSize));
            infos.Add(NewText("Total produced items: " + b.GetProducedItems(), textSize));

            paramTexts.Add(NewText("Warehouse size: " + b.GetWarehouseMax(), textSize));
            paramTexts.Add(NewText("Min. prod. per day: " + b.GetProdMin(), textSize));
            paramTexts.Add(NewText("Max. prod. per day: " + b.GetProdMax(), textSize));
        }

        //nakreslení pozadí + zavírání

        DrawInfoWindowOutline(
            context, 
            topLeft, 
            new Point(
                topLeft.X + width, 
                topLeft.Y + name.Height * 3 + (paramTexts.Count + infos.Count + 3) * infos[0].Height + width
            ), 
            0
        );

        double closeSize = textSize * 2;

        Shapes.DrawCross(context, closeSize, new Point(topLeft.X + closeSize / 2, topLeft.Y + closeSize / 2),Brushes.White);
            
        selectedObject.SetCloseBtn(new EllipseGeometry(new Rect(topLeft, new Point(topLeft.X + closeSize, topLeft.Y + closeSize))));

        //vykreslení textů

        context.DrawText(name, new Point(topLeft.X + (width - name.Width) / 2, topLeft.Y));

        double currentHeight = topLeft.Y + name.Height;
        double infoTextHeight = infos[0].Height;
        double padding = 10;

        foreach (FormattedText ft in infos)
        {
            context.DrawText(ft, new Point(topLeft.X + padding, currentHeight));
            currentHeight += infoTextHeight;
        }

        Point tempPoint = new(topLeft.X + padding + infos[0].Width + 10, topLeft.Y + name.Height);
        Geometry followBtn = new RectangleGeometry(new Rect(tempPoint.X, tempPoint.Y, infoTextHeight, infoTextHeight));
        selectedObject.SetFollowBtn(followBtn);
        context.DrawGeometry(null, new Pen(Brushes.White, 2), followBtn);

        if (isFollowing)
            Shapes.DrawCheck(context, infoTextHeight, new(tempPoint.X + infoTextHeight / 2, tempPoint.Y + infoTextHeight / 2), Brushes.White);

        currentHeight += infoTextHeight;

        var paramsTitle = NewText("Parameters", textSize * 1.5);
        context.DrawText(paramsTitle, new Point(topLeft.X + (width - paramsTitle.Width) / 2, currentHeight));
        currentHeight += paramsTitle.Height;

        for (int i = 0; i < paramTexts.Count; i++)
        {
            context.DrawText(paramTexts[i], new Point(topLeft.X + padding, currentHeight));
            
            if (i == 3 && selectedObject.HasSpaceShip()) //strategy
                DrawRange(context, new(topLeft.X + width - 10, currentHeight + infoTextHeight / 2), infoTextHeight, i, true);
            else
                DrawRange(context, new(topLeft.X + width - 10, currentHeight + infoTextHeight / 2), infoTextHeight, i, false);

            currentHeight += infoTextHeight;
        }

        var graphName = NewText("Graph of units over time", textSize * 1.5);
        context.DrawText(graphName, new Point(topLeft.X + (width - graphName.Width) / 2, currentHeight + graphName.Height / 2));
        currentHeight += graphName.Height;

        if (selectedObject.HasSpaceShip())
        {
            currentHeight += infoTextHeight;

            var changeG = NewText("Relative graph:", textSize);
            context.DrawText(changeG, new Point(topLeft.X + padding, currentHeight));

            tempPoint = new(topLeft.X + padding + changeG.Width + 10, currentHeight);
            Geometry GraphButton = new RectangleGeometry(
                new Rect(tempPoint.X, tempPoint.Y, infoTextHeight, infoTextHeight)
            );
            selectedObject.SetGraphButton(GraphButton);
            context.DrawGeometry(null, new Pen(Brushes.White, 2), GraphButton);

            if (selectedObject.showRelativeGraph)
                Shapes.DrawCheck(context, infoTextHeight, new(tempPoint.X + infoTextHeight / 2, tempPoint.Y + infoTextHeight / 2), Brushes.White);

            currentHeight += infoTextHeight;
        }

        objectWindowTextsHeight = currentHeight;
    }

    //vykresluje tlačítka pro změnu parametrů
    private void DrawRange(DrawingContext context, Point posEnd, double height, int index, bool arrows)
    {
        if (selectedObject == null) return;

        if (selectedObject.paramsBtns.Count < (index + 1))
        {
            var plusG = new EllipseGeometry(new(posEnd.X - height * 2, posEnd.Y - height / 2, height, height));
            var minusG = new EllipseGeometry(new(posEnd.X - height, posEnd.Y - height / 2, height, height));

            selectedObject.paramsBtns.Add([plusG, minusG]);
        }
        
        //context.DrawGeometry(Brushes.Red, null, selectedObject.paramsBtns[index][0]);
        //context.DrawGeometry(Brushes.Red, null, selectedObject.paramsBtns[index][1]);

        if (arrows)
        {
            Shapes.DrawArrowLeft(context, height, new(posEnd.X - height * 3 / 2.0, posEnd.Y), Brushes.White);
            Shapes.DrawArrowRight(context, height, new(posEnd.X - height / 2, posEnd.Y), Brushes.White);
        }
        else
        {
            Shapes.DrawPlus(context, height, new(posEnd.X - height * 3 / 2.0, posEnd.Y), Brushes.White);
            Shapes.DrawMinus(context, height, new(posEnd.X - height / 2, posEnd.Y), Brushes.White);
        }
    }

    //volá NewText s defaultní bílou barvou
    private FormattedText NewText(string text, double size)
    {
        return NewText(text, size, Brushes.White);    
    }

    //zpřehlednění celého kódu, aby se všude neopakovaly několik stejných řádků
    private FormattedText NewText(string text, double size, IBrush brush)
    {
        return new(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            Typeface.Default,
            size,
            brush
        );
    }

    //připraví graf pro správné zobrazení
    private void PrepareChart()
    {
        var currentChart = chart;
        var currentObject = selectedObject;
        if (currentChart == null || currentObject == null) return;

        var series = new List<ISeries>();

        if (currentObject.HasAstroBody())
        {
            series.Add(
                new LineSeries<int>()
                {
                    Name = "units",
                    Values = currentObject.GetItemsCount(),
                    GeometrySize = 0,
                    LineSmoothness = 0
                }
            );
        }
        else
        {
            string[] names = ["On route", "Loading", "Unloading"];
            for (int i = 0; i < 3; i++)
            {
                series.Add(
                    new LineSeries<int?>()
                    {
                        Name = names[i],
                        Values = currentObject.GetItemsShip(i),
                        GeometrySize = 0,
                        LineSmoothness = 0,
                        YToolTipLabelFormatter = currentObject.showRelativeGraph ? (x) => $"{x.Coordinate.PrimaryValue:#}%" : null,
                    }
                );
            }
        }

        currentChart.Series = series;

        currentChart.XAxes =
        [
            new Axis()
            {
                Name = "Date",
                NameTextSize = textSize * 0.8,
                TextSize = textSize * 0.8,
                Labels = currentObject.GetDateTimes(),
                LabelsRotation = -60
            }
        ];

        int maxl;
        if (currentObject.HasSpaceShip())
        {
            if (currentObject.showRelativeGraph)
                maxl = 100;
            else 
                maxl = currentObject.GetSpaceShip().GetCapacity();
        }
        else
            maxl = currentObject.GetAstroBody().GetWarehouseMax();

        currentChart.YAxes =
        [
            new Axis()
            {
                Name = currentObject.HasSpaceShip() && currentObject.showRelativeGraph ? "Percentage of units" : "Number of units",
                NameTextSize = textSize * 0.8,
                TextSize = textSize * 0.8,
                MinLimit = 0,
                MaxLimit = maxl
            }
        ];
    }

    //zobrazuje (skrývá) graf a dává mu velikost a pozici
    private void ShowChart()
    {
        if (chart == null) return;

        if (selectedObject == null || clearMode)
        {
            chart.IsVisible = false;
            return;
        }

        chart.IsVisible = true;

        chart.Width = textSize * 22 - 10;
        chart.Height = chart.Width;
        chart.Margin = new Thickness(5, objectWindowTextsHeight);
    }
}