// Symulacja modelu reakcji łańcuchowej (Docs/Design/wear.md 12) na liście części WN82ML. Uruchomienie: dotnet run -c Release --project Scripts/wearsim [klucz=wartość ...], np. load=2 (off-road). Bez wpływu na DLL moda.
var raw = "FCSusp:przekladnia_1|FCSusp:stabilizatorPrzod_4|FCSusp:tuleja_1|FCSusp:sankiPrzod_1|FLSusp:rim_111|FLSusp:tire|FLSusp:jarzmoZaciskuHamulcowego_1|FLSusp:klockiHamulcowe_1|FLSusp:tarczaWentylowana_1|FLSusp:zaciskHamulcowy_1|FLSusp:zaciskHamulcowy_tloczek_1|FLSusp:lozyskoZwrotnicyPrzod_1|FLSusp:czapkaAmorPrzod_1|FLSusp:sprezynnaPrzod_1|FLSusp:amortyzatorPrzod_1|FLSusp:wahaczDolny_1|FLSusp:tuleja_1|FLSusp:drazekKierowniczy_1|FLSusp:koncowkaDrazkaKier_1|FLSusp:lacznikStabilizatoraPrzod_1|FLSusp:zwrotnicaPrzod_1|FLSusp:piastaPrzod_1|FLSusp:Drive_Shaft_3|FLSusp:zwrotnicaPrzod_oslona_1|RCSusp:stabilizatorTyl_1|RCSusp:sankiTyl_1|RCSusp:tuleja_1|RLSusp:rim_111|RLSusp:tire|RLSusp:wahaczTyl_1|RLSusp:wahaczKrotkiTyl_1|RLSusp:tuleja_1|RLSusp:tulejaMala_1|RLSusp:wahaczDlugiTyl_1|RLSusp:zwrotnicaTyl_1|RLSusp:tarczaHamulcowa_1|RLSusp:wahaczTyl_2|RLSusp:lacznikStabTyl_1|RLSusp:amortyzatorTyl_1|RLSusp:piastaTyl_1|RLSusp:sprezynaTyl_1|RLSusp:podstawkaSprezynyTyl_1|RLSusp:zaslepkaZwrotnicaTyl_1|RLSusp:czapkaSprezynyTyl_1|RLSusp:zwrotnicaTyl_oslona_2|RLSusp:jarzmoZaciskuHamulcowego_3|RLSusp:zaciskHamulcowy_3|RLSusp:zaciskHamulcowy_tloczek_3|RLSusp:lozyskoZwrotnicyPrzod_1|RLSusp:klockiHamulcowe_3|engine:docisk_sprzegla|engine:lozyskoDociskowe_1|engine:tarcza_sprzegla|engine:v8_kolo_zamachowe|engine:i4_blok|engine:r4_filtr_oleju|engine:rolka_gladka|engine:i4_miska_olejowa|engine:i4_pasek_2|engine:i4_pompa_wody|engine:i4_pompa_wspomagania|engine:rolka_gladka_2|engine:swieca_2|engine:swieca_2|engine:swieca_2|engine:swieca_2|engine:v8_napinacz_2|engine:cewka_1|engine:i4_glowica_wkladka|engine:alternator|engine:r4_kolo_pasowe_walu|engine:pokrywa_lozyska|engine:korek_spustowy_1|engine:bagnet_1|engine:filtr_paliwa_1|engine:r4_rozrusznik_1|engine:r4_gearbox_short|engine:w_i4_poczatkowy|engine:i4_walKorbowy_b|engine:tlok_2_pierscienie_2|engine:tlok_2_pierscienie_2|engine:tlok_2_pierscienie_2|engine:tlok_2_pierscienie_2|engine:tlok_2_B|engine:tlok_2_B|engine:tlok_2_B|engine:tlok_2_B|engine:tlok_2_pokrywa_stopy_B|engine:i4_kolektor_wydechowy|engine:i4_turbo|engine:v6_30_przepustnica|engine:i4_kolektor_dolotowy|engine:i4_wtrysk|engine:i4_wtrysk|engine:i4_wtrysk|engine:i4_wtrysk|engine:i4_glowica|engine:i4_oslona_rozrzadu|engine:i4_pasek_1|engine:i4_pokrywa_glowicy|engine:i4_walek_rozrzadu|engine:rolka_walka_sohc|engine:i4_lancuch|engine:i4_rolkaWalka_1|engine:korekOleju_1|#IntercoolerS:intercooler_small_1|#Exhaust:w_tlumik_srodkowy_B|#Exhaust:w_katalizator|#Exhaust:w_ruraLaczaca|#Muffler:w_tlumik_koncowy_10|#ABS:absModul_1|#ABS:absPompa_1|#FuseBox1:fuseMedium_3|#FuseBox1:fuseMedium_1|#FuseBox1:relay_1|#FuseBox1:relay_2|#FuseBox1:fuseBox_1_top|#PowerSteering:power_steering_reservoir_1_body|#CoolantReservoir4:coolant_reservoir_4_body|#ECU1:ecu_1|#FuelTank:bak_1|#FuelTank:pompa_1|#BrakePump:serwoHamulca_1|#Battery:akumulator|#Cooling:chlodnica_1|#Cooling:wentylatorChlodnicy_1|#AirIntake:obudowa_filtra_2_gora|#AirIntake:filtr_srodek_2";
var P = new Dictionary<string,double>(); foreach(var a in args) { var kv=a.Split((char)61); P[kv[0]]=double.Parse(kv[1],System.Globalization.CultureInfo.InvariantCulture);}
double G(string k,double d)=>P.TryGetValue(k,out var v)?v:d;
var list = raw.Split('|').ToList();
list.AddRange(list.Where(s => s.StartsWith("FLSusp")).Select(s => "FRSusp" + s.Substring(6)).ToList());
list.AddRange(list.Where(s => s.StartsWith("RLSusp")).Select(s => "RRSusp" + s.Substring(6)).ToList());
string[][] table = {
 new[]{"VD","korek","bagnet","_cap","klips","zaslepka","oslona","obudowa"},
 new[]{"C","tire"}, new[]{"D","rim_"}, new[]{"C","klocki"},
 new[]{"N","sprzegl","docisk","lozyskodociskowe"},
 new[]{"N","tarcza","beben","zacisk","jarzmo","serwo","abs"},
 new[]{"C","swieca","filtr","pasek","rolka","napinacz","akumulator","amortyzator","tuleja","lacznik","koncowka","lozysko","czapka"},
 new[]{"N","sprezyn","drazek","stabilizator","drive_shaft","wahacz","pompa","wtrysk","cewka","alternator","rozrusznik","chlodnic","wentylator","przepustnica","turbo","lancuch","pierscien","fuse","relay"},
 new[]{"D","walek","kolektor","miska","pokrywa","gearbox","zwrotnica","piasta","sanki","przekladnia","ecu","reservoir","tlumik","katalizator","rura","intercooler","podstawka","kolo_pasowe","wkladka"},
 new[]{"VD","blok","glowica","walkorbowy","tlok","kolo_zamachowe","bak"},
};
string Cls(string id){ id=id.ToLowerInvariant(); foreach(var r in table) for(int i=1;i<r.Length;i++) if(id.Contains(r[i])) return r[0]; return "N"; }
string Sys(string g,string id){ id=id.ToLowerInvariant();
 if(id.Contains("klocki")||id.Contains("tarczah")||id.Contains("tarczaw")||id.Contains("zacisk")||id.Contains("jarzmo")||g=="#ABS"||g=="#BrakePump") return "Brakes";
 if(id=="tire") return "Tires"; if(id.StartsWith("rim")) return "Rims";
 if(g.StartsWith("F")&&g.EndsWith("Susp")) return "FrontSusp"; if(g.StartsWith("R")&&g.EndsWith("Susp")) return "RearSusp";
 if(id.Contains("sprzegl")||id.Contains("docisk")||id.Contains("gearbox")||id.Contains("zamachowe")) return "Gearbox";
 if(g=="#Cooling"||g.StartsWith("#Coolant")||id.Contains("pompa_wody")) return "Cooling";
 if(g=="#FuelTank"||id.Contains("filtr_paliwa")||id.Contains("wtrysk")) return "Fuel";
 if(g=="#Battery"||g.StartsWith("#FuseBox")||g.StartsWith("#ECU")||id.Contains("alternator")||id.Contains("rozrusznik")||id.Contains("cewka")||id.Contains("swieca")) return "Electric";
 if(g.StartsWith("#Exhaust")||g.StartsWith("#Muffler")||id.Contains("kolektor_wyd")||id.StartsWith("w_")) return "Exhaust";
 if(g=="engine") return "Engine"; return "Other"; }
