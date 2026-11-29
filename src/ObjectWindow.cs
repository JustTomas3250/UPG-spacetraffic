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
    private ObservableCollection<int> itemsCount = [];  //list hodnot jednotek těles pro graf
    private ObservableCollection<string> dateList = []; //list datumů
    private DateTime lastDate;  //pomocná proměnná pro přidání do dateList o den větší datum
    private Geometry? closeBtn; //geometrie tlačítka na zavření okna
    private Geometry? followBtn;    //geometrie tlačítka na pronásledování objektu
    private Geometry? graphButton;  //geometrie tlačítka na přepnutí mezi relativním/absolutním grafem
    public List<Geometry[]> paramsBtns = [];    //List tlačítek pro změnu parametrů
    private ObservableCollection<int?>[] itemsShip = [[], [], []];  //list hodnot jednotek lodí pro graf
    private ObservableCollection<int?>[] itemsShipRel = [[], [], []];   //relativní list jednotek lodí
    private int shipAction; //0 - onRoute, 1 - loading, 2 - unloading. Pro správné řazení do itemsShip pole listů
    public bool showRelativeGraph;  //toggle pro zobrazení relativního/absolutního grafu

    //konstruktor pro tělesa
    public ObjectWindow(AstroBody astroBody, DateTime beginDate)
    {
        this.astroBody = astroBody;
        lastDate = beginDate;
        dateList.Add(lastDate.GetDateTimeFormats()[0]);
        itemsCount.Add(astroBody.GetWarehouse());
    }

    //konstruktor pro lodě
    public ObjectWindow(SpaceShip spaceShip, DateTime beginDate)
    {
        this.spaceShip = spaceShip;
        
        showRelativeGraph = false;
        lastDate = beginDate;
        dateList.Add(lastDate.GetDateTimeFormats()[0]);
        shipAction = SetShipAction();
        AddItemsToGraph();
    }

    public void SetCloseBtn(Geometry closeBtn)
    {
        this.closeBtn = closeBtn;
    }

    public void SetFollowBtn(Geometry followBtn)
    {
        this.followBtn = followBtn;
    }

    public void SetGraphButton(Geometry graphButton)
    {
        this.graphButton = graphButton;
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

    public ObservableCollection<int?> GetItemsShip(int i)
    {
        if (showRelativeGraph)
        {
            return itemsShipRel[i];
        }
        return itemsShip[i];
    }

    public Geometry? GetCloseBtn()
    {
        return closeBtn;
    }

    public Geometry? GetFollowBtn()
    {
        return followBtn;
    }

    public Geometry? GetGraphButton()
    {
        return graphButton;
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

    //volá se každý den a přidává počet zboží do listu (společně s datumem)
    public void AddItemsToGraph()
    {
        if (HasSpaceShip())
        {
            for (int i = 0; i < 3; i++)
            {
                if (shipAction == i || SetShipAction() == i)
                {
                    itemsShip[i].Add(GetSpaceShip().GetItems());
                    itemsShipRel[i].Add((int)Math.Round(GetSpaceShip().GetItems() / (double)GetSpaceShip().GetCapacity() * 100));
                }
                else
                {
                    itemsShip[i].Add(null);
                    itemsShipRel[i].Add(null);
                }
            }

            shipAction = SetShipAction();
        }
        else
        {
            itemsCount.Add(GetAstroBody().GetWarehouse());
        }

        dateList.Add(lastDate.AddDays(1).GetDateTimeFormats()[0]);
        lastDate = lastDate.AddDays(1);
    }

    //zjišťuje, zda je loď na cestě, vykládá, či nakládá
    private int SetShipAction()
    {
        if (!GetSpaceShip().docked || (GetSpaceShip().loading && GetSpaceShip().sendShip)) 
            return 0;
        if (GetSpaceShip().loading) 
            return 1;
        return 2;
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