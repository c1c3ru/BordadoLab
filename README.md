# BordadoLab 0.2-dev — protótipo experimental

Digitalização geométrica de bordado a partir de DXF e PLT em milímetros, para
investigação com a Sun Special / DAHAO A15, sem dependência do emCAD PRO.

## Usar no Windows

1. Extraia **todo** o ZIP em uma pasta. Não execute dentro do ZIP.
2. Abra a pasta `Windows-x64` e execute `BordadoLab.exe`.
3. Clique em **Abrir exemplo** para carregar um PLT sintético, ou em **Abrir DXF / PLT…**.
4. Escolha Tatami (linha) ou lantejoulas e ajuste os parâmetros em milímetros.
5. Clique em **Gerar simulação**. Azul = fechado; vermelho tracejado = aberto
   (não processado); verde = simulação.
6. Opcionalmente, salve CSV para inspeção. O CSV não contém comandos de bordado.

A distribuição é autocontida (.NET 8 Windows x64), não exige instalação
separada do runtime. Destinada a Windows 10/11 x64. Não testada em Windows
7/8 ou ARM. Executável não assinado. A compilação cruzada foi feita em
Linux; a interface não foi executada em um Windows real nesta entrega.

## Resultados do arquivo de exemplo

| Medida | Resultado observado em testes |
| --- | --- |
| Dimensões aproximadas | 226,04 × 43,96 mm |
| Contornos explicitamente fechados | 9 |
| Contornos abertos, excluídos | 3 |
| Tatami, linhas 0,4 mm; ponto máx. 3 mm | 615 trajetos / 3.670 posições |
| Lantejoula Ø 3 mm; folga 0,4 mm | 221 centros |
| Suíte automatizada de núcleo e CSV | 11/11 |

O arquivo real permanece local, sem publicação (SHA-256:
`a79c60784de5decebf9474569629a9db1e82ebbded0f3a19a8dfe6d5f356fc37`).
Na origem o anexo materializado estava nomeado FRUTAS(1).dxf.

## Regressão PLT (BL-001)

FRUTAS.plt: 10 fechados, 0 abertos, 226 × 43,925 mm.
Lantejoulas de 3 mm, folga de 0,4 mm: 229 centros geométricos (não comandos).
A suíte completa exige as duas amostras reais locais. Para CI sem dados
privados: `dotnet run --project Tests -c Release -- --synthetic-only`.

## Desenvolver

Requisitos: SDK .NET 8. Projetos sem dependências de terceiros.
Na raiz do repositório, em PowerShell:

```powershell
dotnet run --project Tests -c Release
dotnet build Desktop -c Release
dotnet run --project Desktop -c Release
dotnet publish Desktop -c Release -r win-x64 --self-contained true -o publish
```

O núcleo e a suíte de testes também executam no Linux. A compilação cruzada
para Windows requer os pacotes de referência/runtime (restore). O projeto
Core não usa WinForms ou APIs de plataforma; IDrawingImporter permite
substituir a entrada sem alterar a interface. Classes separadas cuidam de
importação, modelo, cálculo, CSV e visualização. SPEC.md registra critérios
de aceitação e decisões técnicas. Execute os testes com as amostras locais conforme samples/README.md.

## Limitações e cuidados

- Não é um substituto industrial do Wilcom ou emCAD PRO.
- DXF ASCII 2D em mm: suporta SPLINE com pontos de controle e nós,
  LWPOLYLINE sem largura/bulge, LINE e CIRCLE. Entidades não suportadas
  interrompem a importação; reexporte como curvas compatíveis.
- Não interpreta cores, camadas como agrupamentos, HATCH, CDR ou SVG. PLT suporta apenas o subconjunto definido em SPEC.md; comandos de escala e arcos são rejeitados.
- Contornos abertos não são unidos nem fechados automaticamente. No CorelDRAW,
  revise as junções das curvas antes de reexportar.
- Regra par-ímpar para buracos/ilhas sobre todos os anéis, não união booleana
  de objetos sobrepostos; regiões autointersectantes não são corrigidas.
- Splines e círculos são aproximados, sem tolerância CAD garantida para toda
  geometria possível. Conferir a simulação antes de utilizar o desenho.
- Tatami apenas horizontal; sem underlay, compensação de tração, pontos
  de amarração, corte, salto, otimização de sequência ou controle de tensão.
  As trajetórias são independentes. O número de posições não equivale à
  contagem de pontos de uma máquina.
- Lantejoulas são centros/diâmetros geométricos: não há comandos de aplicação,
  controle de dosador, orientação, velocidade ou verificação mecânica.
- Não exporta DST nem DHE. CSV é exclusivamente uma representação experimental
  de simulação. Não renomeie, não importe na controladora e não utilize para
  operação da máquina.
- O teste na DAHAO A15 depende de especificação autorizada de formatos,
  amostras válidas, limites físicos e validação com operador e equipamento.

## Próximas versões

1. Validação Windows e comparação visual com o Wilcom para as frutas.
2. Editor de fechamento manual/revisão e agrupamento por cor, união de formas.
3. Ângulo variável de Tatami, tesselação adaptativa, pausa/ajuste de simulação.
4. Exportador DST com validador independente e testes em ambiente controlado.
5. Estudar formato DHE e comandos de lantejoula com documentação e amostras
   válidas da controladora; não assumir compatibilidade.
