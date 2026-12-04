using System;
using System.Collections.Generic;
using System.Diagnostics;
using Avalonia;
using Avalonia.Media;

namespace SpaceTraffic;

public class SpaceShip
{
    public static string[] strategies = ["FULL", "IMMEDIATE", "MAX_LOADTIME"];  //možné strategie lodě

    private readonly string name;   //název lodě
    private double speed;   //rychlost lodě
    private AstroBody start;    //vesmírné těleso, kde loď začíná
    private AstroBody end;  //vesmírné těleso, kam loď cestuje
    private double capacity;  //kapacita lodě
    private int items;  //počet jednotek, které loď má
    private double transferSpeed;   //rychlost nakládky/vykládky
    private int strategy;   //strategie lodě (FULL, IMMEDIATE, MAX_LOADTIME)
    private int maxLoadtime;   //maximum dní nakládání při strategii MAX_LOADTIME
    public bool docked;     //true, pokud loď orbituje planetu
    public bool loading;    //true, pokud loď nakládá
    public Point pos;   //pozice lodi
    private double angle;   //úhel, který loď svírá vůči tělesu, které orbituje   
    private readonly Destinations destinations; //odkaz na instanci destinací
    private Vector transitVector;   //vektor, po kterém loď jede k cíli
    public bool sendShip;  //true, pokud se loď na základě strategie rozhodne další den vyrazit na cestu
    private int loadDays;   //počet dní, které loď nakládá. Potřebné pro MAX_LOADTIME strategii
    private int countDaysTraveled;  //počet dní, které loď právě cestuje
    private int allDaysTraveled;    //celkový počet dní, které loď právě cestuje (i po změně rychlosti)
    private double routeDays;   //počet dní, které již loď cestuje
    private double orbitRadius; //vzdálenost od tělesa, které loď obíhá
    private Geometry geometry;  //geometrie kruhu kolem lodě (pro lehčí vybrání lodě)
    private List<Point> route;  //list bodů, kudy loď letěla (protože loď letí téměř vždy rovně, přidávají se do tohoto listu body jen na začátku a pokud hráč změní rychlost lodě)
    public Point heatMapPos;    //pozice (v matrixu heat mapy), kde byla loď při poslední aktualizaci heat mapy
    private int[] shipType; //vzhled lodi (2D pole, 1. pozice je tvar, 2. barva)

    public SpaceShip(string name, double speed, AstroBody start, int capacity, int transferSpeed, string strategy, int maxLoadtime, Destinations destinations)
    {
        this.name = name;
        this.speed = speed;
        this.start = start;
        this.capacity = capacity;
        this.transferSpeed = transferSpeed;
        this.strategy = strategies.IndexOf(strategy);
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
        route = [];
        heatMapPos = new(-1, -1);
        shipType = [0, 0];
    }
    public string GetName()
    {
        return name;
    }

    public double GetSpeed()
    {
        return speed;
    }

    public int GetCapacity()
    {
        return (int)capacity;
    }

    public int GetTransferSpeed()
    {
        return (int)transferSpeed;
    }

    public string GetStrategy()
    {
        return strategies[strategy];
    }

    public int GetsMaxLoadTimeString()
    {
        return maxLoadtime;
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

    public int GetItems()
    {
        return items;
    }

    public Geometry GetGeometry()
    {
        return geometry;
    }

    public List<Point> GetRoute()
    {
        return route;
    }

    //string pro info okno
    public string GetItemsStr()
    {
        return items + " / " + (int)capacity;
    }

    //zlomek pro teploměr
    public double GetCapacityFraction()
    {
        if (capacity == 0) return 0;

        double f = items / capacity;

        if (f > 1) return 1;

        return f;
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
            if (loading) LoadShip((int)transferSpeed);
            else UnloadShip();
            return;
        }

        countDaysTraveled++;
        allDaysTraveled++;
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

        if (strategy == 0)
        {
            if (load + items > capacity)
                load = (int)capacity - items;

            items += start.LoadShip(load);
        }
        else if (strategy == 1)
        {
            if (load + items > capacity)
                load = (int)capacity - items;

            int wh = start.LoadShip(load);

            items += wh;

            if (wh < load)
                sendShip = true;
        }
        else if (strategy == 2)
        {
            loadDays++;
            if (load + items > capacity)
                load = (int)capacity - items;

            items += start.LoadShip(load);

            if (loadDays > maxLoadtime)
            {
                sendShip = true;
            }
        }

        if (items == (int)capacity)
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
    }

    //odeslání lodě na cestu a změna potřebných proměnných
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

        route = [];
        allDaysTraveled = 0;

        CalclateRoute();
    }

    //kalkulace místa, kde se potká destinace s lodí
    private void CalclateRoute()
    {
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

        if (reachTime < 1)
            DockShip();

        countDaysTraveled = 0;

        route.Add(pos);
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
        int unload = (int)transferSpeed;
        if (items - unload <= 0)
            unload = items;
        
        items -= unload;
        start.AddRecievedItems(unload);

        if (items == 0)
        {
            loading = true;
            if (transferSpeed - unload != 0)
                LoadShip((int)transferSpeed - unload);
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

    public void SetShipType(int t, int c)
    {
        shipType = [t, c];
    }

    public int[] GetShipType()
    {
        return shipType;
    }

    //vrací počet dní, kolik bude ještě loď na cestě
    public int GetArrivalDays()
    {
        return (int)(routeDays - countDaysTraveled);
    }

    //vrací počet dní, které loď momentálně cestuje
    public int GetDepartureDays()
    {
        return allDaysTraveled;
    }

    //změna rychlosti lodi (i s přepočtem destinace)
    public void ChangeSpeed(double val)
    {
        speed *= val;

        if (Math.Round(speed, 2) == 0)
            speed /= val;

        CalclateRoute();
    }

    //změna kapacity lodi
    public void ChangeCapacity(double val)
    {
        capacity *= val;

        if (Math.Floor(capacity) == 0)
            capacity /= val;
    }

    //změna rychlosi nakládky/vykládky lodě
    public void ChangeTranferSpeed(double val)
    {
        transferSpeed *= val;

        if (Math.Floor(transferSpeed) == 0)
            transferSpeed /= val;
    }

    //mění strategie lodě
    public void ChangeStrategy(int val)
    {
        strategy = (strategy + val + 3) % 3;
    }

    //změna maxLoadtime lodě
    public void ChangeMaxLoadTime(int val)
    {
        maxLoadtime += val;

        if (maxLoadtime < 0) maxLoadtime = 0;
    }

    public override string ToString()
    {
        return 
            "name: " + name + ", speed: " + speed + ", start: " + start.GetName() + ", capacity: " 
            + capacity + ", transferSpeed: " + transferSpeed + ", strategy: " + strategies[strategy] + ", maxLoadTime: " + maxLoadtime;
    }
}