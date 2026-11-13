using System;
using System.Collections.Generic;
using Avalonia.Media;
using Avalonia;

namespace SpaceTraffic;

public class ObjectWindow   //zobrazení okna pro vybrané těleso/loď
{
    private AstroBody? astroBody;   //odkaz na těleso
    private SpaceShip? spaceShip;   //odkaz na loď
    private DateTime beginDate; //datum vybrání lodi (pro začátek grafu)
    private List<int> itemsCount = [];  //list hodnot itemů pro graf
    private Geometry? closeBtn; //geometrie tlačítka na zavření okna
    private Geometry? followBtn;    //geometrie tlačítka na pronásledování objektu
    public List<Geometry[]> paramsBtns = [];    //List tlačítek pro změnu parametrů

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

    public void SetFollowBtn(Geometry followBtn)
    {
        this.followBtn = followBtn;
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

    public Geometry? GetFollowBtn()
    {
        return followBtn;
    }

    public string GetName()
    {
        if (HasAstroBody())
            return GetAstroBody().GetName();

        return GetSpaceShip().GetName();
    }

    public Point GetPosition()
    {
        if (HasAstroBody())
            return GetAstroBody().pos;
        
        return GetSpaceShip().pos;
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

    //změna některého parametru
    public void ChangeParam(int index, double val)
    {
        if (HasSpaceShip())
        {
            switch (index)
            {
                case 0: GetSpaceShip().ChangeSpeed(val); break;
                case 1: GetSpaceShip().ChangeCapacity(val); break;
                case 2: GetSpaceShip().ChangeTranferSpeed(val); break;
            }
        }
    }
}