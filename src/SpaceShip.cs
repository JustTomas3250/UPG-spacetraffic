using System;

namespace SpaceTraffic;

public class SpaceShip
{
    private string name;
    private double speed;
    private AstroBody start;
    private int capacity;
    private int items;
    private int transferSpeed;
    private string strategy;
    private int maxLoadtime;
    public bool docked;
    public bool loading;
    public double x, y;
    private double angle;

    public SpaceShip(string name, double speed, AstroBody start, int capacity, int transferSpeed, string strategy, int maxLoadtime)
    {
        this.name = name;
        this.speed = speed;
        this.start = start;
        this.capacity = capacity;
        this.transferSpeed = transferSpeed;
        this.strategy = strategy;
        this.maxLoadtime = maxLoadtime;

        docked = true;
        angle = new Random().Next(0, 360);
        items = 0;
        loading = true;
    }

    public string GetName()
    {
        return name;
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

        return items / capacity;
    }

    public string GetDocedString()
    {
        if (docked) return "Docked";
        return "Transit";
    }

    public void SetPosition(double x, double y)
    {
        this.x = x;
        this.y = y;
    }

    public void AddAngle(double angle)
    {
        this.angle = (this.angle + angle) % 360;
    }

    public override string ToString()
    {
        return 
            "name: " + name + ", speed: " + speed + ", start: " + start.GetName() + ", capacity: " 
            + capacity + ", transferSpeed: " + transferSpeed + ", strategy: " + strategy + ", maxLoadTime: " + maxLoadtime;
    }
}