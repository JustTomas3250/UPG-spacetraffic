using System;
using System.Collections.Generic;
using System.Globalization;

namespace SpaceTraffic;

public class Destinations
{
    private int[][] matrix;                 //matrix of all destination probabilities (row = 1 AstroBody, column = 1 other AstroBody)
    private List<AstroBody> bodies = [];    //list of bodies in order for matrix

    public Destinations(int bodiesCount)
    {
        matrix = new int[bodiesCount][];
        for (int i = 0; i < bodiesCount; i++)
        {
            matrix[i] = new int[bodiesCount];
        }
    }

    public void SetDestination(AstroBody fromAB, AstroBody toAB, int probability)   //setting each destination according to scenario
    {
        int from = -1;
        int to = -1;
        for (int i = 0; i < bodies.Count; i++)
        {
            if (fromAB.GetName().Equals(bodies[i].GetName()))
            {
                from = i;
            }
            if (toAB.GetName().Equals(bodies[i].GetName()))
            {
                to = i;
            }
        }
        if (from == -1)
        {
            bodies.Add(fromAB);
            from = bodies.Count - 1;
        }
        if (to == -1)
        {
            bodies.Add(toAB);
            to = bodies.Count - 1;
        }

        matrix[from][to] = probability;
    }

    public AstroBody GetDestination(AstroBody start)    //getting random destination according to probabilities
    {
        int i = bodies.IndexOf(start);

        int r = new Random().Next(1, 101);

        int sum = 0;
        for (int j = 0; j < matrix[i].Length; j++)
        {
            sum += matrix[i][j];

            if (r <= sum)
                return bodies[j];
        }

        throw new Exception("Destination probability sum does not equal to 100");
    }

    public override string ToString()
    {
        string str = "\t";

        for (int i = 0; i < bodies.Count; i++)
        {
            str += bodies[i].GetName() + "\t";
        }
        str += "\n";

        for (int i = 0; i < bodies.Count; i++)
        {
            str += bodies[i].GetName() + "\t";
            for (int j = 0; j < bodies.Count; j++)
            {
                str += matrix[i][j] + "\t";
            }
            str += "\n";
        }

        return str;
    }
}