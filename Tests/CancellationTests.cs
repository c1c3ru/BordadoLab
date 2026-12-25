using BordadoLab.Core;
using System.Reflection;

internal static class CancellationTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Cancelamento: importadores interrompem leitura sem retornar desenho", Import),
        ("Cancelamento: cálculo Tatami e adornos recusam token cancelado", Planner),
        ("Cancelamento: plano, cobertura e comparação recusam token cancelado", Pipeline),
        ("Cancelamento: token durante leitura de vértices interrompe preenchimento", DuringGeometry),
        ("Cancelamento: CSV interrompido durante escrita remove temporário", CsvDuringWrite),
        ("Cancelamento: CSV cancelado preserva destinos e permite nova tentativa", Csv),
        ("Cancelamento: token ativo mantém o resultado geométrico e CSV", Parity)
    };
    private static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    private static Drawing Art(IReadOnlyList<Pt>? points=null)=>new(new[]{new Contour("synthetic",
        points??new Pt[]{new(0,0),new(30,0),new(30,20),new(0,20)},true)});
    private static MaterialOptions Options=>new(true,true,true,.5,2,2,1,.4);
    // A reflexão permite executar os casos RED sem depender da nova assinatura.
    private static object? Invoke(Type type,string name,object? target,params object[] args){
        var method=type.GetMethods().SingleOrDefault(m=>m.Name==name&&m.GetParameters().Select(p=>p.ParameterType)
            .SequenceEqual(args.Select(a=>a.GetType()).Select(t=>typeof(TextWriter).IsAssignableFrom(t)?typeof(TextWriter):typeof(TextReader).IsAssignableFrom(t)?typeof(TextReader):t)));
        if(method==null)throw new Exception("Contrato de cancelamento ausente: "+type.Name+"."+name);
        try{return method.Invoke(target,args);}catch(TargetInvocationException ex) when(ex.InnerException!=null){
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();throw;
        }
    }
    private static void Cancelled(Action act,CancellationToken token){
        try{act();}catch(OperationCanceledException ex) when(ex.CancellationToken==token){return;}
        throw new Exception("Operação não reconheceu o cancelamento.");
    }
    private sealed class CancelReader(string text,CancellationTokenSource source):StringReader(text){
        public override string? ReadLine(){var value=base.ReadLine();source.Cancel();return value;}
        public override int Read(){int value=base.Read();source.Cancel();return value;}
    }
    private static void Import(){
        const string dxf="0\nSECTION\n2\nHEADER\n9\n$INSUNITS\n70\n4\n0\nENDSEC\n0\nSECTION\n2\nENTITIES\n0\nLINE\n10\n0\n20\n0\n11\n10\n21\n10\n0\nENDSEC\n0\nEOF\n";
        const string plt="IN;SP1;PU0,0;PD400,400;PU;SP0;";
        foreach(var (importer,input) in new (IDrawingImporter,string)[]{(new DxfImporter(),dxf),(new PltImporter(),plt)}){
            using var source=new CancellationTokenSource();
            using var reader=new CancelReader(input,source);
            Cancelled(()=>Invoke(importer.GetType(),"Read",importer,reader,source.Token),source.Token);
            Check(source.IsCancellationRequested,"leitura não ocorreu");
            using var retry=new StringReader(input);
            var result=(Drawing)Invoke(importer.GetType(),"Read",importer,retry,CancellationToken.None)!;
            Check(result.Contours.Count==1,"retentativa falhou");
        }
    }
    private static void Planner(){
        var t=new CancellationToken(true);var d=Art();
        Cancelled(()=>Invoke(typeof(FillPlanner),"Tatami",null,d,.5,2.0,t),t);
        Cancelled(()=>Invoke(typeof(FillPlanner),"Sequins",null,d,2.0,.4,t),t);
    }
    private static void Pipeline(){
        var t=new CancellationToken(true);var d=Art();var p=MaterialPlan.Create(d,Options);
        Cancelled(()=>Invoke(typeof(MaterialPlan),"Create",null,d,Options,t),t);
        Cancelled(()=>Invoke(typeof(CoverageAnalyzer),"Analyze",null,d,p,20_000_000L,t),t);
        Cancelled(()=>Invoke(typeof(DrawingComparison),"Create",null,d,d,.5,2.0,2.0,.4,t),t);
    }
    private sealed class CancelPoints(CancellationTokenSource source):IReadOnlyList<Pt>{
        private readonly Pt[] points=[new(0,0),new(30,0),new(30,20),new(0,20)];
        public int Count=>points.Length;
        public Pt this[int index]{get{if(index==1)source.Cancel();return points[index];}}
        public IEnumerator<Pt> GetEnumerator(){for(int i=0;i<Count;i++)yield return this[i];}
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()=>GetEnumerator();
    }
    private static void DuringGeometry(){
        using var source=new CancellationTokenSource();
        var d=Art(new CancelPoints(source));var t=source.Token;
        Cancelled(()=>Invoke(typeof(FillPlanner),"Tatami",null,d,.5,2.0,t),t);
        Check(source.IsCancellationRequested,"cancelamento não foi acionado");
    }
    private static void Csv(){
        var p=MaterialPlan.Create(Art(),Options);
        var root=Directory.CreateTempSubdirectory("bordado-cancel-");
        try{
            var path=Path.Combine(root.FullName,"novo.csv");var existing=Path.Combine(root.FullName,"existing.csv");
            File.WriteAllText(existing,"original");var t=new CancellationToken(true);
            Cancelled(()=>Invoke(typeof(MaterialPlan),"SaveNewCsv",p,path,t),t);
            Check(!File.Exists(path)&&Directory.GetFiles(root.FullName).Length==1&&File.ReadAllText(existing)=="original","arquivo alterado após cancelamento");
            Invoke(typeof(MaterialPlan),"SaveNewCsv",p,path,CancellationToken.None);
            Check(File.Exists(path)&&File.ReadAllText(existing)=="original","nova tentativa falhou");
        }finally{root.Delete(true);}
    }
    private static void CsvDuringWrite(){
        using var source=new CancellationTokenSource();
        // Plano controlado: cancelar no segundo ponto, após abrir o arquivo temporário.
        var ctor=typeof(MaterialPlan).GetConstructors(BindingFlags.NonPublic|BindingFlags.Instance).Single();
        var plan=(MaterialPlan)ctor.Invoke(new object?[]{new TatamiRun[]{new(new CancelPoints(source))},null,null,false});
        var root=Directory.CreateTempSubdirectory("bordado-cancel-write-");
        try{
            var existing=Path.Combine(root.FullName,"existing.csv");File.WriteAllText(existing,"original");
            var target=Path.Combine(root.FullName,"novo.csv");
            Cancelled(()=>plan.SaveNewCsv(target,source.Token),source.Token);
            Check(source.IsCancellationRequested&&Directory.GetFiles(root.FullName).SequenceEqual(new[]{existing})
                &&File.ReadAllText(existing)=="original","temporário ou destino ficou após cancelamento durante escrita");
        }finally{root.Delete(true);}
    }
    private static void Parity(){
        var d=Art();var p=MaterialPlan.Create(d,Options);
        var q=(MaterialPlan)Invoke(typeof(MaterialPlan),"Create",null,d,Options,CancellationToken.None)!;
        using var a=new StringWriter();using var b=new StringWriter();
        p.WriteCsv(a);Invoke(typeof(MaterialPlan),"WriteCsv",q,b,CancellationToken.None);
        Check(a.ToString()==b.ToString(),"CSV divergiu com token ativo");
        var r=CoverageAnalyzer.Analyze(d,p);
        var s=(CoverageReport)Invoke(typeof(CoverageAnalyzer),"Analyze",null,d,q,20_000_000L,CancellationToken.None)!;
        Check(r.Contours.SequenceEqual(s.Contours)&&r.UnassignedPositions==s.UnassignedPositions&&r.BudgetExceeded==s.BudgetExceeded,"cobertura divergiu");
    }
}
