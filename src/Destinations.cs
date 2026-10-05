using System;
using System.Collections.Generic;

namespace SpaceTraffic;

public class Destinations
{
    private int[][] matrix;
    private List<string> bodyNames = [];

    public Destinations(int bodiesCount)
    {
        matrix = new int[bodiesCount][];
        for (int i = 0; i < bodiesCount; i++)
        {
            matrix[i] = new int[bodiesCount];
        }
    }

    public void SetDestination(string fromStr, string toStr, int probability)
    {
        int from = -1;
        int to = -1;
        for (int i = 0; i < bodyNames.Count; i++)
        {
            if (fromStr.Equals(bodyNames[i]))
            {
                from = i;
            }
            if (toStr.Equals(bodyNames[i]))
            {
                to = i;
            }
        }
        if (from == -1)
        {
            bodyNames.Add(fromStr);
            from = bodyNames.Count - 1;
        }
        if (to == -1)
        {
            bodyNames.Add(toStr);
            to = bodyNames.Count - 1;
        }

        matrix[from][to] = probability;
    }

    public override string ToString()
    {
        string str = "\t";

        for (int i = 0; i < bodyNames.Count; i++)
        {
            str += bodyNames[i] + "\t";
        }
        str += "\n";

        for (int i = 0; i < bodyNames.Count; i++)
        {
            str += bodyNames[i] + "\t";
            for (int j = 0; j < bodyNames.Count; j++)
            {
                str += matrix[i][j] + "\t";
            }
            str += "\n";
        }

        return str;
    }
}