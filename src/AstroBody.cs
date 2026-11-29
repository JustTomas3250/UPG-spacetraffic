using System;
using Avalonia.Media;
using Avalonia;

namespace SpaceTraffic;

public class AstroBody
{
    private readonly string name;   //jméno tělesa            
    private readonly string type;   //typ tělesa (star, planet, asteroid, moon)
    private readonly double size;   //velikost tělesa           
    private AstroBody parent;   //rodič, kolem kterého těleso obíhá
    private readonly double orbitRadius;    //poloměr orbity od rodiče
    private double angle;   //úhel, který svírá při orbitování
    private readonly double angularSpeed;   //rychlost pohybu
    private int warehouse;  //počet naskladněných jednotek
    private double prodMin;   //minimální produkce za 1 simulační den
    private double prodMax;   //maximální produkce za 1 simulační den 
    private double warehouseMax;  //maximum naskladněných jednotek
    public Point pos;   //pozice tělesa
    private double distanceFromCenter;  //vzdálenost tělesa od středu (pro přepočtení velikosti objeků, aby se vešly do okna aplikace)
    private readonly Color color;   //barva tělesa
    private Geometry geometry;  //geometrie tělesa
    private int recievedItems;  //celkový počet "dovezlých" jednotek loděma
    private int producedItems;  //celkový počet vyprodukovaných jednotek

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
        geometry = new EllipseGeometry();
        recievedItems = 0;
        producedItems = 0;

        warehouseMax = warehouse * new Random().Next(10, 100);

        byte[] colVals = GetUniqueColorValue();
        color = Color.FromRgb(colVals[0], colVals[1], colVals[2]);
    }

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

    //aby se tělesa nepřekrývala, orbita počítá i s velikostí rodiče a sebe samým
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

    public int GetWarehouse()
    {
        return warehouse;
    }

    //bool, jestli planeta produkuje jednotky, nebo ne (pro zobrazení jednotek v info okně)
    public bool WithoutProducts()
    {
        return warehouseMax == 0;
    }

    //string jednotek pro info okno
    public string GetWarehouseStr()
    {
        if (warehouseMax == 0) return "";
        
        return warehouse + " / " + (int)warehouseMax;
    }

    //zlomek pro teploměr
    public double GetWarehouseFraction()
    {
        if (warehouseMax == 0) return 0;

        double f = warehouse / Math.Floor(warehouseMax);

        return f < 1 ? f : 1;
    }

    public int GetProdMin()
    {
        return (int)prodMin;
    }

    public int GetProdMax()
    {
        return (int)prodMax;
    }

    public int GetWarehouseMax()
    {
        return (int)warehouseMax;
    }

    public double GetDistanceFromCenter()
    {
        return distanceFromCenter;
    }

    public Color GetColor()
    {
        return color;
    }

    public Geometry GetGeometry()
    {
        return geometry;
    }

    public int GetRecievedItems()
    {
        return recievedItems;
    }

    public int GetProducedItems()
    {
        return producedItems;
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

    public void SetGeometry(Geometry g)
    {
        geometry = g;
    }

    //přidání úhlu pro pohyb těles (pouze <0, 360))
    public void AddAngle(double angle)
    {
        this.angle = (this.angle + angle) % 360;
    }

    //produkování jednotek k přepravě
    public void Produce()
    {
        if (warehouse > warehouseMax) return;

        int n = new Random().Next((int)prodMin, (int)prodMax);

        if (warehouse + n > warehouseMax)
            n = (int)warehouseMax - warehouse;

        warehouse += n;
        producedItems += n;
    }

    //přesunutí jednotek z planety do lodě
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

    //přidává jednotky dovezené loděmi
    public void AddRecievedItems(int n)
    {
        recievedItems += n;
    }

    //pomocná funkce pro počítání trasy lodě k planetě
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

    //vytváří unikátní barvu z konstantních parametrů tělesa, aby byla pokaždé barva stejná
    private byte[] GetUniqueColorValue()
    {
        int nl = name.Length;
        double t;
        if (type.Equals("planet")) t = 1;
        else if (type.Equals("moon")) t = 1.5;
        else t = 2;

        return [
            (byte)((100 * angularSpeed * nl % 100 + 32) * t),
            (byte)((100 * orbitRadius * size % 100 + 16) * t),
            (byte)((angle * nl + warehouse) * t)
        ];
    }

    //mění max. kapacitu planety
    public void ChangeWarehouseMax(double val)
    {
        warehouseMax *= val;

        if (Math.Floor(warehouseMax) == 0)
            warehouseMax /= val;
    }

    //mění minimální poč. jednotek vyprodukovaných za 1 den
    public void ChangeProdMin(double val)
    {
        prodMin *= val;

        if (Math.Floor(prodMin) == 0)
            prodMin /= val;
        if ((int)prodMin >= (int)prodMax)
            prodMin = prodMax - 1;
    }

    //mění maximální poč. jednotek vyprodukovaných za 1 den
    public void ChangeProdMax(double val)
    {
        prodMax *= val;

        if ((int)prodMax <= (int)prodMin)
            prodMax = prodMin + 1;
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