using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Microsoft.VisualBasic;

namespace SpaceTraffic;

public partial class MainView: UserControl
{
    private int[] date = [21, 9, 2026];
    private List<AstroBody> astroBodies;
    private Destinations destinations;
    private double maxOrbitRadius;

    public MainView()
    {
        InitializeComponent();
    }

    public void LoadData(string scenario)
    {
        if (scenario == "") return;

        Console.WriteLine("Starting scenario " + scenario);

        Data data = new Data("../data/" + scenario);
        try
        {
            data.ReadData();
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }

        astroBodies = data.GetBodies();
        destinations = data.GetDestinations();

        maxOrbitRadius = data.GetMaxOrbitRadius();

        Console.WriteLine(destinations);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var screenSize = Bounds.Size;

        var rect = new Rect(Bounds.Size);
        context.FillRectangle(Brushes.Black, rect);

        DrawDate(context);

        DrawAstroBodies(context);

	    //TODO: vykreslen� vesmirnych teles a transportnich lodi v aktualnim case
    }

    public int[] GetDate()
    {
        return date;
    }

    public string GetDateString()
    {
        return date[0].ToString() + ". " + date[1].ToString() + ". " + date[2].ToString();
    }
    
    public double WidthToScreenSize(double fraction)
    {
        return Bounds.Size.Width / fraction;
    }

    public double HeightToScreenSize(double fraction)
    {
        return Bounds.Size.Height / fraction;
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
            WidthToScreenSize(50),
            Brushes.White
        );

        context.DrawText(dateText, new Point(WidthToScreenSize(100), WidthToScreenSize(150)));
    }

    public void DrawAstroBodies(DrawingContext context)
    {
        if (astroBodies == null) return;

        var center = Bounds.Center;
        double sizeMult = 0.02;
        double distMult = 1 / (2 * maxOrbitRadius);

        foreach (AstroBody b in astroBodies)
        {
            var brush = Brushes.Black;
            if (b.GetAType().Equals("star"))
            {
                brush = Brushes.Yellow;
            }
            else if (b.GetAType().Equals("planet"))
            {
                brush = Brushes.Blue;
            }
            else if (b.GetAType().Equals("moon"))
            {
                brush = Brushes.Gray;
            }
            else if (b.GetAType().Equals("asteroid"))
            {
                brush = Brushes.Green;
            }

            if (b.GetParent() == null)
            {
                b.SetPosition(center.X, center.Y);
            }
            else
            {
                double a = b.GetInitialAngle() / 180.0 * Math.PI;

                b.SetPosition(
                    b.GetParent().x + SizeToScreenSize(1/b.GetOrbitRadius()) * distMult * Math.Cos(a),
                    b.GetParent().y + SizeToScreenSize(1/b.GetOrbitRadius()) * distMult * Math.Sin(a)
                );
            }

            double size = SizeToScreenSize(1 / b.GetSize()) * sizeMult;

            context.DrawEllipse(brush, null, new Rect(b.x - size, b.y - size, size * 2, size * 2));

            var name = new FormattedText(
                b.GetName(),
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                Typeface.Default,
                GetNameWidth(b.GetAType()),
                brush
            );

            context.DrawText(
                name, 
                new Point(b.x - name.Width / 2, 
                b.y - GetNameWidth(b.GetAType()) * 2 - size)
            );
        }
    }

    private double GetNameWidth(string type)
    {
        double returnVal;
        if (type.Equals("star"))
            returnVal = SizeToScreenSize(40);
        else if (type.Equals("planet"))
            returnVal = SizeToScreenSize(60);
        else if (type.Equals("moon"))
            returnVal = SizeToScreenSize(80);
        else
            returnVal = SizeToScreenSize(100);
        
        return returnVal != 0 ? returnVal : 1;
    }
}