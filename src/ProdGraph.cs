using System;
using System.Collections.Generic;
using Avalonia.Media;

namespace SpaceTraffic;

public class ProdGraph
{
    private AstroBody ab;   //vesmírné těleso zobrazované na grafu
    private DateTime beginDate; //den, od kterého graf ukazuje data
    private List<int> whCount = []; //list všech zaznamenaných počtů produktů za jednotlivé dny
    private Geometry? closeBtn;

    public ProdGraph(AstroBody astroBody, DateTime beginDate)
    {
        this.ab = astroBody;
        this.beginDate = beginDate;
        this.whCount.Add(ab.GetWarehouse());
    }

    public void SetCloseBtn(Geometry closeBtn)
    {
        this.closeBtn = closeBtn;
    }

    public Geometry? GetCloseBtn()
    {
        return closeBtn;
    }

    //vrací jméno vesmírného tělesa
    public string GetBodyName()
    {
        return ab.GetName();
    }

    //přidává momentální hodnotu skladu do listu
    public void AddWarehouse()
    {
        whCount.Add(ab.GetWarehouse());
    }

    public override string ToString()
    {
        string str = "";

        for (int i = 0; i < whCount.Count; i++)
        {
            str += "(" + beginDate.AddDays(i).GetDateTimeFormats()[0] + ": " + whCount[i] + ")";
        }

        return str;
    }
}