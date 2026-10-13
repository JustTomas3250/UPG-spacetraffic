using System;
using Avalonia;

namespace SpaceTraffic;

public class SpaceShip
{
    private string name;
    private double speed;
    private AstroBody start;
    private AstroBody end;
    private int capacity;
    private int items;
    private int transferSpeed;
    private string strategy;
    private int maxLoadtime;
    public bool docked;
    public bool loading;
    public Point pos;
    private double angle;
    private Destinations destinations;
    private Vector transitVector;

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

    public AstroBody GetStart()
    {
        return start;
    }

    public string GetItemsStr()
    {
        return items + " / " + capacity;
    }

    public double GetCapacityFraction()
    {
        if (capacity == 0) return 0;

        return items / (double)capacity;
    }

    public string GetDocedString()
    {
        if (docked) return "Docked";
        return "Transit";
    }

    public void SetPosition(double x, double y)
    {
        pos = new Point(x, y);
    }

    public void ShipAction()
    {
        if (docked)
        {
            if (loading) LoadShip();
            else UnloadShip();
            return;
        }

        SetVector();
    }

    private void LoadShip()
    {
        if (strategy.Equals("full"))
        {
            int load = transferSpeed;
            if (load + items > capacity)
                load = capacity - items;

            items += start.LoadShip(load);
        }

        if (items == capacity)
        {
            end = destinations.GetDestination(start);
            docked = false;
            SetVector();
        }
    }

    private void UnloadShip()
    {
        items -= transferSpeed;
        if (items <= 0)
        {
            items = 0;
            loading = true;
        }
    }


    private void SetVector()
    {
        Vector v = end.pos - pos;
        transitVector = v.Normalize();
    }

    public void MoveShip(double speed)
    {
        if (docked)
        {
            angle = (angle + (speed * 50)) % 360;
        }
        else
        {
            pos += new Point(speed * transitVector.X, speed * transitVector.Y);
            if (InFlightRange())
            {
                angle = Math.Atan2(pos.Y - end.pos.Y, pos.X - end.pos.X) * (180 / Math.PI);
                docked = true;
                start = end;
                loading = false;
            }
        }
    }

    private bool InFlightRange()
    {
        Point newPos = pos + new Point(speed * transitVector.X, speed * transitVector.Y);

        return 
            newPos.X > end.pos.X - end.GetSize() && 
            newPos.Y > end.pos.Y - end.GetSize() &&
            newPos.X < end.pos.X + end.GetSize() && 
            newPos.Y < end.pos.Y + end.GetSize();
    }

    public override string ToString()
    {
        return 
            "name: " + name + ", speed: " + speed + ", start: " + start.GetName() + ", capacity: " 
            + capacity + ", transferSpeed: " + transferSpeed + ", strategy: " + strategy + ", maxLoadTime: " + maxLoadtime;
    }
}