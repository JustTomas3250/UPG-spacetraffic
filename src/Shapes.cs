using Avalonia.Media;
using Avalonia;
using System;
using System.Security.Cryptography;

namespace SpaceTraffic;

public class Shapes
{
    private static readonly double[][] arrowUp = [
        [0.4, 0.8, 0.6, 0.6, 0.2, 0.2, 0],
        [0, 0.5, 0.5, 1, 1, 0.5, 0.5]
    ];

    private static readonly double[][] arrowDown = [
        arrowUp[0],
        [1, 0.5, 0.5, 0, 0, 0.5, 0.5]
    ];

    private static readonly double[][][] ship = [
        [
            [0, 0.5, 0, -0.5],  //šipka
            [0.1, 0.15, 0.15, 0.25, 0.25, 0.35, 0.35, 0.25, 0.25, 0.15, 0.15, 0.3, -0.3, -0.15, -0.15, -0.25, -0.25, -0.35, -0.35, -0.25, -0.25, -0.15, -0.15, -0.1], //obdélník
            [0, 0.1, 0.1, 0.35, 0.05, 0.05, -0.05, -0.05, -0.35, -0.1, -0.1],    //space shuttle
            [0, 0.05, 0.05, 0.35, 0.05, 0.05, 0, -0.05, -0.05, -0.35, -0.05, -0.05]   //vykrojení
        ],
        [
            [0.5, -0.5, -0.25, -0.5],   //šipka
            [0.5, 0.4, 0, 0, 0.1, 0.1, -0.1, -0.1, -0.02, -0.02, -0.35, -0.5, -0.5, -0.35, -0.02, -0.02, -0.1, -0.1, 0.1, 0.1, 0, 0, 0.4, 0.5],  //obdélník
            [0.4, 0.3, 0, -0.3, -0.3, -0.4, -0.4, -0.3, -0.3, 0, 0.3, 0.4],  //space shuttle
            [-0.1, -0.05, 0.4, -0.3, -0.3, -0.375, -0.3, -0.375, -0.3, -0.3, 0.4, -0.05]    //vykrojení
        ]
    ];

    private static readonly double[][][][] timeBtns = [
        [
            [[0.4, 0.25, -0.15, 0.25, 0.4, 0], [0.15, 0, -0.4, 0, 0.15, -0.25]],      //dvojšipka doleva
            [[0.25, 0.05, -0.35, 0.05, 0.25, -0.15]],           //šipka doleva
            [[-0.3, -0.1, -0.1, -0.3], [0.1, 0.3, 0.3, 0.1]],   //pause (dva párky)
            [[-0.25, -0.05, 0.35, -0.05, -0.25, 0.15]],         //šipka doprava
            [[-0.4, -0.25, 0.15, -0.25, -0.4, 0], [-0.15, 0, 0.4, 0, -0.15, 0.25]], //dvojšipka doprava
            [[-0.25, 0.4, -0.25]]                               //play (trojúhelník)
        ],
        [
            [[0.4, 0.4, 0, -0.4, -0.4, 0], [0.4, 0.4, 0, -0.4, -0.4, 0]],   //dvojšipka doleva
            [[0.4, 0.4, 0, -0.4, -0.4, 0]],                     //šipka doleva
            [[0.4, 0.4, -0.4, -0.4], [0.4, 0.4, -0.4, -0.4]],   //pause (dva párky)
            [[0.4, 0.4, 0, -0.4, -0.4, 0]],                     //šipka doprava
            [[0.4, 0.4, 0, -0.4, -0.4, 0], [0.4, 0.4, 0, -0.4, -0.4, 0]],    //dvojšipka doprava
            [[0.4, 0, -0.4]]                                    //play (trojúhelník)
        ]
    ];

    private static readonly double[][] cross =
    [
        [-0.4, -0.3, 0, 0.3, 0.4, 0.1, 0.4, 0.3, 0, -0.3, -0.4, -0.1],
        [0.3, 0.4, 0.1, 0.4, 0.3, 0, -0.3, -0.4, -0.1, -0.4, -0.3, 0]
    ];

    private static readonly double[][] plus = [
        [-0.1, 0.1, 0.1, 0.4, 0.4, 0.1, 0.1, -0.1, -0.1, -0.4, -0.4, -0.1],
        [0.4, 0.4, 0.1, 0.1, -0.1, -0.1, -0.4, -0.4, -0.1, -0.1, 0.1, 0.1]
    ];

