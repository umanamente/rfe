using RimWorld;
using UnityEngine;
using Verse;

namespace Web;

/// <summary>A colonist on foot, drawn from three sides.</summary>
internal abstract class Walker : Pawn
{
    internal static T Make<T>(string look, IntVec3 at, Map map) where T : Walker
    {
        var def = new ThingDef { defName = look, label = look, category = ThingCategory.Pawn, thingClass = typeof(T), altitudeLayer = AltitudeLayer.Pawn, graphicData = new() { texPath = "Site/People/" + look }, race = new() { bodySize = 1, drawSize = new(1.75f, 1.75f), speed = 2.6f } };
        return (T)GenSpawn.Spawn(ThingMaker.MakeThing(def), at, map);
    }
    /// <summary>One more moment on the way. False when there is nowhere to go.</summary>
    protected bool Walk()
    {
        if (!pather.MovingNow) return false;
        var step = pather.nextCell - Position;
        Rotation = step.x != 0 ? step.x > 0 ? Rot4.East : Rot4.West : step.z > 0 ? Rot4.North : Rot4.South;
        pather.Fly();
        pather.Progress = pather.MovingNow ? .5f : 1;
        return true;
    }
    public override Vector3 DrawPos
    {
        get
        {
            var at = pather.MovingNow ? Vector3.Lerp(Position.ToVector3Shifted(), pather.nextCell.ToVector3Shifted(), pather.MovePercentage) : Position.ToVector3Shifted();
            at.z += .25f;
            at.y = AltitudeLayer.Pawn.AltitudeFor() + (1 - at.z / 200) * .3f;
            return at;
        }
    }
}
