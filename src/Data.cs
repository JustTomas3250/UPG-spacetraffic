using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace SpaceTraffic;

public class Data(string fileName)
{
    public string fileName = fileName;  //jméno souboru
    private List<AstroBody> bodies = [];    //list všech vesmírných těles
    private Destinations destinations = null!;  //odkaz na instanci destinací
    private List<SpaceShip> spaceShips = [];    //list všech lodí
    private double maxOrbitRadius = 0;  //maximální orbitální poloměr pro přepočtení velikosti objeků, aby se vešly do okna aplikace
    private int lineNum = 0;    //projížděný řádek scénáře pro lepší error zprávy
    private readonly string[] types = ["star", "planet", "asteroid", "moon"];   //list všech možných typů vesmírných těles
    private readonly string[] strategies = ["FULL", "IMMEDIATE", "MAX_LOADTIME"];   //list všech možných stretegií lodí
    private double totSpeed = 0;    //výpočet průměrů rychlostí lodí (pro vzhled lodí)
    private int totCapacity = 0;    //výpočet průměru kapacit lodí (pro vzhled)

    public List<AstroBody> GetBodies()
    {
        return bodies;
    }

    public Destinations GetDestinations()
    {
        return destinations;
    }

    public List<SpaceShip> GetSpaceShips()
    {
        return spaceShips;
    }

    public double GetMaxOrbitRadius()
    {
        return maxOrbitRadius;
    }

    //zpracovává data ze scénáře
    public void ReadData()
    {
        StreamReader f;
        try
        {
            f = new(fileName);
        }
        catch (IOException)
        {
            throw;
        }

        string? line;
        int curr = 0;
        bool firstDest = true;

        while ((line = f.ReadLine()) != null)
        {
            lineNum++;

            if (line.StartsWith('#') || line.Trim().Equals("")) continue;

            if (line.ToLower().Trim().Equals("[bodies]"))
            {
                curr = 1;
                continue;
            }
            else if (line.ToLower().Trim().Equals("[destinations]"))
            {
                curr = 2;
                continue;
            }
            else if (line.ToLower().Trim().Equals("[ships]"))
            {
                curr = 3;
                continue;
            }

            switch (curr)
            {
                case 1: 
                    ReadAstroBodies(line); 
                    break;
                case 2:
                    if (firstDest)
                    {
                        destinations = new Destinations(bodies.Count);
                        firstDest = false;
                    }
                    ReadDestinations(line); 
                    break;
                case 3: ReadShips(line); break;
            }
        }
        
        f.Close();
    }

    //vytváří instance vesmírných těles
    private void ReadAstroBodies(string line)
    {
        string[] lb = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        if (lb.Length < 10) throw new Exception("Too few values on line " + lineNum + ". Expected 10 values, instead of " + lb.Length);

        string name = lb[0];

        string type = lb[1];
        bool istype = false;
        foreach (string t in types)
        {
            if (type.Equals(t))
            {
                istype = true;
                break;
            }
        }
        if (!istype) throw new Exception("Body type '" + type + "' is not supported on line " + lineNum);

        double size, orbitRadius, initialAngle, angularSpeed;
        int warehouse, prodMin, prodMax;
        try
        {
            size = double.Parse(lb[2], CultureInfo.InvariantCulture);
            orbitRadius = double.Parse(lb[4], CultureInfo.InvariantCulture);
            initialAngle = double.Parse(lb[5], CultureInfo.InvariantCulture);
            angularSpeed = double.Parse(lb[6], CultureInfo.InvariantCulture);
            warehouse = int.Parse(lb[7]);
            prodMin = int.Parse(lb[8]);
            prodMax = int.Parse(lb[9]);
        }
        catch (Exception e)
        {
            throw new Exception(e.Message[..^1] + " on line " + lineNum);
        }

        string parent = lb[3];

        AstroBody currBody = new(name, type, size, orbitRadius, initialAngle, angularSpeed, warehouse, prodMin, prodMax);

        bodies.Add(currBody);

        if (parent == "-") return;

        foreach (AstroBody b in bodies)
        {
            if (b.GetName().Equals(parent))
            {
                currBody.SetParent(b);
                break;
            }
        }

        if (currBody.GetParent() == null) throw new Exception("non-existent parent: '" + parent + "' on line " + lineNum);

        double distanceFromCenter = currBody.GetWholeOrbitRadius() + currBody.GetParent().GetDistanceFromCenter();
        
        currBody.SetDistanceFromCenter(distanceFromCenter);

        if (distanceFromCenter + currBody.GetSize() > maxOrbitRadius)
            maxOrbitRadius = distanceFromCenter + currBody.GetSize();
    }

