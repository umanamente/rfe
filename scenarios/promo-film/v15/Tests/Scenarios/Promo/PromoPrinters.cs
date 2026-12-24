using System.Collections;
using HarmonyLib;
using ProjectRimFactory;
using ProjectRimFactory.Common;
using ProjectRimFactory.Industry.Machines;
using ProjectRimFactory.SAL3.Things.Assemblers;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimFactory.MachineTests;

public sealed partial class MachineTests
{
    /// <summary>Thornsworth's art machines print sculptures of every size, and one of them prints the legendary Pegasus.</summary>
    private sealed partial class PromoFactory
    {
        private const string Pegasus = "ThornsworthMemorial";

        private sealed class Printer
        {
            internal Building_ProgrammableAssembler Machine;
            internal string Material;
            internal float From, Length, Done;
            internal object Order;
            internal int Completed = -1;
        }

        private readonly List<Printer> printers = [];
        private static Building_ProgrammableAssembler muse;

        /// <summary>The machine prints one sculpture after another. The first one starts at the given second of the film.</summary>
        private void Order(Building machine,string material,float from,float length)
        {
            var printer = (Building_ProgrammableAssembler)machine;
            var bill = printer.BillStack.Bills[^1];
            bill.suspended = true;
            bill.ingredientFilter.SetDisallowAll();
            bill.ingredientFilter.SetAllow(ThingDef.Named(material),true);
            printers.Add(new() { Machine = printer,Material = material,From = from,Length = length });
        }

        private static readonly System.Reflection.FieldInfo Completed = AccessTools.Field(typeof(CompIndustrialDisplay),"completed"),
            Reveal = AccessTools.Field(typeof(CompIndustrialDisplay),"reveal"),
            Plan = AccessTools.Field(typeof(CompIndustrialDisplay),"print");

        /// <summary>A sculpture takes hours. Here it takes seconds, and the finished piece stays in the machine a little longer.</summary>
        private void Print()
        {
            foreach (var printer in printers)
            {
                if (clock < printer.From - 5) continue;
                var machine = printer.Machine;
                if (ready.Add("printer " + machine.thingIDNumber))
                {
                    Stock(printer.Material,printer.Material == "Gold" ? 2000 : 600);
                    machine.BillStack.Bills[^1].suspended = false;
                }
                // Loose goods of the hall would lie on the machine.
                foreach (var cell in machine.OccupiedRect())
                    foreach (var thing in cell.GetThingList(Map).Where(t => t.def.category == ThingCategory.Item).ToArray()) thing.Destroy();
                var display = machine.GetComp<CompIndustrialDisplay>();
                bool legend = machine == muse;
                // Without a preview the machine prints under frosted glass. The Pegasus stays a surprise until it is ready.
                if (legend)
                {
                    var plan = Plan.GetValue(display);
                    AccessTools.Method(plan.GetType(),"Clear").Invoke(plan,null);
                }
                int completed = (int)Completed.GetValue(display);
                if (completed >= 0 && completed != printer.Completed)
                {
                    printer.Completed = completed;
                    printer.Done = clock;
                    Report($"{machine.def.defName} at {machine.Position - Origin} finished at {clock:F1} s");
                }
                float shown = clock - printer.Done;
                if (completed >= 0 && (legend || shown < 1.6f)) Reveal.SetValue(display,Mathf.Min(.5f,shown * .3f));
                var order = CurrentOrder.GetValue(machine);
                if (order == null) continue;
                if (order != printer.Order)
                {
                    if (printer.Order != null) printer.From = clock;
                    printer.Order = order;
                }
                float total = (float)AccessTools.Field(order.GetType(),"WorkTotal").GetValue(order);
                AccessTools.Field(order.GetType(),"WorkLeft").SetValue(order,
                    Mathf.Max(1,total * (1 - Mathf.Clamp01((clock - printer.From) / printer.Length))));
            }
        }

        /// <summary>In the mod a masterwork becomes a legendary piece by chance. In the film the choice falls on the Pegasus, and only once.</summary>
        private static bool Destined(object __instance,Thing item,ref bool __result)
        {
            __result = false;
            var editions = (IList)AccessTools.Field(typeof(PRFGameComponent),"editions").GetValue(__instance);
            if (AccessTools.Field(typeof(Building_ProgrammableAssembler),"producing").GetValue(null) != muse || editions.Count > 0) return false;
            var type = AccessTools.TypeByName("ProjectRimFactory.MemorialEdition");
            var edition = Activator.CreateInstance(type,true);
            AccessTools.Field(type,"id").SetValue(edition,Pegasus);
            AccessTools.Field(type,"thingId").SetValue(edition,item.thingIDNumber);
            editions.Add(edition);
            item.TryGetComp<CompQuality>().SetQuality(QualityCategory.Legendary,ArtGenerationContext.Colony);
            var design = ProjectRimFactory_ModComponent.availableSpecialSculptures.Find(s => s.id == Pegasus);
            AccessTools.Method(typeof(SpecialSculpture),"ApplyGraphic").Invoke(design,[item]);
            __result = true;
            return false;
        }
    }
}
