using BordadoLab.Core;
using System.Globalization;

var cases = new (string Name, Action Run)[] {
    ("FRUTAS: 9 fechados e 3 abertos; escala mm", Fruit),
    ("Polilinha explicitamente fechada", Polygon),
    ("Contorno quase fechado não é reparado", Open),
    ("SPLINE linear avalia os extremos corretos", Spline),
    ("Unidade desconhecida é rejeitada", InvalidUnits),
    ("Entidade desconhecida é rejeitada", Unsupported),
    ("Tatami não atravessa buraco e respeita comprimento", Tatami),
    ("Preenchimento não usa contorno aberto", OpenFill),
    ("Lantejoulas respeitam borda, buraco e distância", Sequins),
    ("Parâmetros inválidos e orçamento de geração", InvalidParameters),
    ("CSV separa trajetos e mantém coordenadas em mm", Csv)
};
if(args.Contains("--synthetic-only",StringComparer.Ordinal)){
    Console.WriteLine("Modo CI: regressões reais de clientes não executadas; rode sem a opção com as amostras locais.");
    cases=cases.Where(c=>!c.Name.StartsWith("FRUTAS:",StringComparison.Ordinal)).ToArray();
}
int failures=0;
foreach(var test in cases) {
    try { test.Run(); Console.WriteLine($"PASS {test.Name}"); }
    catch(Exception ex) { failures++; Console.WriteLine($"FAIL {test.Name}: {ex.Message}"); }
}
Console.WriteLine($"{cases.Length-failures}/{cases.Length} passaram");
return failures == 0 ? 0 : 1;
static void Check(bool condition, string msg) { if(!condition) throw new Exception(msg); }
static void Throws<T>(Action act) where T:Exception {
    try { act(); } catch(T) { return; } throw new Exception($"Esperado {typeof(T).Name}");
}
static Drawing Read(string entities, int units=4) => new DxfImporter().Read(new StringReader(
    $"0\nSECTION\n2\nHEADER\n9\n$INSUNITS\n70\n{units}\n0\nENDSEC\n0\nSECTION\n2\nENTITIES\n"+entities+"0\nENDSEC\n0\nEOF\n"));
static string Poly(int flags) => $"0\nLWPOLYLINE\n70\n{flags}\n90\n4\n10\n0\n20\n0\n10\n10\n20\n0\n10\n10\n20\n10\n10\n0\n20\n10\n";
static Contour Rect(double x,double y,double w,double h,bool closed=true) =>
    new("test",new Pt[]{new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h)},closed);
