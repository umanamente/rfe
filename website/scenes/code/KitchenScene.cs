using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.AutoMachineTool;
using ProjectRimFactory.Common;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>A canteen kitchen. One belt brings raw food to three cookers, another one takes the meals to the tables.</summary>
internal sealed class KitchenScene() : Scene(28, 14)
{
    private static readonly string[] Food = ["Rice", "Meat", "Berries"];
    private readonly List<Building_ProgrammableAssembler> cookers = new();
    private Building_BeltConveyor end, rest;
    private bool power = true, feed = true, take = true;
    private float speed;
    private int next;

    internal override void Build()
    {
        Fill(new(0, 0, 28, 14), White);
        Fill(new(0, 2, 28, 3), Concrete);
        Fill(new(0, 9, 28, 4), Concrete);
        Fill(new(3, 5, 23, 4), Dark);
        Walls(new(0, 13, 28, 1));
        rest = Belt(0, 3, 27, 3);
        end = Belt(5, 9, 27, 9);
        Belt(5, 6, 5, 8);
        // Work and ingredients are those of the game.
        var paste = Recipe("MakeNutrientPaste", 200, "MealNutrientPaste", 1, ("Rice", 6));
        var simple = Recipe("CookMealSimple", 300, "MealSimple", 1, ("Rice", 10));
        var fine = Recipe("CookMealFine", 450, "MealFine", 1, ("Meat", 5), ("Berries", 5));
        var lavish = Recipe("CookMealLavish", 800, "MealLavish", 1, ("Meat", 10), ("Berries", 10));
        cookers.Add(Machine("PRF_SelfCookerI", 5, 4, new(5, 0, 6), paste, simple));
        cookers.Add(Machine("PRF_SelfCookerII", 13, 5, new(13, 0, 7), paste, simple, fine));
        cookers.Add(Machine("PRF_SelfCookerIII", 21, 5, new(21, 0, 7), paste, simple, fine, lavish));
        Belt(13, 7, 13, 8);
        Belt(21, 7, 21, 8);
        Decor("Rack", 2.4f, 11.6f, 3.6f, 1.8f);
        Decor("Cabinet", 5.6f, 11.7f, 1.7f, 1.7f);
        Decor("Stove", 10, 11.4f, 4.4f, 1.5f);
        Decor("Barrels", 13.6f, 11.4f, 1.6f, 1.6f);
        Decor("Rack", 17, 11.6f, 3.6f, 1.8f);
        Decor("Crates", 20.2f, 11.3f, 2, 1.8f);
        Decor("Table", 24.2f, 11.2f, 3, 2);
        Decor("Barrels", 1.6f, 6.2f, 1.5f, 1.5f);
        Decor("Crates", 9.6f, 6.4f, 1.7f, 1.5f);
        Decor("Cabinet", 17.4f, 6.3f, 1.5f, 1.5f);
        Decor("Barrels", 25.4f, 6.3f, 1.5f, 1.5f);
        Decor("Crates", 4.4f, 1.1f, 1.8f, 1.6f);
        Decor("Barrels", 15.8f, 1.1f, 1.5f, 1.5f);
        Menu(0);
        Apply();
    }
    // Each cooker takes the best meal that it knows, or paste for everybody.
    private void Menu(int menu)
    {
        foreach (var cooker in cookers)
        {
            var bills = cooker.BillStack.Bills;
            foreach (var bill in bills) bill.suspended = bill != (menu == 0 ? bills[^1] : bills[menu - 1]);
        }
    }
    private void Apply()
    {
        foreach (var c in cookers) c.GetComp<CompPowerTrader>().PowerOn = power;
        var setting = cookers[2].GetComp<CompPowerWorkSetting>();
        setting.SupplyPowerForSpeed = speed * setting.MaxPowerForSpeed;
    }
    internal override void Tick()
    {
        if (take) end.GetThingBy()?.Destroy();
        rest.GetThingBy()?.Destroy();
        if (feed && Now % 45 == 0 && Send(0, 3, Food[next % 3], 10)) next++;
    }
    internal override void Draw()
    {
        base.Draw();
        Frame.Sprite("Site/Scenery/Chute", .1f, 3.5f, AltitudeLayer.MoteOverheadLow.AltitudeFor(), 1.5f, 1.5f, 0, Color.white, 1);
        foreach (var c in cookers) if (c.DisplayPowered) Glow(c, new(.5f, .85f, .9f), .28f);
    }
    internal override void Set(string name, float value)
    {
        switch (name)
        {
            case "power": power = value > 0; break;
            case "feed": feed = value > 0; break;
            case "take": take = value > 0; break;
            case "menu": Menu((int)value); break;
            case "speed": speed = value; break;
        }
        Apply();
    }
    internal override IEnumerable<(string, float)> State()
    {
        yield return ("busy", cookers.Count(c => c.DisplayPowered && c.DisplayOrder != null));
        yield return ("meals", cookers.Sum(c => c.Finished));
        yield return ("queue", cookers.Sum(c => c.GetThingQueue().Count));
        yield return ("watts", power ? -cookers.Sum(c => c.GetComp<CompPowerTrader>().PowerOutput) : 0);
    }
}
