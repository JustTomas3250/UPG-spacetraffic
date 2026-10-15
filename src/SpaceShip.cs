using System;
using System.Collections.Generic;
using System.Diagnostics;
using Avalonia;
using Avalonia.Media;

namespace SpaceTraffic;

public class SpaceShip
{
    private string name;                //name of ship
    private double speed;               //ship speed on transit mode
    private AstroBody start;            //planet where ship starts
    private AstroBody end;              //planet where ship are going
    private int capacity;               //max items ship can carry
    private int items;                  //number of items ship are carrying
    private int transferSpeed;          //number of items ship can load/unload in one day
    private string strategy;            //loading strategy (FULL, IMMEDIATE, MAX_LOADTIME)
    private int maxLoadtime;            //max number of days ship is loading (in MAX_LOADTIME mode)
    public bool docked;                 //ship is docked (true) or on track (false)
    public bool loading;                //ship is loading (true) or unloading (false)
    public Point pos;                   //ship position
    private double angle;               //ship angle when ship is docked on planet orbit
    private Destinations destinations;  //all destinations probabilities
    private Vector transitVector;       //vector by which the ship moves on track
    private List<Point> traveled;       //list of traveled points when ship is on track (for visualization of track)
    private bool sendShip;              //if ship stops loading, it change this bool to true
    private int loadDays;               //number of days ship is loading (for MAX_LOADTIME mode)
    private int countDaysTraveled;
    private double routeDays;
    private double orbitRadius;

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
        angle = new Random().Next(0, 360);
        items = 0;
        loading = true;
        traveled = [];
        sendShip = false;
        loadDays = 0;
        countDaysTraveled = 0;
        routeDays = 0;
        orbitRadius = start.GetSize() * 1.5;
    }

    //GETTERS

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

    public List<Point> GetTraveled()
    {
        return traveled;
    }

    public string GetItemsStr() //for ship infoWindow
    {
        return items + " / " + capacity;
    }

    public double GetCapacityFraction() //for ship infoWindow bar
    {
        if (capacity == 0) return 0;

        return items / (double)capacity;
    }

    public string GetDocedString()  //for ship infoWindow
    {
        if (docked) return "Docked";

        if (end == null) return "error";

        return "to: " + end.GetName();
    }

    public double GetDirection()
    {
        if (!docked) {
            return Math.Atan2(transitVector.Y, transitVector.X) * (180.0 / Math.PI) - 90;
        }

        return angle;
    }

    public void SetPosition(double x, double y) //setting whole position
    {
        pos = new Point(x, y);
    }

    public void ShipAction()    //for ship logic (action in 1 simulation day (load/unload/move to destination))
    {
        if (docked)
        {
            if (loading) LoadShip(transferSpeed);
            else UnloadShip();
            return;
        }

        traveled.Add(pos);
        countDaysTraveled++;
        if (routeDays - countDaysTraveled < 1)
        {
            DockShip();
        }
    }

    private void LoadShip(int load) //when the ship is loading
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

    private void DockShip()
    {
        orbitRadius = Point.Distance(pos, end.pos);
        angle = Math.Atan2(pos.Y - end.pos.Y, pos.X - end.pos.X) * (180 / Math.PI);
        traveled = [];
        docked = true;
        start = end;
        loading = false;
        sendShip = false;
        loadDays = 0;
        countDaysTraveled = 0;
    }

    private void SetShipToRoute()   //changing ship action from loading to traveling
    {
        end = destinations.GetDestination(start);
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

        if (routeDays < 1)
            DockShip();
    }

    private Point GetEndPosAfterTime(double reachTime)
    {
        Point newPos = end.GetPositionAfterTime(reachTime);

        Vector v = pos - newPos;
        v = v.Normalize();

        return newPos + (v * end.GetSize());
    }

    private void UnloadShip()   //when ship is unloadin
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

    public void MoveShip(double speed)  //linear movment of ship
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

    public override string ToString()
    {
        return 
            "name: " + name + ", speed: " + speed + ", start: " + start.GetName() + ", capacity: " 
            + capacity + ", transferSpeed: " + transferSpeed + ", strategy: " + strategy + ", maxLoadTime: " + maxLoadtime;
    }
}