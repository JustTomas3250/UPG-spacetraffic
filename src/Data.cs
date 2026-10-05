using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace SpaceTraffic;

public class Data
{
    public string fileName;
    private List<AstroBody> bodies = [];
    private Destinations destinations;
    private double maxOrbitRadius;

    public Data(string fileName)
    {
        this.fileName = fileName;
        maxOrbitRadius = 0;
    }

    public List<AstroBody> GetBodies()
    {
        return bodies;
    }

    public Destinations GetDestinations()
    {
        return destinations;
    }

    public double GetMaxOrbitRadius()
    {
        return maxOrbitRadius;
    }

    public void ReadData()
    {
        StreamReader f = new(fileName);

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

        double orbitRadius = double.Parse(lb[4], CultureInfo.InvariantCulture);
        if (orbitRadius > maxOrbitRadius)
            maxOrbitRadius = orbitRadius;

        bodies.Add(
            new AstroBody(
                lb[0], lb[1], double.Parse(lb[2], CultureInfo.InvariantCulture), 
                orbitRadius, int.Parse(lb[5]),
                double.Parse(lb[6], CultureInfo.InvariantCulture), int.Parse(lb[7]), 
                int.Parse(lb[8]), int.Parse(lb[9])
            )
        );

        if (lb[3] == "-") return;

        foreach (AstroBody b in bodies)
        {
            if (b.GetName().Equals(lb[3]))
            {
                bodies.Last().SetParent(b);
            }
        }
    }

    private void ReadDestinations(string line)
    {
        string[] ld = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        if (ld.Length < 3) throw new Exception("Incorrect data recieved: " + line);

        destinations.SetDestination(ld[0], ld[1], int.Parse(ld[2]));
    }

    private void ReadShips(string line)
    {
        
    }
}