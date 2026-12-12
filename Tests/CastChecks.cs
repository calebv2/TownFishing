using System;
using TownFishing;

internal static class CastChecks
{
    private static int checks;
    private static void Check(bool ok, string message)
    {
        checks++;
        if (!ok) throw new Exception(message);
    }

    // The server advances the float ballistically until it contacts water or
    // exhausts horizontal reach. Vary shore height independently of the stroke.
    private static float FlatCast(float strength, float height)
    {
        float horizontal = FishingCast.LaunchSpeed(strength);
        double rise = .65 + 6.15 * Math.Min(1, Math.Max(0, (strength - 7) / 8));
        double seconds = (rise + Math.Sqrt(rise * rise + 19.6 * height)) / 9.8;
        return Math.Min((float)(seconds * horizontal), FishingCast.HorizontalLimit(strength, 36));
    }

    private static void Main()
    {
        Check(FishingCast.Strength(.4f,.2f,.1f)==0,"controller drift");
        Check(FishingCast.Strength(15,.04f,.04f)==0,"tracking spike");
        float small = FishingCast.Strength(12,.22f,.014f);
        float medium = FishingCast.Strength(6,.54f,.18f);
        float large = FishingCast.Strength(12,1.1f,.36f);
        foreach(float bank in new[]{.3f,1.5f,10f,100f})
        {
            float a=FlatCast(small,bank), b=FlatCast(medium,bank), c=FlatCast(large,bank);
            Check(a < 4f && a > 0f,"wrist flick from "+bank+"m: "+a);
            Check(a<b && b<c,"stroke ordering from "+bank+"m");
            Check(c<=36,"configured distance");
        }
        Check(FlatCast(large,1.5f)>20,"keep long casts reachable");
        Check(FishingCast.HorizontalLimit(15,9)==9,"custom maximum");
        float last=0;
        for(int i=1;i<=30;i++){
            float speed=FishingCast.LaunchSpeed(i*.5f);
            Check(speed>=last && speed<=26f,"launch speed must rise smoothly and remain bounded");
            last=speed;
        }
        Console.WriteLine("FISHING_CAST_PASS checks="+checks+" bank 1.5m flick="+FlatCast(small,1.5f).ToString("F1")+"m medium="+FlatCast(medium,1.5f).ToString("F1")+"m full="+FlatCast(large,1.5f).ToString("F1")+"m");
    }
}
