using System;
using System.Linq;
using TownFishing;
class LavaChecks
{
 static int checks;
 static void Check(bool ok,string label) { checks++; if(!ok) throw new Exception(label); }
 static void Refuses(string label, Action<FishingLavaSettings> change) {
  var bad=new FishingLavaSettings(); change(bad); bool threw=false;
  try { bad.Validate(new FishingRules()); } catch(ArgumentException) { threw=true; }
  Check(threw,label);
 }
 // A 12 m cast by someone who lifts the rod up to `slowest` seconds after the float dives and then keeps cranking.
 static double CatchTime(FishingRules rules,Random random,int species,float size,double slowest) {
  var s=new FishingSession(rules); s.BeginCast(1,random.NextDouble()); s.WaterContact(12); s.ConfigureTackle(.10,.16);
  double seconds=0, reaction=random.NextDouble()*slowest;
  while(!(s.Phase==FishingPhase.Bite && s.PhaseSeconds>=reaction)) {
   bool bit=s.Phase==FishingPhase.Bite; s.Tick(.02); seconds+=.02;
   if(bit && s.Phase==FishingPhase.Waiting) reaction=random.NextDouble()*slowest;
   if(!s.IsActive) return -seconds;
  }
  s.ConfigureFish(species,size,pacedEncounter:true); s.SetHook(species>=0);
  while(s.IsActive) { s.Tick(.02); seconds+=.02; s.PayOutRun(s.RunSpeed*s.RunStrength*.02); s.Reel(2*Math.PI*1.5*.02); }
  return s.Phase==FishingPhase.Landed ? seconds : -seconds;
 }
 static int Main()
 {
  try {
   var lava=new FishingLavaSettings(); var water=new FishingRules(); lava.Validate(water);
   var rules=lava.Rules(water);
   Check(water.MinimumBiteDelay==5 && water.MaximumBiteDelay==14 && water.BiteWindow==2.5 && water.BreakGraceSeconds==.7,"water rules are not touched");
   Check(rules.MaximumCastDistance==water.MaximumCastDistance && rules.LandingDistance==water.LandingDistance && rules.MinimumFightSeconds==water.MinimumFightSeconds,"cast and fight rules are shared");
   Check(rules.MaximumBiteDelay<water.MaximumBiteDelay && rules.MinimumBiteDelay<water.MinimumBiteDelay && rules.BiteWindow>water.BiteWindow && rules.BreakGraceSeconds>water.BreakGraceSeconds,"lava is kinder");
   Check(lava.treasure/(lava.fish+lava.junk+lava.treasure)>.15,"more treasure than the best water");
   Check(Math.Abs(lava.treasureLoot.Sum(i=>i.weight)-100)<1e-9,"treasure weights read as percentages");
   Check(Math.Abs(lava.junkLoot.Sum(i=>i.weight)-100)<1e-9,"junk weights read as percentages");

   Refuses("no odds at all",s=>s.fish=s.junk=s.treasure=0);
   Refuses("negative odds",s=>s.treasure=-1);
   Refuses("not a number",s=>s.fish=double.NaN);
   Refuses("bite delay back to front",s=>s.minimumBiteDelay=9);
   Refuses("no bite window",s=>s.biteWindow=0);
   Refuses("line grace too long",s=>s.breakGraceSeconds=6);
   Refuses("trophy over 100",s=>s.trophyPercent=101);
   Refuses("trophy not a number",s=>s.trophyPercent=double.NaN);
   Refuses("missing list",s=>s.treasureLoot=null);
   Refuses("repeated item",s=>s.treasureLoot=new[]{s.treasureLoot[0],s.treasureLoot[0]});
   Refuses("no item number",s=>s.junkLoot[0].prefabHash=0);
   Refuses("negative weight",s=>s.junkLoot[0].weight=-1);
   Refuses("empty bundle",s=>s.junkLoot[0].quantity=0);

   var random=new Random(7); const int n=200000; var count=new int[3];
   for(int i=0;i<n;i++) count[(int)lava.Odds.Choose(random.NextDouble())]++;
   Check(Math.Abs(count[(int)FishingLootCategory.Treasure]/(double)n-.45)<.01,"treasure share");
   Check(Math.Abs(count[(int)FishingLootCategory.Fish]/(double)n-.50)<.01,"fish share");
   Check(Math.Abs(count[(int)FishingLootCategory.Junk]/(double)n-.05)<.01,"junk share");

   // the same angler and the same fish in both
   foreach(double slowest in new[]{1.0,5.0}) {
    const int casts=4000; double[] time=new double[2]; int[] landed=new int[2];
    for(int where=0;where<2;where++) { var r=new Random(11); for(int i=0;i<casts;i++) { double t=CatchTime(where==0?water:rules,r,i%6-1,i%3==0?1.3f:1f,slowest); time[where]+=Math.Abs(t); if(t>0) landed[where]++; } }
    Check(landed[1]>=landed[0] && time[1]/landed[1]<time[0]/landed[0]*.8,"lava brings up catches faster");
    Console.WriteLine("  lifts within "+slowest+" s: water "+(time[0]/landed[0]).ToString("0.0")+" s a catch, lava "+(time[1]/landed[1]).ToString("0.0")+" s a catch, landed "+landed[0]*100/casts+"% and "+landed[1]*100/casts+"%");
   }
   Console.WriteLine("FISHING_LAVA_PASS checks="+checks); return 0;
  } catch(Exception e) {Console.WriteLine(e); return 1;}
 }
}
