using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia;

namespace SpaceTraffic;

public class ObjectWindow   //zobrazení okna pro vybrané těleso/loď
{
    private AstroBody? astroBody;   //odkaz na těleso
    private SpaceShip? spaceShip;   //odkaz na loď
    private ObservableCollection<int> itemsCount = [];  //list hodnot itemů pro graf
    private ObservableCollection<string> dateList = [];
    private DateTime lastDate;
    private Geometry? closeBtn; //geometrie tlačítka na zavření okna
    private Geometry? followBtn;    //geometrie tlačítka na pronásledování objektu
    public List<Geometry[]> paramsBtns = [];    //List tlačítek pro změnu parametrů
    public bool toggleGraphParams;

    //konstruktor pro tělesa
    public ObjectWindow(AstroBody astroBody, DateTime beginDate)
    {
        this.astroBody = astroBody;
        lastDate = beginDate;
        dateList.Add(lastDate.GetDateTimeFormats()[0]);
        itemsCount.Add(astroBody.GetWarehouse());
    }

    //konstruktor pro lodě
    public ObjectWindow(SpaceShip spaceShip)
    {
        this.spaceShip = spaceShip;
        
        toggleGraphParams = true;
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

    public ObservableCollection<int> GetItemsCount()
    {
        return itemsCount;
    }

    public ObservableCollection<string> GetDateTimes()
    {
        return dateList;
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

        dateList.Add(lastDate.AddDays(1).GetDateTimeFormats()[0]);
        lastDate = lastDate.AddDays(1);
    }

    //změna některého parametru
    public void ChangeParam(int index, int val)
    {
        double incVal = val == 1 ? Math.Sqrt(2) : 1 / Math.Sqrt(2);
        if (HasSpaceShip())
        {
            switch (index)
            {
                case 0: GetSpaceShip().ChangeSpeed(incVal); break;
                case 1: GetSpaceShip().ChangeCapacity(incVal); break;
                case 2: GetSpaceShip().ChangeTranferSpeed(incVal); break;
                case 3: GetSpaceShip().ChangeStrategy(val); break;
                case 4: GetSpaceShip().ChangeMaxLoadTime(val); break;
            }
        }
        else
        {
            switch (index)
            {
                case 0: GetAstroBody().ChangeWarehouseMax(incVal); break;
                case 1: GetAstroBody().ChangeProdMin(incVal); break;
                case 2: GetAstroBody().ChangeProdMax(incVal); break;
            }
        }
    }
}