static Drawing Hole() => new(new[]{Rect(0,0,10,10),Rect(3,3,4,4)});
static void Fruit(){
    using var file=File.OpenText(Path.Combine(AppContext.BaseDirectory,"FRUTAS.dxf"));
    var d=new DxfImporter().Read(file);
    Check(d.ClosedCount==9 && d.OpenCount==3,$"contagens: {d.ClosedCount}/{d.OpenCount}");
    var pts=d.Contours.SelectMany(c=>c.Points).ToArray();
    double width=pts.Max(p=>p.X)-pts.Min(p=>p.X);
    Check(width>220 && width<230,$"largura {width}");
    var t=FillPlanner.Tatami(d,0.5,3);
    var q=FillPlanner.Sequins(d,3,0.4);
    Check(t.Count>100,"Tatami insuficiente");
    Check(q.Centers.Count>50,"lantejoulas insuficientes");
    var defaultTatami=FillPlanner.Tatami(d,0.4,3);
    Console.WriteLine($"  FRUTAS: {width:F2} x {pts.Max(p=>p.Y)-pts.Min(p=>p.Y):F2} mm; Tatami 0,4/3 mm: {defaultTatami.Count} trajetos, {defaultTatami.Sum(r=>r.Points.Count)} posições; lantejoulas 3/0,4 mm: {q.Centers.Count}");
}
static void Polygon(){var d=Read(Poly(1));Check(d.ClosedCount==1,"flag ignorada");}
static void Open(){
    var d=Read("0\nLWPOLYLINE\n70\n0\n90\n3\n10\n0\n20\n0\n10\n10\n20\n0\n10\n0.001\n20\n0\n");
    Check(d.OpenCount==1,"contorno aberto foi fechado");
}
static void Spline(){
    var d=Read("0\nSPLINE\n70\n8\n71\n1\n72\n4\n73\n2\n40\n0\n40\n0\n40\n1\n40\n1\n10\n1\n20\n2\n30\n0\n10\n5\n20\n6\n30\n0\n");
    var p=d.Contours.Single().Points;
    Check(p[0].Distance(new(1,2))<1e-8 && p[^1].Distance(new(5,6))<1e-8,"extremos errados");
}
static void InvalidUnits()=>Throws<FormatException>(()=>Read(Poly(1),0));
static void Unsupported()=>Throws<FormatException>(()=>Read("0\nINSERT\n2\nX\n"));
static void Tatami(){
    var runs=FillPlanner.Tatami(Hole(),1,1.4);
    Check(runs.Count==14,$"esperava 14 trajetos, obtive {runs.Count}");
    foreach(var r in runs){
        for(int i=1;i<r.Points.Count;i++){
            var a=r.Points[i-1];var b=r.Points[i];var m=(a+b)*0.5;
            Check(a.Distance(b)<=1.400001,"passo longo");
            Check(!(m.X>3 && m.X<7 && m.Y>3 && m.Y<7),"travessia do buraco");
        }
    }
}
static void OpenFill(){
    var d=new Drawing(new[]{Rect(0,0,10,10,false)});
    Check(FillPlanner.Tatami(d,1,2).Count==0 && FillPlanner.Sequins(d,2,0).Centers.Count==0,"preencheu aberto");
}
static void Sequins(){
    var c=FillPlanner.Sequins(Hole(),2,0.5).Centers;
    Check(c.Count>0,"sem centros");
    for(int i=0;i<c.Count;i++){
        var p=c[i];Check(p.X>=1-1e-8 && p.X<=9+1e-8 && p.Y>=1-1e-8 && p.Y<=9+1e-8,"fora da borda");
        double dx=Math.Max(0,Math.Max(3-p.X,p.X-7)),dy=Math.Max(0,Math.Max(3-p.Y,p.Y-7));
        Check(Math.Sqrt(dx*dx+dy*dy)>=1-1e-8,"invadiu buraco");
        for(int j=0;j<i;j++) Check(p.Distance(c[j])>=2.5-1e-8,"sobreposição");
    }
}
static void InvalidParameters(){
    Throws<ArgumentOutOfRangeException>(()=>FillPlanner.Tatami(Hole(),0,2));
    Throws<ArgumentOutOfRangeException>(()=>FillPlanner.Sequins(Hole(),double.NaN,0));
    Throws<ArgumentOutOfRangeException>(()=>FillPlanner.Sequins(Hole(),2,-1));
    Throws<InvalidOperationException>(()=>FillPlanner.Tatami(new(new[]{Rect(0,0,10,100000)}),0.001,2));
}

static void Csv(){
    using var w=new StringWriter(new CultureInfo("pt-BR"));
    SimulationCsv.Write(w,new TatamiRun[]{new(new Pt[]{new(1.25,2),new(3,2)}),new(new Pt[]{new(7,2),new(9,2)})},null);
    var lines=w.ToString().Split(Environment.NewLine,StringSplitOptions.RemoveEmptyEntries);
    Check(lines.Length==5,"número de linhas incorreto");
    Check(lines[1]=="tatami,1,1,1.25000,2.00000,","coordenada/cultura incorreta");
    Check(lines[3]=="tatami,2,1,7.00000,2.00000,","trajetos não separados");
    using var q=new StringWriter();
    SimulationCsv.Write(q,null,new SequinPlan(3,new Pt[]{new(2,2)}));
    Check(q.ToString().Contains("lantejoula,1,1,2.00000,2.00000,3.00000"),"diâmetro ausente");
    Throws<ArgumentException>(()=>SimulationCsv.Write(q,null,null));
}
