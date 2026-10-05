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

    public MainView()
    {
        InitializeComponent();

        Data data = new Data("../data/default");
        try
        {
            data.ReadData();
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }

        astroBodies = data.GetBodies();

        /*foreach(AstroBody i in astroBodies)
        {
            Console.WriteLine(i);
        }*/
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
        var center = Bounds.Center;
        double sizeMult = 50;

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
                brush = Brushes.White;
            }

            double x = 0, y = 0;
            if (b.GetParent() == null)
            {
                x = center.X;
                y = center.Y;
            }

            double size = b.GetSize() * sizeMult;

            context.DrawEllipse(brush, null, new Rect(x - size, y - size, size * 2, size * 2));
        }
    }
}