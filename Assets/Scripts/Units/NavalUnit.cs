using System.Collections.Generic;
using UnityEngine;

public enum NavalUnitType
{
    Caravel,
    Merchantman,
    Galleon,
    Privateer,
    Frigate,
    ManOWar
}

public class NavalUnit : Unit
{
    [SerializeField]
    private NavalUnitType navalUnitType;
    public NavalUnitType NavalUnitType { get { return navalUnitType; } set { navalUnitType = value; } }

    [SerializeField]
    private bool armed = false;
    public bool Armed { get { return armed; } }

    [SerializeField]
    private int cargoHoldNum;
    public int CargoHoldNum { get { return cargoHoldNum; } }

    public int UsedSlots => cargoList.Count + passengers.Count;
    public int FreeSlots => Mathf.Max(0, cargoHoldNum - UsedSlots);
    public bool HasFreeSlot => FreeSlots > 0;

    [SerializeField]
    private List<LandUnit> passengers = new List<LandUnit>();
    public List<LandUnit> Passengers { get { return passengers; } set { passengers = value; } }

    [SerializeField]
    private GameObject passengerParent;
    public GameObject PassengerParent { get { return passengerParent; } }

    [SerializeField]
    private List<Cargo> cargoList = new List<Cargo>();
    public List<Cargo> CargoList { get { return cargoList; } set { cargoList = value; } }

    public void UnitInit(GameManager gameMgr, Faction fact, NavalUnitData data)
    {
        base.gameMgr = gameMgr;
        faction = fact;
        flagSprite.sprite = fact.ShieldIcon;

        unitName = data.unitName;
        int navalBonus = fact != null ? NationBonusService.GetNavalMovementBonus(fact.Nation) : 0;
        movePointMax = data.movePointMax + navalBonus;
        movePoint = movePointMax;
        strength = data.strength;
        visualRange = data.visualRange;
        unitSprite.sprite = data.shipIcon;

        navalUnitType = data.navalUnitType;
        armed = data.armed;
        cargoHoldNum = data.cargoHoldNum;
    }

    public override void PrepareMoveToHex(Hex targetHex) //Begin to move by RC or AI auto movement
    {
        base.PrepareMoveToHex(targetHex);

        if (faction == gameMgr.PlayerFaction && targetHex != null && targetHex.HexType == HexType.Ocean)
            AudioManager.Play(SfxId.Sail, 0.55f);

        if (targetHex.HexType != HexType.Ocean)
        {
            if (targetHex.HasTown)
            {
                if (targetHex.Town.Faction != gameMgr.PlayerFaction)
                    StayOnHex(curHex);
            }
            else //No Town
                StayOnHex(curHex);
        }
    }

    public override void StayOnHex(Hex hex)
    {
        base.StayOnHex(hex);

        foreach (LandUnit passenger in passengers)
        {
            //Remove passenger from old ocean hex
            passenger.CurHex.UnitsInHex.Remove(passenger);
            //Add passenger to new ocean hex
            hex.UnitsInHex.Add(passenger);

            passenger.CurHex = hex;
            passenger.CurPos = hex.Pos;
        }

        gameMgr.CheckUnmetFaction(this);

        gameMgr.CheckShipToEurope();

        if (faction == gameMgr.PlayerFaction)
            gameMgr.CheckIfFoundNewLand(hex);

        if (destinationHex != null)
            CheckMoveToDestination();
    }

    public bool CanMergeCargo(int productId)
    {
        for (int i = 0; i < cargoList.Count; i++)
        {
            if (cargoList[i].ProductID == productId && cargoList[i].Quantity < 100)
                return true;
        }
        return false;
    }

    public bool CanLoadCargo(int productId, int quantity)
    {
        if (quantity <= 0)
            return false;
        return HasFreeSlot || CanMergeCargo(productId);
    }

    public int AddCargo(int id, Cargo newCargo)
    {
        if (newCargo == null || newCargo.Quantity <= 0)
            return 0;

        // First try to merge into an existing matching cargo slot if targeted or partial
        if (id >= 0 && id < cargoList.Count && cargoList[id].ProductID == newCargo.ProductID && cargoList[id].Quantity < 100)
        {
            int space = 100 - cargoList[id].Quantity;
            int added = Mathf.Min(space, newCargo.Quantity);
            cargoList[id].Quantity += added;
            return newCargo.Quantity - added;
        }

        // Check unified capacity: BOTH cargo slots AND passenger slots count against cargoHoldNum
        if (HasFreeSlot)
        {
            int added = Mathf.Min(100, newCargo.Quantity);
            cargoList.Add(new Cargo(newCargo.ProductID, added));
            return newCargo.Quantity - added;
        }

        // No free slot left: check any partial matching stack
        for (int i = 0; i < cargoList.Count; i++)
        {
            if (cargoList[i].ProductID == newCargo.ProductID && cargoList[i].Quantity < 100)
            {
                int space = 100 - cargoList[i].Quantity;
                int added = Mathf.Min(space, newCargo.Quantity);
                cargoList[i].Quantity += added;
                return newCargo.Quantity - added;
            }
        }

        return newCargo.Quantity;
    }

    public void ApplyCargoLossFraction(float fraction)
    {
        if (fraction <= 0f || cargoList.Count == 0)
            return;

        int idx = cargoList.Count - 1;
        int lost = Mathf.Max(1, Mathf.RoundToInt(cargoList[idx].Quantity * fraction));
        cargoList[idx].Quantity = Mathf.Max(0, cargoList[idx].Quantity - lost);
        if (cargoList[idx].Quantity == 0)
            cargoList.RemoveAt(idx);
    }
}
