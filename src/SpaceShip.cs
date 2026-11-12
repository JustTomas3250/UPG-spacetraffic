using System;
using System.Collections.Generic;
using System.Diagnostics;
using Avalonia;
using Avalonia.Media;

namespace SpaceTraffic;

public class SpaceShip
{
    private readonly string name;   //název lodě
    private readonly double speed;  //rychlost lodě
    private AstroBody start;    //vesmírné těleso, kde loď začíná
    private AstroBody end;  //vesmírné těleso, kam loď cestuje
    private readonly int capacity;  //kapacita lodě
    private int items;  //počet jednotek, které loď má
    private readonly int transferSpeed;   //rychlost nakládky/vykládky
    private readonly string strategy;   //strategie lodě (FULL, IMMEDIATE, MAX_LOADTIME)
    private readonly int maxLoadtime;   //maximum dní nakládání při strategii MAX_LOADTIME
    public bool docked;     //true, pokud loď orbituje planetu
    public bool loading;    //true, pokud loď nakládá
    public Point pos;   //pozice lodi
    private double angle;   //úhel, který loď svírá vůči tělesu, které orbituje   
    private readonly Destinations destinations; //odkaz na instanci destinací
    private Vector transitVector;   //vektor, po kterém loď jede k cíli
    private bool sendShip;  //true, pokud se loď na základě strategie rozhodne další den vyrazit na cestu
    private int loadDays;   //počet dní, které loď nakládá. Potřebné pro MAX_LOADTIME strategii
    private int countDaysTraveled;  //celkový počet dní, který potrvá lodi dotat se do cíle
    private double routeDays;   //počet dní, které již loď cestuje
    private double orbitRadius; //vzdálenost od tělesa, které loď obíhá
    private Geometry geometry;  //geometrie kruhu kolem lodě (pro lehčí vybrání lodě)
    private Point startPos; //pozice, odkud loď vzlétla na cestu

    public SpaceShip(string name, double speed, AstroBody start, int capacity, int transferSpeed, string strategy, int maxLoadtime, Destinations destinations)
    {
        this.name = name;
        this.speed = speed;
        this.start = start;
        this.capacity = capacity;
        this.transferSpeed = transferSpeed;
        this.strategy = strategy.ToLower();
        this.maxLoadtime = maxLoadtime;
        this.destinations = destinations;
        end = null!;

        docked = true;
        angle = new Random().Next(0, 360);  //počáteční náhodná pozice úhlu vůči planetě
        items = 0;
        loading = true;
        sendShip = false;
        loadDays = 0;
        countDaysTraveled = 0;
        routeDays = 0;
        orbitRadius = start.GetSize() * 1.5;
        geometry = new EllipseGeometry();
    }

    public string GetName()
    {
        return name;
    }

    public double GetSpeed()
    {
        return speed;
    }

    public double GetAngle()
    {
        return angle;
    }

    public double GetOrbitRadius()
    {
        return orbitRadius;
    }

    public AstroBody GetStart()
    {
        return start;
    }

    public AstroBody GetEnd()
    {
        return end;
    }

    public Geometry GetGeometry()
    {
        return geometry;
    }

    public Point GetStartPos()
    {
        return startPos;
    }

    //string pro info okno
    public string GetItemsStr()
    {
        return items + " / " + capacity;
    }

    //zlomek pro teploměr
    public double GetCapacityFraction()
    {
        if (capacity == 0) return 0;

        return items / (double)capacity;
    }

    //string, zda loď cestuje, nebo orbituje planetu pro info okno
    public string GetDocedString()
    {
        if (docked) return "Docked";

        if (end == null) return "error";

        return "to: " + end.GetName();
    }

    //směr pro správné otočení lodi po směru letu
    public double GetDirection()
    {
        if (!docked) {
            return Math.Atan2(transitVector.Y, transitVector.X) * (180.0 / Math.PI) - 90;
        }

        return angle;
    }

    public void SetPosition(double x, double y)
    {
        pos = new Point(x, y);
    }

    public void SetGeometry(Geometry g)
    {
        geometry = g;
    }

    //akce lodi volané každý simulační den
    public void ShipAction()
    {
        if (docked)
        {
            if (loading) LoadShip(transferSpeed);
            else UnloadShip();
            return;
        }

        countDaysTraveled++;
        if (routeDays - countDaysTraveled < 1)
        {
            DockShip();
        }
    }

