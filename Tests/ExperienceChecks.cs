using System;
using TownFishing;
class ExperienceChecks
{
 static int checks;
 static void Check(bool ok,string label) { checks++; if(!ok) throw new Exception(label); }
 static int Main()
 {
  try {
   for(int species=0;species<4;species++) foreach(float size in new[]{.82f,1f,1.3f}) {
    var rules=new FishingRules(); var fish=new FishingSession(rules);
    Check(fish.BeginCast(1,.5),"begin"); Check(fish.WaterContact(36),"water");
    fish.ConfigureFish(species,size); fish.Tick(9.5); Check(fish.SetHook(),"hook");
    bool ran=false,calm=false; double peak=0;
    for(int i=0;i<4400 && fish.IsActive;i++) {
     fish.Tick(.02); ran |= fish.RunStrength > .8; calm |= fish.PhaseSeconds>3 && fish.RunStrength==0;
     fish.PayOutRun(fish.RunSpeed*fish.RunStrength*.02);
     if(fish.RunStrength<.35) fish.Reel(2*Math.PI*1.0*.02);
     peak=Math.Max(peak,fish.Tension);
    }
    Check(ran && calm,"Species must alternate running and calm");
    Check(fish.Phase==FishingPhase.Landed,"Full cast must land: species="+species+" size="+size+" reason="+fish.EscapeReason);
    ulong id;Check(fish.TryClaimCatch(out id)&&!fish.TryClaimCatch(out id),"single reward");
   }
   var shortCast = new FishingSession(new FishingRules());
   Check(shortCast.BeginCast(1,0),"short cast begins");
   shortCast.ConfigureTackle(.2,.1);
   Check(shortCast.WaterContact(1.25),"near bank is fishable");
   shortCast.Tick(3.99);
   Check(shortCast.Phase==FishingPhase.Waiting,"bait timing retains a wait");
   shortCast.Tick(.02);
   Check(shortCast.SetHook(),"bait-adjusted strike");
   double[] pace = new double[2];
   for (int species = 0; species < 2; species++)
   {
    var encounter = new FishingSession(new FishingRules());
    encounter.BeginCast(1,0);
    encounter.WaterContact(10);
    encounter.ConfigureFish(species, species == 0 ? 1f : 1.3f, pacedEncounter: true);
    encounter.Tick(5);
    Check(encounter.SetHook(),"paced hook");
    for(int i=0;i<2500 && encounter.IsActive;i++){
     encounter.Tick(.02);
     encounter.PayOutRun(encounter.RunSpeed*encounter.RunStrength*.02);
     if(encounter.RunStrength<.35) encounter.Reel(2*Math.PI*.02);
     pace[species]+=.02;
    }
    Check(encounter.Phase==FishingPhase.Landed,"paced encounter lands");
   }
   Check(pace[0]<5 && pace[1]>pace[0]+1,"common fish should reel faster than a trophy");
   var bank = new FishingSession(new FishingRules());
   bank.BeginCast(1,0); bank.ConfigureTackle(.2,.1); bank.WaterContact(1.25); bank.Tick(4.01); bank.ConfigureFish(0,1f);
   Check(bank.SetHook(),"bank hook");
   Check(!bank.LandAtWaterExit() && bank.Phase==FishingPhase.Hooked,"bank exit must not skip the fight");
   for(int i=0;i<200 && bank.IsActive && bank.PhaseSeconds<3.1;i++) bank.Tick(.02);
   Check(bank.Phase==FishingPhase.Landed || bank.LandAtWaterExit(),"bank exit lands after the minimum fight");
   Check(FishingFoodValues.SlicesPerFish==8,"eight slices retained");
   Check(FishingFoodValues.Nourishment(false,true)*8==FishingFoodValues.Nourishment(false,false),"food retained");
   Console.WriteLine("FISHING_EXPERIENCE_PASS checks="+checks); return 0;
  } catch(Exception e) {Console.WriteLine(e); return 1;}
 }
}
