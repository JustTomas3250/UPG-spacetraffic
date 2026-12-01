using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using System.Runtime.InteropServices;
using LiveChartsCore.Measure;

namespace SpaceTraffic;

public class HeatMap
{
    private readonly int RES = 200; //počet pixelů heat mapy na šířku a na výšku
    private readonly double[,] map;      //surové počty průletů (bez rozmazání)
    private readonly double[,] blurred;  //rozmazaná mapa, ze které se kreslí
    private readonly double[,] temp;     //mezivýsledek po horizontálním průchodu
    private readonly double[] kernel = [];   //1D gaussovský kernel
    private readonly double sigma;       //šířka rozmazání v buňkách
    private bool dirty;         //true, pokud se map změnila od posledního překreslení bitmapy
    private WriteableBitmap? outImg;    //výstupní obrázek heat mapy
    private readonly double maxOrbit;    //nejětší vzdálenost od středu, kde může loď teoreticky být
    private List<SpaceShip> spaceShips; //všechny lodě
    public bool show;   //true, pokud je heat mapa viditelná (mění se zmáčknutím 'M')
    private double max = 50;    //nejvyšší naměřená hodnota na jedné pozici mapy (pro vykreslování barev)

    public HeatMap(Data data)
    {
        map = new double[RES, RES];
        blurred = new double[RES, RES];
        temp = new double[RES, RES];
        show = false;
        dirty = true;

        maxOrbit = data.GetMaxOrbitRadius() * 1.5;
        spaceShips = data.GetSpaceShips();

        sigma = 2;
        int radius = (int)(3 * sigma);

        kernel = new double[2 * radius + 1];
        for (int k = -radius; k <= radius; k++)
        {
            kernel[k + radius] = Math.Exp(-(k * k) / (2 * sigma * sigma));
        }
    }

    public int GetMax()
    {
        return (int)max;
    }

    //Zjišťuje, zda nějaká raketa nezměnila pozici a případně dopočítá všechna pole, kde teoreticky byla
    public void Update()
    {
        foreach (SpaceShip s in spaceShips)
        {
            int xs = (int)((s.pos.X + maxOrbit) / (maxOrbit * 2) * RES); 
            int ys = (int)((s.pos.Y + maxOrbit) / (maxOrbit * 2) * RES); 

            if (xs != s.heatMapPos.X || ys != s.heatMapPos.Y)
            {
                if (s.heatMapPos.X < 0)
                {
                    AddCell(xs, ys);
                }
                else
                {
                    int x1 = (int)s.heatMapPos.X;
                    int y1 = (int)s.heatMapPos.Y;

                    int dx = xs - x1;
                    int dy = ys - y1;
                    
                    int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));

                    for (int i = 1; i <= steps; i++)
                    {
                        int x = (int)Math.Round(x1 + dx * i / (double)steps);
                        int y = (int)Math.Round(y1 + dy * i / (double)steps);
                        AddCell(x, y);
                    }
                }
                s.heatMapPos = new(xs, ys);
            }
        }
    }

    //přičítá na určité místo na mapě (pokud existuje), že se v něm objevila další loď 
    private void AddCell(int x, int y)
    {
        if (x >= RES || y >= RES || x < 0 || y < 0)
        {
            Console.WriteLine("Spaceship out of bounds!");
            return;
        }

        map[x, y] += 1;
        dirty = true;
    }

    //rozmazává hodnoty na mapě Gaussovou metodou pro plynulejší a hezčí mapu
    private void Blur()
    {
        int radius = kernel.Length / 2;

        for (int y = 0; y < RES; y++)
        {
            for (int x = 0; x < RES; x++)
            {
                double sum = 0;
                for (int k = -radius; k <= radius; k++)
                {
                    int xi = x + k;

                    if (xi < 0 || xi >= RES)
                        continue;
                    
                    sum += map[xi, y] * kernel[k + radius];
                }
                temp[x, y] = sum;
            }
        }

        for (int y = 0; y < RES; y++)
        {
            for (int x = 0; x < RES; x++)
            {
                double sum = 0;
                for (int k = -radius; k <= radius; k++)
                {
                    int yi = y + k;
                    if (yi < 0 || yi >= RES) continue;
                    sum += temp[x, yi] * kernel[k + radius];
                }
                blurred[x, y] = sum;
            }
        }
    }

    //pokud se mapa změnila, vytvoří novou (jako obrázek)
    private void RebuildImage()
    {
        Blur();

        outImg = new WriteableBitmap(new PixelSize(RES, RES), new Vector(96, 96), PixelFormats.Rgb24);

        using var buf = outImg.Lock();
        byte[] pixels = new byte[RES * buf.RowBytes];

        for (int y = 0; y < RES; y++)
        {
            for (int x = 0; x < RES; x++)
            {
                if (blurred[x, y] > max)
                {
                    max = blurred[x, y];
                }
            }
        }

        for (int y = 0; y < RES; y++)
        {
            int i = y * buf.RowBytes;
            for (int x = 0; x < RES; x++)
            {
                Color c = ColorPalette(blurred[x, y]);

                pixels[i] = c.R;
                pixels[i + 1] = c.G;
                pixels[i + 2] = c.B;

                i += 3;
            }
        }

        Marshal.Copy(pixels, 0, buf.Address, pixels.Length);
    }

    //vykresluje heat mapu
    public void DrawHeatmap(DrawingContext context, Point center, double scale)
    {
        if (!show) return;

        if (dirty || outImg == null)
        {
            RebuildImage();
            dirty = false;
        }

        double size = 2 * maxOrbit * scale;

        double posX = center.X - size / 2.0;
        double posY = center.Y - size / 2.0;
        
        /*using (context.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.None }))
        {*/
            context.DrawImage(outImg!, new Rect(posX, posY, size, size));
        //}
    }

    //přepočítává hodnoty na barvy
    private Color ColorPalette(double n)
    {
        double m = max / 6;
        double[] s = [m, m * 2, m * 3, m * 4, m * 5, max];
        byte r, g, b;

        if (n < s[0])   //blue
        {
            b = (byte)(n / s[0] * 255);
            return new Color(255, 0, 0, b);
        }
        if (n < s[1])   //cyan
        {
            g = (byte)((n - s[0]) / (s[1] - s[0]) * 255);
            return new Color(255, 0, g, 255);
        }
        if (n < s[2])   //green
        {
            b = (byte)((1 - (n - s[1]) / (s[2] - s[1])) * 255);
            return new Color(255, 0, 255, b);
        }
        if (n < s[3])   //yellow
        {
            r = (byte)((n - s[2]) / (s[3] - s[2]) * 255);
            return new Color(255, r, 255, 0);
        }
        if (n < s[4])   //red
        {
            g = (byte)((1 - (n - s[3]) / (s[4] - s[3])) * 255);
            return new Color(255, 255, g, 0);
        }
        
        //black
        r = (byte)((2 - (n - s[4]) / (s[5] - s[4])) * (255 / 2));
        return new Color(255, r, 0, 0);
    }
}