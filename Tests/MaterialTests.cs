using BordadoLab.Core;

internal static class MaterialTests
{
    internal static (string Name, Action Run)[] Cases => new (string, Action)[] {
        ("Materiais: sete combinações no PLT e DST exclusivo de linha", Combinations),
        ("Materiais: DXF deslocado permite miçangas sem lantejoulas", Translated),
        ("Materiais: malha mista conserva vazios, diâmetros e folga", Mixed),
        ("Materiais: salva somente CSV novo sem sobrescrever arte", NewFile),
        ("Materiais: rejeita seleção vazia, parâmetros ruins e plano parcial", Invalid)
    };

    private static Drawing Frame() => new PltImporter().Read(new StringReader(
        "IN;PU0,0;PD1200,0,1200,800,0,800,0,0;PU400,200;PD800,200,800,600,400,600,400,200;PU-800,0;PD-400,400;PU;"));

    private static void Check(bool condition,string reason){
        if(!condition)throw new Exception(reason);
    }

    private static void Combinations(){
        var drawing=Frame();
        for(int mask=1;mask<8;mask++){
            bool thread=(mask&1)!=0, sequins=(mask&2)!=0, beads=(mask&4)!=0;
            var plan=MaterialPlan.Create(drawing,new(thread,sequins,beads,0.5,3,3,2,0.4));
            Check((plan.Runs is { Count: >0 })==thread,"linha");
            Check((plan.Sequins!=null)==sequins && (plan.Beads!=null)==beads,"adornos");
            Check(plan.CanExportDst==(mask==1),"DST parcial");
            using var output=new StringWriter();
            plan.WriteCsv(output);
            var rows=output.ToString().Split('\n',StringSplitOptions.RemoveEmptyEntries).Skip(1).ToArray();
            Check(rows.Any(r=>r.StartsWith("tatami,"))==thread,"CSV linha");
            Check(rows.Any(r=>r.StartsWith("lantejoula,"))==sequins,"CSV lantejoula");
            Check(rows.Any(r=>r.StartsWith("micanga,"))==beads,"CSV miçanga");
            Check(rows.Where(r=>r.StartsWith("micanga,")).All(r=>r.TrimEnd().EndsWith(",2.00000")),"diâmetro");
            Check(rows.All(r=>r.Split(',').Length==6),"colunas");
        }
    }

    private static void Translated(){
        const string dxf="0\nSECTION\n2\nHEADER\n9\n$INSUNITS\n70\n4\n0\nENDSEC\n0\nSECTION\n2\nENTITIES\n0\nCIRCLE\n10\n-75\n20\n120\n40\n12\n0\nENDSEC\n0\nEOF\n";
        var d=new DxfImporter().Read(new StringReader(dxf));
        var plan=MaterialPlan.Create(d,new(false,false,true,0,0,0,2,.5));
        var points=plan.Beads!.Centers;
        Check(points.Count>20 && points.All(p=>p.Distance(new Pt(-75,120))<=11.00001),"raio ou origem incorretos");
        Check(points.SequenceEqual(FillPlanner.Sequins(d,2,.5).Centers),"tamanho inativo mudou a malha");
    }

    private static void Mixed(){
        var plan=MaterialPlan.Create(Frame(),new(true,true,true,.5,3,2,3,.4));
        var s=plan.Sequins!;
        var b=plan.Beads!;
        Check(s.Diameter==2 && b.Diameter==3 && s.Centers.Count>0 && b.Centers.Count>0,"medidas trocadas");
        var all=s.Centers.Concat(b.Centers).ToArray();
        for(int i=0;i<all.Length;i++){
            var p=all[i];
            Check(p.X>=1.5 && p.X<=28.5 && p.Y>=1.5 && p.Y<=18.5,"borda ou caminho aberto");
            Check(p.Distance(new Pt(Math.Clamp(p.X,10,20),Math.Clamp(p.Y,5,15)))>=1.5-1e-8,"abertura invadida");
            for(int j=0;j<i;j++)Check(p.Distance(all[j])>=3.4-1e-8,"colisão");
        }
    }

    private static void NewFile(){
        var dir=Directory.CreateTempSubdirectory();
        try{
            var plan=MaterialPlan.Create(Frame(),new(false,false,true,0,0,0,2,.5));
            string csv=Path.Combine(dir.FullName,"simulacao.CSV");
            plan.SaveNewCsv(csv);
            Check(File.ReadAllText(csv).Contains("micanga,"),"saída ausente");
            File.WriteAllText(csv,"original");
            foreach(var ext in new[]{".CSV",".dst",".dhe",".plt",".dxf"}){
                string file=Path.ChangeExtension(csv,ext);
                try{plan.SaveNewCsv(file);throw new Exception("destino aceito "+ext);}
                catch(IOException){}
            }
            Check(File.ReadAllText(csv)=="original" && dir.GetFiles().Length==1,"arquivo alterado");
        }finally{dir.Delete(true);}
    }

    private static void Invalid(){
        static void Reject(MaterialOptions options){
            try{MaterialPlan.Create(Frame(),options);}
            catch(ArgumentException){return;}
            catch(InvalidOperationException){return;}
            throw new Exception("plano inválido aceito");
        }
        Reject(new(false,false,false,.5,3,3,2,.4));
        Reject(new(false,true,true,.5,3,3,double.NaN,.4));
        Reject(new(false,true,true,.5,3,-1,2,.4));
        Reject(new(true,false,true,.5,3,3,35,.4));
        Reject(new(false,true,true,.5,3,3,2,-.1));
    }
}