var parts = list.Select(s=>{var a=s.Split(':'); return (g:a[0], id:a[1], cls:Cls(a[1]), sys:Sys(a[0],a[1]));}).ToArray();
int N=parts.Length;
Console.WriteLine($"parts={N} "+string.Join(" ",parts.GroupBy(p=>p.cls).Select(g=>$"{g.Key}={g.Count()}")));
var links = new Dictionary<string,string[]>{
 ["FrontSusp"]=new[]{"Tires","Brakes","FrontSusp"}, ["RearSusp"]=new[]{"Tires","Brakes","RearSusp"}, ["Tires"]=new[]{"FrontSusp","RearSusp","Brakes"},
 ["Brakes"]=new[]{"Brakes","Tires"}, ["Engine"]=new[]{"Engine","Cooling","Exhaust","Gearbox"}, ["Cooling"]=new[]{"Engine"}, ["Fuel"]=new[]{"Engine","Exhaust"},
 ["Electric"]=new[]{"Electric","Engine","Fuel"}, ["Exhaust"]=new[]{"Exhaust","Engine"}, ["Gearbox"]=new[]{"Gearbox","Engine"}, ["Rims"]=new[]{"Tires","FrontSusp","RearSusp"}, ["Other"]=new[]{"Other"} };
double ClsF(string c)=>c switch{"C"=>1,"N"=>0.6,"D"=>0.25,_=>0.1};
double ClsPick(string c)=>c switch{"C"=>3,"N"=>2,"D"=>0.4,_=>0.1};
(double p,double lo,double hi) Bg(string c)=>c switch{"C"=>(G("bc",0.25),1,3),"N"=>(G("bn",0.3),0.5,2),"D"=>(G("bd",0.12),0.3,1),_=>(G("bv",0.06),0.3,1)};

