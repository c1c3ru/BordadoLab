# BL-013 — Migração do runtime para .NET 10 LTS

Escopo: #26; base `a126aadf7d014730b89367c6d29ce4c66585d0a8`. Não altera o planejador de geometria, o formato CSV, o leitor ou os codificadores DST; não habilita DHE e não homologa máquina.

## Plataforma

- [.NET 8 chegou ao fim de suporte em 10/11/2026](https://dotnet.microsoft.com/en-us/download/dotnet/8.0). [.NET 10 LTS](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) tem suporte até 14/11/2028; em 24/12/2026, a [versão atual do SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) era 10.0.405, com runtime 10.0.16 (08/12/2026).
- Core/Tests: `net10.0`; Desktop: `net10.0-windows`. O `global.json` exige SDK estável 10.0.405 ou posterior na mesma família 10.0.x, sem subir de versão principal; o CI usa 10.0.x. Instale sempre o patch atual suportado da família 10, não só o mínimo aceito pelo projeto.
- O Windows continua x64 como alvo do candidato autocontido. Verifique a [matriz oficial de Windows](https://learn.microsoft.com/en-us/dotnet/core/install/windows#supported-versions): Windows 11 em suporte e Windows 10 LTSC/Enterprise em versões ainda suportadas. A migração não comprova execução em todos esses sistemas.
- A primeira compilação .NET 10 reproduziu nove erros [WFO1000](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/compiler-messages/wfo1000). Os controles de prévia recebem desenho, planos e parâmetros de exibição em tempo de execução; seus getters não devem ser gravados pelo designer. Marquei apenas essas propriedades com `DesignerSerializationVisibility.Hidden`, mantendo o analisador e avisos tratados como erros. Não alterei valores padrão, renderização ou fluxo de exportação.

## Regressão local (Linux x86-64)

Em cópias/saídas isoladas, SDK 8.0.414 (base histórica) e SDK 10.0.405 (proposta). Duas novas verificações de configuração do SDK falharam na base e passaram na proposta. A mesma suíte executável e os mesmos geradores de controle foram usados nos dois lados; as asserções existentes não foram editadas. A verificação com originais privados ocorreu localmente, sem incluir seus arquivos ou dados neste documento.

| Comparação | Resultado |
|---|---|
| Suíte sintética da base .NET 8 | 50/50 |
| Governança .NET 10 (`python3 .agent/hooks/guard.py verify`) | 27/27 |
| Suíte sintética .NET 10 | 50/50 |
| Suíte local .NET 10 incluindo amostras privadas | 53/53 |
| Build Desktop em Linux, alvo Windows | 0 erros, 0 avisos |
| Dois controles DST | idênticos byte a byte; os dois leitores independentes passaram antes e depois |
| Sete CSVs sintéticos (todas as combinações de materiais) | idênticos byte a byte no mesmo SO |

Para reproduzir a comparação, use diretórios de trabalho e de destino novos em cada revisão, SDK correspondente e execute (Bash):

```bash
dotnet run --project Tests -c Release -- --synthetic-only --dst-fixture /caminho/novo/bordado-fixture.dst
python tools/verify_dst.py /caminho/novo/bordado-fixture.dst
```

O verificador requer `pyembroidery==1.5.1`; ele lê as duas saídas. O SHA-256 dos arquivos sintéticos (antes e depois) é:

| Arquivo | SHA-256 |
|---|---|
| DST de linha | `f70e9ed4bb3d6a80fe3994c24c91d9290a260f86db902211f648e287301fec76` |
| DST de adornos | `f46f74ba5079766ef4072cb8f9a01ba7a2f59df2fe353674cf113500214fa024` |
| CSV máscara 1 | `6d0dd02c5d6fc185caf4d3314c81c9ea0dd298889983a88cdd9c0507a7d9b8f0` |
| CSV máscara 2 | `e8fbb618431ca523494dd66c4947b2f4c36de986217ad40c52ec0ef823edb373` |
| CSV máscara 3 | `9913d052183befaaee7801f70e65253893fa80b8e2eb92567e664cedea0445a7` |
| CSV máscara 4 | `4d09b9efefd84736d24ede0d2b5fd961cad42e29cf9b3b9f56100f824147b9f9` |
| CSV máscara 5 | `7a071f8d1a7507e4f63b0394b5b10ab2c0345818d3c2bde7691a495c08dc8257` |
| CSV máscara 6 | `2c7b59eed50317ce9e11c0638c6db8b9b1d1eab1d4b819925c04ff25b4b06127` |
| CSV máscara 7 | `fd91032a186300042c05c31cf941e6c9b06f326d22b6c1f9bfd7d6118c4723b2` |

Para os CSVs, use um console temporário que referencia Core.csproj, mesmo target Core de cada revisão, com `ImplicitUsings` e `Nullable` habilitados; passe o diretório novo no primeiro argumento. Programa comparativo:

```csharp
using BordadoLab.Core;
var drawing = new PltImporter().Read(new StringReader("IN;PU0,0;PD1200,0,1200,800,0,800,0,0;PU400,200;PD800,200,800,600,400,600,400,200;PU-800,0;PD-400,400;PU;"));
for (int mask=1; mask<8; mask++) {
    var plan = MaterialPlan.Create(drawing,new((mask&1)!=0,(mask&2)!=0,(mask&4)!=0,0.5,3,3,2,0.4));
    plan.SaveNewCsv(Path.Combine(args[0], $"mask{mask}.csv"));
}
```

Compare os diretórios gerados com `diff -r` e `sha256sum`. Os hashes CSV acima representam quebras LF no mesmo Linux, não um contrato de quebra de linha entre Windows e Linux.

## Empacotamento, atualização e reversão

Em uma pasta nova, a partir de um commit identificado, use:

```powershell
dotnet --version
dotnet publish Desktop -c Release -r win-x64 --self-contained true -o <pasta-nova>
```

Em Linux, a publicação local autocontida em pasta nova confirmou executável e coreclr em formato PE32+ x86-64, `runtimeconfig.json` com Microsoft.NETCore.App e Microsoft.WindowsDesktop.App 10.0.16 embarcados e 274 arquivos, sendo `samples/example.plt` a única arte. O executável não foi iniciado em Windows; a organização final de licenças e o ZIP do candidato são objeto de #32.

Nunca reutilize arquivos de uma publicação anterior. Confira arquitetura, conteúdo, runtime incluído, licenças, exemplo sintético e manifesto de integridade, separadamente do teste interativo. Um pacote autocontido não é atualizado pelo runtime instalado na máquina: para cada patch de segurança .NET 10, atualize o SDK, reexecute os testes, gere novo pacote em pasta limpa e valide antes de distribuir. Não ative versionamento/release automático (#23).

Se houver regressão, interrompa entrega, preserve candidato e evidências e proponha reversão por novo PR (sem reescrever histórico); o pacote histórico .NET 8 não é candidato de produção porque seu runtime encerrou suporte. Reconfira compatibilidade e integridade do runtime mais recente após reparo.

**Pendências:** CI da proposta, revisão independente, inicialização offline sem SDK em Windows x64 limpo (#32), testes interativos da GUI e homologação DAHAO (#6). Não enviar arquivos sintéticos à máquina.
