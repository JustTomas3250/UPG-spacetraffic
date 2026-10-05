using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace SpaceTraffic;

public class Data
{
    private string fileName;
    private List<AstroBody> bodies = new List<AstroBody>(); 

    public List<AstroBody> GetBodies()
    {
        return bodies;
    }

    public Data(string fileName)
    {
        this.fileName = fileName;
    }

    public void ReadData()
    {
        StreamReader f = new(fileName);

        string? line;
        int curr = 0;
        while ((line = f.ReadLine()) != null)
        {
            if (line.StartsWith('#')) continue;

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

            if (curr == 1)
            {
                string[] lb = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);

                if (lb.Length < 10) throw new Exception("Incorrect data recieved");

                bodies.Add(
                    new AstroBody(
                        lb[0], lb[1], double.Parse(lb[2], CultureInfo.InvariantCulture), 
                        double.Parse(lb[4], CultureInfo.InvariantCulture), int.Parse(lb[5]),
                        double.Parse(lb[6], CultureInfo.InvariantCulture), int.Parse(lb[7]), 
                        int.Parse(lb[8]), int.Parse(lb[9])
                    )
                );

                if (lb[3] == "-") continue;

                foreach (AstroBody b in bodies)
                {
                    if (b.GetName().Equals(lb[3]))
                    {
                        bodies.Last().SetParent(b);
                    }
                }
            }
        }
        
        f.Close();
    }
}