    private static readonly double[][] minus = [  
        [-0.4, 0.4, 0.4, -0.4],
        [0.1, 0.1, -0.1, -0.1]
    ];

    private static readonly double[][] check = [
        [-0.2, 0, 0.5, 0.6, 0, -0.3],
        [0, 0.2, -0.3, -0.2, 0.4, 0.1]
    ];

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

    //vykresluje šipku nahoru (pro nakládání lodě)
    public static void DrawArrowUp(DrawingContext context, double scale, Point position, IBrush brush)
    {
        var geometry = PrepareGeometry(arrowUp[0], arrowUp[1], scale, position);

        context.DrawGeometry(brush, null, geometry);
    }

    //vykresluje šipku dolů (pro vykládání lodě)
    public static void DrawArrowDown(DrawingContext context, double scale, Point position, IBrush brush)
    {
        var geometry = PrepareGeometry(arrowDown[0], arrowDown[1], scale, position);

        context.DrawGeometry(brush, null, geometry);
    }

    //vykresluje lodě
    public static void DrawShip(DrawingContext context, double scale, Point position, double angle, int[] shipType)
    {
        var geometry = PrepareGeometry(ship[0][shipType[0]], ship[1][shipType[0]], scale, position);

        geometry.Transform = new RotateTransform(angle, position.X, position.Y);

        Pen p = new(Brushes.White, 2);
        IBrush brush = Brushes.White;
        switch (shipType[1])
        {
            case 0: brush = Brushes.Red; break;
            case 1: brush = Brushes.Blue; break;
            case 2: brush = Brushes.Green; break;
        }

        context.DrawGeometry(brush, p, geometry);
    }

    //vykresluje všechny tlačítka pro ovládání času
    public static void DrawTimeButtons(DrawingContext context, double scale, Point position, int btnNum, bool isPaused, IBrush normalBrush, IBrush disabledBrush)
    {
        if (isPaused && btnNum == 2) btnNum = 5;

        Geometry? finalGeometry = null;
        for (int i = 0; i < timeBtns[0][btnNum].Length; i++)
        {
            var geometry = PrepareGeometry(timeBtns[0][btnNum][i], timeBtns[1][btnNum][i], scale, position);
            if (finalGeometry == null)
                finalGeometry = geometry;
            else
                finalGeometry = new CombinedGeometry(GeometryCombineMode.Union, finalGeometry, geometry);
        }

        if (finalGeometry != null)
        {
            if (isPaused && btnNum != 5) 
                context.DrawGeometry(disabledBrush, null, finalGeometry);
            else
                context.DrawGeometry(normalBrush, null, finalGeometry);
        }
    }

    //vykresluje šipku do leva
    public static void DrawArrowLeft(DrawingContext context, double scale, Point position, IBrush brush)
    {
        var geometry = PrepareGeometry(timeBtns[0][1][0], timeBtns[1][1][0], scale, position);

        context.DrawGeometry(brush, null, geometry);
    }

    //vykresluje šipku do prava
    public static void DrawArrowRight(DrawingContext context, double scale, Point position, IBrush brush)
    {
        var geometry = PrepareGeometry(timeBtns[0][3][0], timeBtns[1][3][0], scale, position);

        context.DrawGeometry(brush, null, geometry);
    }

    //vykresluje křížek (pro zavírání)
    public static void DrawCross(DrawingContext context, double scale, Point position, IBrush brush)
    {
        var geometry = PrepareGeometry(cross[0], cross[1], scale, position);

        context.DrawGeometry(brush, null, geometry);
    }

    //vykresluje "+" symbol
    public static void DrawPlus(DrawingContext context, double scale, Point position, IBrush brush)
    {
        var geometry = PrepareGeometry(plus[0], plus[1], scale, position);

        context.DrawGeometry(brush, null, geometry);
    }

    //vykresluje "-" symbol
    public static void DrawMinus(DrawingContext context, double scale, Point position, IBrush brush)
    {
        var geometry = PrepareGeometry(minus[0], minus[1], scale, position);

        context.DrawGeometry(brush, null, geometry);
    }

    //vykresluje fajfku (do checkboxu)
    public static void DrawCheck(DrawingContext context, double scale, Point position, IBrush brush)
    {
        var geometry = PrepareGeometry(check[0], check[1], scale, position);

        context.DrawGeometry(brush, null, geometry);
    }
}