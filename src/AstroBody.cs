namespace SpaceTraffic;

public class AstroBody
{
    private string name;
    private string type;    //star, planet, moon, asteroid
    private double size;
    private AstroBody parent;
    private double orbitRadius;
    private int initialAngle;
    private double angularSpeed;
    private int warehouse, prodMin, prodMax;
    public double x;
    public double y;

    public AstroBody(
        string name, string type, double size, double orbitRadius, int initialAngle, double angularSpeed, 
        int warehouse, int prodMin, int prodMax
    )
    {
        this.name = name;
        this.type = type;
        this.size = size;
        this.orbitRadius = orbitRadius;
        this.initialAngle = initialAngle;
        this.angularSpeed = angularSpeed;
        this.warehouse = warehouse;
        this.prodMin = prodMin;
        this.prodMax = prodMax;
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

    public double GetOrbitRadius()
    {
        return orbitRadius;
    }

    public int GetInitialAngle()
    {
        return initialAngle;
    }

    public void SetParent(AstroBody parent)
    {
        this.parent = parent;
    }

    public void SetPosition(double x, double y)
    {
        this.x = x;
        this.y = y;
    }

    public override string ToString()
    {
        string p = "-";
        if (parent != null)
        {
            p = parent.GetName();
        }

        return "name: " + name + ", type: " + type + ", size: " + size + ", parent: " + p
        + ", orbitRadius: " + orbitRadius + ", initialAngle: " + initialAngle + ", angularSpeed: " 
        + angularSpeed + ", warehouse: " + warehouse + ", prodMin: " + prodMin + ", prodMax" + prodMax;
    }
}