    //přidává destinace
    private void ReadDestinations(string line)
    {
        string[] ld = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        if (ld.Length < 3) throw new Exception("Too few values on line " + lineNum + ". Expected 3 values, instead of " + ld.Length);

        AstroBody from = null!;
        AstroBody to = null!;

        foreach (AstroBody b in bodies)
        {
            if (ld[0].Equals(b.GetName()))
            {
                from = b;
            }
            if (ld[1].Equals(b.GetName()))
            {
                to = b;
            }
        }

        if (from == null || to == null) throw new Exception("Non-existent destination on line " + lineNum);

        int probability;
        try
        {
            probability = int.Parse(ld[2]);
        }
        catch (Exception e)
        {
            throw new Exception(e.Message[..^1] + " on line " + lineNum);
        }

        destinations.SetDestination(from, to, probability);
    }

    //vytváří instance lodí
    private void ReadShips(string line)
    {
        string[] ls = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        if (ls.Length < 7) throw new Exception("Too few values on line " + lineNum + ". Expected 7 values, instead of " + ls.Length);

        AstroBody? body = null;
        string start = ls[2];

        foreach (AstroBody b in bodies)
        {
            if (b.GetName().Equals(start))
            {
                body = b;
                break;
            }
        }

        if (body == null)
        {
            throw new Exception("Non-existent space ship start: '" + start + "' on line " + lineNum);
        }

        string name = ls[0];

        double speed;
        int capacity, transferSpeed, maxLoadtime;
        try
        {
            speed = double.Parse(ls[1], CultureInfo.InvariantCulture);
            capacity = int.Parse(ls[3]);
            transferSpeed = int.Parse(ls[4]);
            maxLoadtime = int.Parse(ls[6]);
        }
        catch (Exception e)
        {
            throw new Exception(e.Message[..^1] + " on line " + lineNum);
        }

        string strategy = ls[5];
        bool isStrategy = false;
        foreach (string s in strategies)
        {
            if (strategy.Equals(s))
            {
                isStrategy = true;
                break;
            }
        }
        if (!isStrategy) throw new Exception("Strategy '" + strategy + "' is not supported on line " + lineNum);

        spaceShips.Add(
            new SpaceShip(name, speed, body, capacity, transferSpeed, strategy, maxLoadtime, destinations
            )
        );

        totCapacity += capacity;
        totSpeed += speed;
    }

    //každé lodi přidá její vzhled (barva + tvar)
    public void SetShipsVisual()
    {
        double avgSpeed = totSpeed / spaceShips.Count;
        decimal avgCapacity = totCapacity / spaceShips.Count;

        foreach (SpaceShip s in spaceShips)
        {
            int type = 0;
            if (s.GetCapacity() < avgCapacity)
                type = 2;
            if (s.GetSpeed() < avgSpeed)
                type += 1;

            string strat = s.GetStrategy();
            int stratType = 0;

            if (strat.Equals("IMMEDIATE"))
                stratType = 1;
            else if (strat.Equals("MAX_LOADTIME"))
                stratType = 2;

            s.SetShipType(type, stratType);
        }
    }
}