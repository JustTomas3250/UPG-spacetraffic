using System;
using Avalonia.Media;
using Avalonia;

namespace SpaceTraffic;

public class AstroBody
{
    private string name;                //body name
    private string type;                //body type (star, planet, moon, asteroid)
    private double size;                //body size
    private AstroBody parent;           //body parent (that orbits around)
    private double orbitRadius;         //distance from parent
    private double angle;               //angle body is from parent
    private double angularSpeed;        //speed of orbiting around parent
    private int warehouse;              //number of items in warehouse
    private int prodMin;                //minimum of items generated in 1 day
    private int prodMax;                //maximum of items generated in 1 day
    private int warehouseMax;           //maximum items in warehouse (random 1x - 10x of initial number of items)
    public Point pos;                   //body position
    private double distanceFromCenter;  //absolute distance from center (including parent orbital_radius etc.)

    public AstroBody(
        string name, string type, double size, double orbitRadius, double angle, double angularSpeed, 
        int warehouse, int prodMin, int prodMax
    )
    {
        this.name = name;
        this.type = type;
        this.size = size;
        this.orbitRadius = orbitRadius;
        this.angle = angle;
        this.angularSpeed = angularSpeed;
        this.warehouse = warehouse;
        this.prodMin = prodMin;
        this.prodMax = prodMax;
        parent = null!;

        warehouseMax = warehouse * new Random().Next(10, 100);
    }

    //Getters
    public string GetName()
    {
        return name;
    }

    public string GetAType()
    {
        return type;
    }

    public double GetSize()
    {
        return size;
    }

    public AstroBody GetParent()
    {
        return parent;
    }

    public double GetOrbitRadius()
    {
        return orbitRadius;
    }

    public double GetWholeOrbitRadius()
    {
        return orbitRadius + size + parent.GetSize();
    }

    public double GetAngle()
    {
        return angle;
    }

    public double GetAngularSpeed()
    {
        return angularSpeed;
    }

    public bool WithoutProducts()
    {
        return warehouseMax == 0;
    }

    public int GetWarehouse()
    {
        return warehouse;
    }

    public string GetWarehouseStr()
    {
        if (warehouseMax == 0) return "";
        
        return warehouse + " / " + warehouseMax;
    }

    public double GetWarehouseFraction()
    {
        if (warehouseMax == 0) return 0;

        return warehouse / (double)warehouseMax;
    }

    public double GetDistanceFromCenter()
    {
        return distanceFromCenter;
    }

    public void SetParent(AstroBody parent)
    {
        this.parent = parent;
    }

    public void SetPosition(double x, double y)
    {
        pos = new Point(x, y);
    }

    public void SetDistanceFromCenter(double distanceFromCenter)
    {
        this.distanceFromCenter = distanceFromCenter;
    }

    public void AddAngle(double angle)
    {
        this.angle = (this.angle + angle) % 360;
    }

    public void Produce()
    {
        warehouse += new Random().Next(prodMin, prodMax);
        if (warehouse > warehouseMax)
            warehouse = warehouseMax;
    }

    public int LoadShip(int n)
    {
        if (warehouse > n) {
            warehouse -= n;
            return n;
        }

        n = warehouse;
        warehouse = 0;
        return n;
    }

    public Point GetPositionAfterTime(double reachTime)
    {
        if (parent == null) return pos;

        Point parentPos = parent.GetPositionAfterTime(reachTime);

        double a = (angle + angularSpeed * reachTime) / 180.0 * Math.PI;

        return new Point(
            parentPos.X + (orbitRadius + size + parent.GetSize()) * Math.Cos(a),
            parentPos.Y + (orbitRadius + size + parent.GetSize()) * Math.Sin(a)
        );
    }

    public override string ToString()
    {
        string p = "-";
        if (parent != null)
        {
            p = parent.GetName();
        }

        return "name: " + name + ", type: " + type + ", size: " + size + ", parent: " + p
        + ", orbitRadius: " + orbitRadius + ", angle: " + angle + ", angularSpeed: " 
        + angularSpeed + ", warehouse: " + warehouse + ", prodMin: " + prodMin + ", prodMax" + prodMax;
    }
}