    //nakládání lodě
    private void LoadShip(int load)
    {
        if (sendShip)
        {
            SetShipToRoute();
            return;
        }

        if (strategy.Equals("full"))
        {
            if (load + items > capacity)
                load = capacity - items;

            items += start.LoadShip(load);
        }
        else if (strategy.Equals("immediate"))
        {
            if (load + items > capacity)
                load = capacity - items;

            int wh = start.LoadShip(load);

            items += wh;

            if (wh < load)
                sendShip = true;
        }
        else if (strategy.Equals("max_loadtime"))
        {
            loadDays++;
            if (load + items > capacity)
                load = capacity - items;

            items += start.LoadShip(load);

            if (loadDays > maxLoadtime)
            {
                sendShip = true;
            }
        }

        if (items == capacity)
        {
            sendShip = true;
        }
    }

    //ukotvení lodě na orbitu a začátek vykládky
    private void DockShip()
    {
        double dist = Point.Distance(pos, end.pos);
        if (dist > end.GetSize() * 1.5)
            dist = end.GetSize() * 1.5;
        if (dist < end.GetSize() * 1.1)
            dist = end.GetSize() * 1.1;
        orbitRadius = dist;
        angle = Math.Atan2(pos.Y - end.pos.Y, pos.X - end.pos.X) * (180 / Math.PI);
        docked = true;
        start = end;
        loading = false;
        sendShip = false;
        loadDays = 0;
        countDaysTraveled = 0;
    }

    //kalkulace potřebné před odletem lodě
    private void SetShipToRoute()
    {
        try
        {
            end = destinations.GetDestination(start);
        }
        catch (Exception)
        {
            throw;
        }
        docked = false;

        Point posAfterTime = GetEndPosAfterTime(0);
        double reachTime = Point.Distance(pos, posAfterTime) / speed;

        int c = 0;
        int nc = 0;
        
        do
        {
            c++;
            double newReachTime = Point.Distance(pos, posAfterTime) / speed;
            double f;
            if (reachTime > newReachTime)
            {
                f = newReachTime / reachTime;
                reachTime = newReachTime * f + reachTime * (1 - f);
            }
            else
            {
                f = reachTime / newReachTime;
                reachTime = newReachTime * (1 - f) + reachTime * f;
            }

            if (c > 1000)
            {
                reachTime *= new Random().NextDouble() + 0.5;
                c = 0;
                nc++;
            }

            posAfterTime = GetEndPosAfterTime(reachTime);
            
        } while(Math.Abs(Point.Distance(pos, posAfterTime) / speed - reachTime) > 0.1);

        routeDays = reachTime;

        if (nc > 0)
            Console.WriteLine(c + nc * 1000);

        Vector v = posAfterTime - pos;
        transitVector = v.Normalize();

        startPos = new(pos.X, pos.Y);

        if (routeDays < 1)
            DockShip();
    }

    //pomocná funkce pro výpočet vektoru, kam loď cestuje
    private Point GetEndPosAfterTime(double reachTime)
    {
        Point newPos = end.GetPositionAfterTime(reachTime);

        Vector v = pos - newPos;
        v = v.Normalize();

        return newPos + (v * end.GetSize());
    }

    //vykládání lodě
    private void UnloadShip()
    {
        int unload = transferSpeed;
        if (items - unload <= 0)
            unload = items;
        
        items -= unload;

        if (items == 0)
        {
            loading = true;
            if (transferSpeed - unload != 0)
                LoadShip(transferSpeed - unload);
        }
    }

    //pohyb lodě
    public void MoveShip(double speed)
    {
        if (docked)
        {
            angle = (angle + (speed * 25)) % 360;
        }
        else
        {
            pos += new Point(speed * transitVector.X, speed * transitVector.Y);
        }
    }

    //vrací číslo uvádějící index typu lodě (tvaru lodě)
    public int ShipType()
    {
        if (strategy.Equals("immediate"))
            return 0;
        return 1;
    }

    public override string ToString()
    {
        return 
            "name: " + name + ", speed: " + speed + ", start: " + start.GetName() + ", capacity: " 
            + capacity + ", transferSpeed: " + transferSpeed + ", strategy: " + strategy + ", maxLoadTime: " + maxLoadtime;
    }
}