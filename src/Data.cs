using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace SpaceTraffic;

public class Data(string fileName)
{
    public string fileName = fileName;
    private List<AstroBody> bodies = [];
    private Destinations destinations = null!;
    private List<SpaceShip> spaceShips = [];
    private double maxOrbitRadius = 0;
    private double minBodySize = double.MaxValue;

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

    public double GetMinBodySize()
    {
        return minBodySize;
    }

    public void ReadData()
    {
        StreamReader f;
        try
        {
            f = new(fileName);
        }
        catch (IOException e)
        {
            Console.WriteLine(e);
            return;
        }

        string? line;
        int curr = 0;
        bool firstDest = true;

        while ((line = f.ReadLine()) != null)
        {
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

    private void ReadAstroBodies(string line)
    {
        string[] lb = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        if (lb.Length < 10) throw new Exception("Incorrect data recieved: " + line);

        double size = double.Parse(lb[2], CultureInfo.InvariantCulture);
        double orbitRadius = double.Parse(lb[4], CultureInfo.InvariantCulture);

        AstroBody currBody = new(
                                lb[0], lb[1], size, orbitRadius, double.Parse(lb[5], CultureInfo.InvariantCulture),
                                double.Parse(lb[6], CultureInfo.InvariantCulture), int.Parse(lb[7]), int.Parse(lb[8]), 
                                int.Parse(lb[9])
                            );

        bodies.Add(currBody);

        if (size < minBodySize)
            minBodySize = size;

        if (lb[3] == "-") return;

        foreach (AstroBody b in bodies)
        {
            if (b.GetName().Equals(lb[3]))
            {
                currBody.SetParent(b);
                break;
            }
        }

        double distanceFromCenter = currBody.GetWholeOrbitRadius() + currBody.GetParent().GetDistanceFromCenter();
        
        currBody.SetDistanceFromCenter(distanceFromCenter);

        if (distanceFromCenter + currBody.GetSize() > maxOrbitRadius)
            maxOrbitRadius = distanceFromCenter + currBody.GetSize();
    }

    private void ReadDestinations(string line)
    {
        string[] ld = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        if (ld.Length < 3) throw new Exception("Incorrect data recieved: " + line);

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

        if (from == null || to == null) Console.WriteLine("Error on line: " + line);

        destinations.SetDestination(from, to, int.Parse(ld[2]));
    }

    private void ReadShips(string line)
    {
        string[] ls = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        if (ls.Length < 7) throw new Exception("Incorrect data recieved: " + line);

        AstroBody? body = null;

        foreach (AstroBody b in bodies)
        {
            if (b.GetName().Equals(ls[2]))
            {
                body = b;
                break;
            }
        }

        if (body == null)
        {
            throw new Exception("Incorrect spaceShip start: " + body);
        }

        spaceShips.Add(
            new SpaceShip(
                ls[0], double.Parse(ls[1], CultureInfo.InvariantCulture), body, 
                int.Parse(ls[3]), int.Parse(ls[4]), ls[5], int.Parse(ls[6]), destinations
            )
        );
    }
}