double trigBase=G("trig",0.10), trigMax=G("trigmax",0.20), srcOwn=G("own",0.9), spread=G("spread",0.6); int cap=(int)G("cap",4); double load=G("load",1); double fixBelow=G("fix",55);
int runs=1000; var rnd=new Random(1);
var firstReport=new List<int>(); var cycleLen=new List<int>(); var repaired=new List<int>(); var avg60=new List<double>(); var avg120=new List<double>(); var block200=new List<double>(); var labelsAtReport=new List<int>(); var worstAtReport=new List<double>(); var avgAtReport=new List<double>(); var avgAfterFix=new List<double>();
for(int run=0;run<runs;run++){
 var c=Enumerable.Repeat(100.0,N).ToArray(); var src=new List<int>(); int lastRepair=0; bool first=true;
 for(int day=1;day<=200;day++){
  for(int i=0;i<N;i++){ var b=Bg(parts[i].cls); if(rnd.NextDouble()<Math.Min(0.9,b.p*load)) c[i]=Math.Max(3,c[i]-(b.lo+rnd.NextDouble()*(b.hi-b.lo))); }
  double avg=c.Average()/100;
  double t=(trigBase+(trigMax-trigBase)*Math.Clamp((1-avg)/0.5,0,1))*load;
  if(rnd.NextDouble()<t){
    double tot=parts.Sum(p=>ClsPick(p.cls)); double r=rnd.NextDouble()*tot; int k=0; for(;k<N;k++){ r-=ClsPick(parts[k].cls); if(r<=0) break;} k=Math.Min(k,N-1);
    c[k]=Math.Max(3,c[k]-(G("tlo",5)+rnd.NextDouble()*G("tspan",6))); if(src.Count<cap&&!src.Contains(k)) src.Add(k); }
  foreach(var s in src.ToList()){
    if(rnd.NextDouble()<srcOwn) c[s]=Math.Max(3,c[s]-(G("olo",3)+rnd.NextDouble()*G("ospan",3))*ClsF(parts[s].cls));
    for(int sp=0;sp<(int)G("spreadn",2);sp++) if(rnd.NextDouble()<spread){
      double q=rnd.NextDouble(); IEnumerable<int> pool;
      if(q<0.65) pool=Enumerable.Range(0,N).Where(i=>i!=s&&parts[i].g==parts[s].g);
      else if(q<0.9){ var ls=links[parts[s].sys]; pool=Enumerable.Range(0,N).Where(i=>i!=s&&ls.Contains(parts[i].sys)); }
      else pool=Enumerable.Range(0,N).Where(i=>i!=s);
      var arr=pool.ToArray(); if(arr.Length>0){ int n=arr[rnd.Next(arr.Length)]; c[n]=Math.Max(3,c[n]-(1+rnd.NextDouble()*2)*ClsF(parts[n].cls)); if(c[n]<60&&src.Count<cap&&!src.Contains(n)&&parts[n].cls!="VD") src.Add(n);} }
  }
  if(day%3==0){
    int labels=0; double worstAll=100;
    foreach(var sg in Enumerable.Range(0,N).GroupBy(i=>parts[i].sys)){
      var sig=sg.Where(i=>parts[i].cls!="VD").Select(i=>c[i]).DefaultIfEmpty(100); double w=sig.Min(), a=sg.Select(i=>c[i]).Average(); worstAll=Math.Min(worstAll,w);
      double feel=Math.Min(a, w+G("wadd",20)); double yHi=G("yhi",70), rLo=G("rlo",45);
      if(feel<rLo || (feel<yHi && rnd.NextDouble()<G("notice",0.6)*(yHi-feel)/(yHi-rLo))) labels++; }
    if(labels>0){
      if(first){ firstReport.Add(day); first=false;} else cycleLen.Add(day-lastRepair);
      labelsAtReport.Add(labels); worstAtReport.Add(worstAll); avgAtReport.Add(c.Average());
      int fixedN=0; for(int i=0;i<N;i++) if(c[i]<fixBelow){ c[i]=100; fixedN++; } repaired.Add(fixedN); avgAfterFix.Add(c.Average());
      src.RemoveAll(i=>c[i]>=70); lastRepair=day; }
  }
  if(day==60) avg60.Add(c.Average()); if(day==120) avg120.Add(c.Average());
 }
 block200.Add(c[Array.FindIndex(parts,p=>p.id=="i4_blok")]);
}
string S(List<int> l)=>l.Count==0?"-":$"avg {l.Average():F1} p10 {l.OrderBy(x=>x).ElementAt(l.Count/10)} p90 {l.OrderBy(x=>x).ElementAt(l.Count*9/10)}";
string D2(List<double> l)=>l.Count==0?"-":$"{l.Average():F0}";
Console.WriteLine($"first report day: {S(firstReport)}");
Console.WriteLine($"days between reports: {S(cycleLen)}");
Console.WriteLine($"parts fixed per visit (<{fixBelow}): {S(repaired)}");
Console.WriteLine($"labels per report: {S(labelsAtReport)}; worst part at report {D2(worstAtReport)}; car avg at report {D2(avgAtReport)}, after fix {D2(avgAfterFix)}");
Console.WriteLine($"car avg day60 {D2(avg60)} day120 {D2(avg120)}; engine block day200 {D2(block200)}");
