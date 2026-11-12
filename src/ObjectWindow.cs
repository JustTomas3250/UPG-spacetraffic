using System;
using System.Collections.Generic;
using Avalonia.Media;

namespace SpaceTraffic;

public class ObjectWindow   //zobrazení okna pro vybrané těleso/loď
{
    private AstroBody? astroBody;   //odkaz na těleso
    private SpaceShip? spaceShip;   //odkaz na loď
    private Geometry? closeBtn; //geometrie tlačítka na zavření okna
    private DateTime beginDate; //datum vybrání lodi (pro začátek grafu)
    private List<int> itemsCount = [];  //list hodnot itemů pro graf

    //konstruktor pro tělesa
    public ObjectWindow(AstroBody astroBody, DateTime beginDate)
    {
        this.astroBody = astroBody;
        this.beginDate = beginDate;
        itemsCount.Add(astroBody.GetWarehouse());
    }

    //konstruktor pro lodě
    public ObjectWindow(SpaceShip spaceShip)
    {
        this.spaceShip = spaceShip;
    }

    public void SetCloseBtn(Geometry closeBtn)
    {
        this.closeBtn = closeBtn;
    }

    public AstroBody GetAstroBody()
    {
        if (astroBody == null) throw new Exception("Non-existent instance AstroBody");

        return astroBody;
    }

    public SpaceShip GetSpaceShip()
    {
        if (spaceShip == null) throw new Exception("Non-existent instance SpaceShip");

        return spaceShip;
    }

    public Geometry? GetCloseBtn()
    {
        return closeBtn;
    }

    public string GetName()
    {
        if (HasAstroBody())
            return GetAstroBody().GetName();

        return GetSpaceShip().GetName();
    }

    public bool HasSpaceShip()
    {
        return spaceShip != null;
    }

    public bool HasAstroBody()
    {
        return astroBody != null;
    }

    //volá se každý den a přidává počet zboží do listu
    public void AddItemsToGraph()
    {
        if (HasSpaceShip())
        {
            
        }
        else
        {
            itemsCount.Add(GetAstroBody().GetWarehouse());
        }
    }
}