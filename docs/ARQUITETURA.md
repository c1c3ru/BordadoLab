# Arquitetura — BordadoLab

> Documento de arquitetura do repositório `c1c3ru/BordadoLab`, lido da `main`
> (commit `3a99e188`, após o merge da PR #62). Fonte de comportamento:
> `SPEC.md`. Este documento descreve a estrutura do código como ela é;
> onde o comportamento é experimental ou não validado, isso está dito
> explicitamente.

## 1. Visão geral

O BordadoLab é um aplicativo experimental para Windows que transforma
contornos DXF e PLT em uma prévia de bordado. O operador importa um desenho
vetorial em milímetros, escolhe materiais (linha, lantejoulas, miçangas),
gera uma simulação geométrica e a confere em CSV; opcionalmente exporta
DST experimental para inspeção (nunca para uso direto na máquina).

O que o aplicativo **faz**:

- Importa DXF ASCII 2D e PLT/HP-GL e identifica contornos fechados e abertos (`Core/DxfImporter.cs`, `Core/PltImporter.cs`).
- Simula preenchimento Tatami (linha) e centros de lantejoulas/miçangas em malha hexagonal, com regra par-ímpar para buracos e ilhas (`Core/FillPlanner.cs`, `Core/MaterialPlan.cs`).
- Exporta CSV de simulação e dois perfis experimentais de DST (linha e adornos) para inspeção (`Core/SimulationCsv.cs`, `Core/DstExport.cs`).
- Relê o DST gravado e o compara com o plano antes de criar o arquivo de destino, confere o bastidor e revisa cobertura e sequência (`Core/DstVerifier.cs`, `Core/DstFile.cs`, `Core/HoopCheck.cs`, `Core/CoverageAnalyzer.cs`, `Core/DstSequenceReview.cs`).
- Oferece prévia, comparação DXF/PLT, inspeção DST somente leitura e diálogos de revisão na interface WinForms (`Desktop/`).

O que o aplicativo **não faz**:

- Não exporta DHE. Não há codificador DHE no repositório; a especificação do formato está apenas parcialmente documentada (`docs/DHE_EVIDENCE_BL005.md`, `docs/DHE_MATERIAL_CORRELATION_BL005.md`, `docs/DHE_DECODE_BL005.md`).
- Não controla a máquina de bordar, não envia comandos a ela e não decide cortes, arremates, trocas de agulha/linha, compensação de tração ou sequência industrial. O Tatami é horizontal e os trajetos são independentes; saltos entre trajetos não significam corte.
- Não fecha contornos abertos automaticamente, não une anéis sobrepostos e não presume intenção do operador a partir da geometria.
- Não homologa equipamento, perfil ou arquivo para produção. Todo DST gerado é experimental, para inspeção, e o nome do arquivo de destino termina em `-experimental.dst`.
- O CI não publica: a release sai de `release.yml`, depois que o CI da `main` passa e só para versão ainda sem tag ([RELEASE.md](RELEASE.md)). O CI gera e verifica um pacote de QA descartável sem anexá-lo (`tools/qa_package.py`); só o workflow manual `qa-candidate.yml` anexa o ZIP como artefato temporário (14 dias).

## 2. Camadas e dependências

```
Desktop  (WinForms, net10.0-windows)  ──► Core (net10.0)
   │                                        ▲
   └─ referencia Core.csproj                │ nenhuma referência a WinForms
Tests    (console, net10.0)       ──► Core
UiTests  (WinForms, net10.0-windows) ──► Desktop (via reflexão) + Core
tools/   (scripts Python/PowerShell e dois projetos de medição)
```

- **Core** (`Core/Core.csproj`, `net10.0`): contratos, importadores, geometria, preenchimentos, CSV e DST. Não tem nenhuma dependência NuGet de terceiros e não referencia WinForms: nenhum arquivo de `Core/` importa `System.Windows.Forms` (`Core/Core.csproj`). É compilável e testável no Linux; só a interface exige Windows.
- **Desktop** (`Desktop/Desktop.csproj`, `net10.0-windows`, `UseWindowsForms`, `WinExe`, `AssemblyName BordadoLab`): referência a `Core.csproj` e inclui `samples/example.plt` como conteúdo copiado para a saída. Recebe os importadores por injeção no construtor de `MainForm` (`IDrawingImporter`).
- **Tests** (`Tests/Tests.csproj`, `net10.0`, executável de console): referência a `Core.csproj`; inclui `samples/FRUTAS.dxf` e `samples/FRUTAS.plt` apenas se existirem localmente (`Condition="Exists(...)"`) — as amostras reais ficam fora do repositório.
- **UiTests** (`UiTests/UiTests.csproj`, `net10.0-windows`, executável): referência a `Desktop.csproj`; carrega `BordadoLab.Desktop.MainForm` por reflexão e exercita os controlos reais na thread STA.
- **tools/**: `verify_dst.py`, `verify_windows.ps1`, `verify_package.ps1`, `qa_package.py`, `qa_delivery.py`, `inspect_dhe.py`, `decode_dhe.py`, `LEIA-ME-QA.txt` e os projetos `Bl022Paint` e `Bl022Bench` (medição de prévias; o conteúdo de `Bl022Paint`, `Bl022Bench`, `qa_delivery.py`, `inspect_dhe.py`, `decode_dhe.py`, `verify_package.ps1` e `LEIA-ME-QA.txt` não foi lido em detalhe — ver "Por confirmar").
- **Configuração**: `global.json` fixa o SDK `10.0.100` com `rollForward: latestFeature`. Todos os projetos usam `ImplicitUsings`, `Nullable` e `TreatWarningsAsErrors`.
- **Dependência externa de QA, não do aplicativo**: `pyembroidery==1.5.1`, usada só em `tools/verify_dst.py` para ler o DST sintético de forma independente. O aplicativo não depende dela.

Regra de arquitetura registada em `GOVERNED-AGENT.md`: geometria, conversão de unidades e validação ficam em Core; seleção de arquivos, apresentação e interação ficam no Desktop; um leitor de comandos de máquina tem de preservar os eventos e a sua ordem.

## 3. Fluxo de dados fim a fim

```
DXF / PLT ──► importador ──► Drawing ──► MaterialPlan ──► CSV
   (arquivo)   (validação     (contornos)   (Tatami +      (simulação)
                estrutural)                 adornos)
                                             │
                                             └─► DstExport.Encode[Decorations]
                                                     │ bytes em memória
                                                     ├─► HoopCheck + DstSequenceReview
                                                     │   (revisão antes do destino)
                                                     └─► DstFile.SaveNew
                                                         (temporário → DstVerifier.Check
                                                          → mover sem sobrescrever)
```

1. **Abertura** (`Desktop/Program.cs`, `MainForm.LoadDrawing`): o arquivo (limite de 32 MB) é lido por `CdrImporter`, `DxfImporter` ou `PltImporter` conforme a extensão, numa tarefa em segundo plano com token de cancelamento. Cada importação começa sem materiais marcados e sem plano anterior.
2. **Importação** (`Core/DxfImporter.cs`, `Core/PltImporter.cs`): o importador valida a estrutura inteira antes de construir qualquer contorno e produz um `Drawing` — uma lista de `Contour` (`Kind`, `Points`, `Closed`). Só contornos explicitamente fechados e com área não nula entram no preenchimento; caminhos abertos são excluídos e mostrados tracejados na prévia.
3. **Plano** (`Core/MaterialPlan.cs`, `Core/FillPlanner.cs`): `MaterialPlan.Create(Drawing, MaterialOptions)` gera trajetos Tatami e/ou centros de adornos. A seleção vale para toda a arte. Tatami e adornos usam uma única malha dimensionada pelo maior diâmetro (com reserva de 0,2 mm por lado quando pedida para DST); quando lantejoulas e miçangas estão juntas, os centros alternam na mesma malha. Com miçangas no contorno, `Core/OutlinePlanner.cs` substitui essa malha: `Beads` põe as miçangas nas linhas, `Rows` procura as posições das lantejoulas e a ordem de fixação, e `Fillers` ajusta miçangas e acrescenta outras nos vãos. Qualquer mudança de material ou parâmetro invalida o plano anterior.
4. **Simulação CSV** (`Core/SimulationCsv.cs`, `Core/MaterialPlan.cs`): `SaveNewCsv` grava num arquivo temporário e move para o destino sem sobrescrever. O CSV é só simulação: a ordem das linhas não é a sequência da bordadeira.
5. **Codificação DST** (`Core/DstExport.cs`): os trajetos do plano são quantizados na grade de 0,1 mm (arredondamento do décimo mais próximo, metade afastando de zero) e serializados em bytes em memória — cabeçalho de 512 bytes, registros de 3 bytes, fim único. Deslocamentos acima de 12,1 mm por eixo e sobreposição colinear entre trajetos distintos após a quantização são rejeitados; a simulação e o CSV continuam disponíveis.
6. **Revisão antes do destino** (`Desktop/Program.cs`, `ReviewAndSaveDst`): os bytes são relidos com `DstReader` e avaliados por `HoopCheck` (bastidor) e `DstSequenceReview` (sequência); o `HoopDialog` exibe as dimensões da arte e do percurso e exige a área útil ou ciência explícita para prosseguir.
7. **Gravação conferida** (`Core/DstFile.cs`): o DST é gravado num arquivo temporário na pasta de destino, fechado, relido do disco e comparado com o plano por `DstVerifier`; só então é movido para o destino (nunca sobrescreve). Em divergência, falha de gravação, cancelamento ou colisão de nome, o temporário é removido e os arquivos existentes são preservados.

Cancelamento cooperativo: `CancellationToken` é passado por todos os métodos públicos do Core e pela interface. No Desktop há uma única operação ativa (`BeginWork` recusa uma segunda); o botão "Cancelar operação" sinaliza o token, e fechar a janela durante um trabalho pede cancelamento e exige nova tentativa após o término (`Desktop/Program.cs`).

## 4. Componentes do Core

Todos em `BordadoLab.Core`, sem dependência de WinForms. Responsabilidade de cada arquivo:

- `Contracts.cs` — Tipos de dados partilhados: `Pt` (ponto 2D em mm, com operadores), `Contour` (tipo, pontos, fechado), `Drawing` (contornos, com `ClosedCount`/`OpenCount`), `TatamiRun`, `SequinPlan` e a interface `IDrawingImporter` (`Read(TextReader, CancellationToken)` → `Drawing`).
- `DxfImporter.cs` — Importador DXF ASCII 2D: valida HEADER e ENTITIES antes de extrair geometria, exige `$INSUNITS=4`, aceita `LINE`, `CIRCLE`, `SPLINE` e `LWPOLYLINE` reta. SPLINE é avaliada por de Boor racional e aproximada por poligonal com erro máximo garantido de 0,01 mm; CIRCLE usa segmentos com flecha de até 0,01 mm. Limites: 500.000 pares, 100.000 vértices, ±100.000 mm.
- `CdrImporter.cs` — Leitor de curvas do CDR em ZIP (CorelDRAW): percorre os blocos RIFF, converte Bézier e B-spline em poligonais com erro de até 0,01 mm e recusa o arquivo se as medidas não conferirem com as gravadas nele.
- `PltImporter.cs` — Importador PLT/HP-GL (40 unidades/mm): comandos `IN`, `PU`, `PD`, `PA`, `PR`, `SP0`/`SP1` e metadados `VS`/`PW`/`WU0`/`LT`; só a caneta 1; sem arcos nem transformações de escala. Um trajeto só fecha se o fim coincidir exatamente com o início e houver área não nula. Limites: 8.000.000 de caracteres, 100.000 vértices, ±100.000 mm.
- `FillPlanner.cs` — Geração geométrica: `Tatami` (linhas horizontais espaçadas, direção alternada, pontos subdivididos pelo comprimento máximo, regra par-ímpar nos cruzamentos), `Ordered` (os mesmos trajetos com menos viagens entre partes da arte, BL-042) e `Sequins` (centros em malha hexagonal com passo diâmetro+folga, centro a pelo menos um raio de todas as bordas). Limites: 100.000 linhas, 500.000 itens, 120.000.000 de unidades de trabalho.
- `MaterialPlan.cs` — Simulação por arte: combina Tatami e adornos a partir de `MaterialOptions` (materiais, espaçamento, comprimento máximo do ponto, diâmetros, folga, reserva para fixação). Expõe `CanExportDst` (só linha isolada não vazia) e `CanExportDecorations` (reserva + adornos); grava o CSV com temporário e `File.Move` sem sobrescrever.
- `SimulationCsv.cs` — Escrita do CSV de simulação (cabeçalho `tipo_simulacao,trajeto,indice,x_mm,y_mm,diametro_mm`; tipos `tatami`, `lantejoula`, `micanga`; cultura invariante, 5 casas decimais).
- `DstExport.cs` — Codificador DST experimental, perfis separados de linha (`Encode`) e adornos (`EncodeDecorations`): quantização 0,1 mm, saltos subdivididos em passos de até 12,1 mm, rejeição de sobreposição colinear entre trajetos distintos (ordenação O(n log n)), fixação de adornos com código 1–15 e lado do primeiro ponto, cabeçalho de 512 bytes, fim único. Máximo de 500.000 registros.
- `DstReader.cs` — Leitor DST somente leitura: analisa o cabeçalho (`LA`, `ST`, `CO`, limites, posição final) e os registros de 3 bytes em eventos (`Stitch`, `Jump`, `ModeJump`, `ModeToggle`, `ColorChange`, `End`), com estado de modo, limites observados e sinalizações `CountDiffers`, `BoundsMatch` e `EndMatches`.
- `DstVerifier.cs` — Verificador independente do DST gravado: reimplementa os eventos esperados a partir do plano e da seleção (sem usar `DstExport`), compara registro a registro e o cabeçalho byte a byte; na primeira divergência indica o número do registro (a partir de 1) ou o campo do cabeçalho. Vale só para o perfil escrito pelo aplicativo.
- `DstFile.cs` — Gravação conferida: escreve o DST num temporário, relê-o do disco com `DstVerifier.Check` e só então move para o destino, que tem de ser novo e terminar em `-experimental.dst`.
- `DstSequenceReview.cs` — Revisão da sequência dos registros reais: contagens de pontos, saltos, saltos em modo especial, alternâncias e mudanças de cor; grupos de saltos convencionais contíguos (origem, destino, comprimento, antes/depois da primeira costura); classificação de ordem (`Inconsistent`, linha, adornos ou misto). `IsMachineApproved` é sempre `false`: saltos não implicam corte ou troca de agulha.
- `HoopCheck.cs` — Conferência do bastidor: `HoopArea.Parse` (largura, altura e origem, em mm decimais com até 2 casas; os quatro campos ou nenhum) e `HoopSetup.Parse` (referência de equipamento/bastidor obrigatória quando há área). `Evaluate` devolve `Unknown` (sem área), `Inside` ou `Outside` com a primeira violação (número do registro a partir de 1; origem anterior ao percurso é a posição 0). Não desloca o desenho nem aprova o equipamento.
- `ContourOwners.cs` — Atribui um ponto ao menor contorno fechado que o contém; usado por `MaterialPlan` para manter só os contornos escolhidos e pela prévia para identificar o clique (BL-029).
- `OutlinePlanner.cs` — Miçangas sobre as linhas dos contornos (cantos primeiro, passo regular, uma fileira por linha comum ou no meio de partes estreitas) e lantejoulas sobrepostas em fileiras retas ou anéis que se curvam em conjunto, com peças a mais nos vãos; posições livres só quando cobrem mais; mede a porcentagem de fundo coberto e a de toda a área, com a borda, e guarda o início de cada cadeia de fixação (BL-030, BL-035 a BL-037, BL-039 a BL-041, BL-043 e BL-044). `SequinPattern` limita a escolha ao padrão pedido.
- `CoverageAnalyzer.cs` — Diagnóstico de cobertura por contorno, sem modificar geometria ou plano: classifica cada anel em `OpenExcluded`, `Fillable`, `Hole`, `Ambiguous`, `Unresolved` ou `NotChosen` (profundidade par/ímpar, grupos por caixas sobrepostas), atribui as posições do plano à região preenchível mais interna e assinala regiões sem posição por material. Orçamento de 20.000.000 de passos: ao exceder, todas as classificações fechadas são descartadas e o relatório indica `BudgetExceeded`.
- `DecorationProfile.cs` — Escopo declarado de cada trabalho com adornos: equipamento, firmware e dosador (declarativos e opcionais), materiais com diâmetro, código e lado, presença de Tatami e geometria de fixação `circular-symmetric-reserve-v1`. `Letters` mapeia cada código (1–15) para letras A–D; `Compare` indica `NotRecorded`, `Incomplete`, `DifferentScope` ou `MatchingScope` face a uma evidência externa. Não existe cadastro de evidências nem de perfis homologados no aplicativo.
- `DrawingComparison.cs` — Comparação DXF/PLT com os mesmos parâmetros: calcula Tatami e lantejoulas dos dois desenhos, uni os limites (`SharedBounds`) e oferece `FitScale` para exibir ambos na mesma escala e origem, sem alinhamento automático.

## 5. Componentes do Desktop

Janela principal e diálogos em `BordadoLab.Desktop` (WinForms). `MainForm` recebe os dois importadores no construtor; todos os trabalhos longos correm em `Task.Run` com o token da operação ativa.

- `Program.cs` — Ponto de entrada (`[STAThread]`, `Application.Run(new MainForm(new DxfImporter(), new PltImporter()))`) e `MainForm`: etapas no alto, cartões de materiais e parâmetros, conversão, prévia com resultados e os menus Ferramentas (exemplo, instruções, comparar, inspecionar DST, atualizar) e Mais opções (exportar CSV/DST) (BL-032). Orquestra importação, simulação, cobertura, exportações e cancelamento; invalida o plano a cada mudança de material ou parâmetro; só habilita cada exportação quando o plano correspondente é válido.
- `MainForm.Update.cs` e `UpdateDialog.cs` — Aviso e instalação da última release; a consulta, o download e a troca ficam em `Core/AppUpdate.cs` (BL-028).
- `Theme.cs` e `ThemedControls.cs` — Cores, com as do Windows em alto contraste, e controles da janela principal: cartão, botão com menu, chave, etapa e legenda (BL-032).
- `WelcomePanel.cs` — Instruções na área da prévia enquanto não há desenho aberto (BL-027).
- `AppWindow.cs` — Base de todas as janelas: escala manual por DPI aplicada uma única vez ao carregar (`AutoScaleMode.None`; fator `DeviceDpi/96`), quebra de textos na largura disponível e garantia de que nenhuma janela abre maior que a área útil do tela.
- `PreviewCanvas.cs` — Prévia do desenho e do plano: contornos fechados/abertos, trajetos Tatami, centros de adornos, régua em mm, com cores distintas por tipo (vermelho tracejado para abertos excluídos).
- `RealisticPieces.cs` — Peças ilustradas da visão realista; usadas pela prévia e pela legenda (BL-033).
- `CachedPreview.cs` — Base das prévias com cache de imagem: repintar sem mudança copia a imagem; quando só o tamanho muda e o desenho demora mais de 30 ms, mostra a imagem ajustada e redesenha uma vez, 150 ms após o último redimensionamento.
- `DecorationDialog.cs` — Diálogo de DST de adornos: saídas A–D em botões, que somam o código 1–15, e lado do primeiro ponto por material (BL-031); campos declarativos de equipamento, firmware e dosador, recolhidos; aviso de letras partilhadas (saídas em comum) com confirmação explícita; sem códigos predefinidos e sem memorização entre trabalhos.
- `CoverageDialog.cs` — Revisão de cobertura por região: lista virtualizada por contorno (diagnóstico e posições por material), escolha dos contornos a bordar (BL-029) e prévia com realce e clique; se houver avisos, o avanço para salvar exige ciência explícita.
- `HoopDialog.cs` — Conferência do bastidor antes de salvar o DST: dimensões da arte e do percurso, primeiro registro, primeira costura e posição final, resumo da sequência e prévia (`HoopPreview`) com área útil, limites do percurso, origem e primeira saída. Salvar exige área dentro dos limites ou ciência explícita.
- `DstInspectionForm.cs` — Inspeção DST somente leitura: contagens por tipo de registro, comparação de `ST`/`CO`/limites/posição final do cabeçalho com os registros lidos e prévia (`DstPreviewCanvas`) com filtros de saltos e saltos em modo especial.
- `ComparisonForm.cs` — Comparação lado a lado DXF/PLT na mesma escala e origem, com métricas de cada desenho, diferença de dimensões e contagens, e modos de exibição (contornos, Tatami, lantejoulas).
- `SequenceDialog.cs` — Detalhe das ligações de fio: resumo da revisão de sequência e lista virtualizada dos grupos de saltos convencionais (registros, tipo, saída, entrada, distância), distinguindo a aproximação inicial das ligações após a primeira costura.

## 6. Saídas e formatos

| Saída | Formato | Notas |
| --- | --- | --- |
| CSV de simulação | `tipo_simulacao,trajeto,indice,x_mm,y_mm,diametro_mm` (`Core/SimulationCsv.cs`) | Só análise. Tipos `tatami`, `lantejoula`, `micanga`. A ordem não é a sequência da bordadeira. |
| DST de linha | DST experimental (`Core/DstExport.cs`, `Encode`) | Só Tatami isolado. Cabeçalho `LA:BORDADOLAB`, `ST` com a contagem, `CO: 0`. Grade 0,1 mm; deslocamento máximo 12,1 mm por eixo; até 500.000 registros; fim `0xF3`. |
| DST de adornos | DST experimental (`Core/DstExport.cs`, `EncodeDecorations`) | Exige reserva de 0,2 mm por lado e códigos 1–15 distintos por material. Cabeçalho `LA:TESTE-ADORNOS`. Cada peça: salto até à fixação, ponto, alternância de modo, salto especial até ao centro, `código − 1` saltos zero, ponto oposto, alternância. |
| DST lido | Qualquer DST (`Core/DstReader.cs`) | Somente leitura e inspeção; sem conversão para contornos nem reexportação. |
| Pacote de QA | ZIP + `MANIFESTO.json` + `.sha256` (`tools/qa_package.py`) | Compilado de um commit identificado, autocontido win-x64, com licenças e verificadores; conteúdo restrito aos seis arquivos próprios mais cópias byte-idênticas do runtime .NET. Não é uma release. |

Formatos de entrada aceites: DXF ASCII 2D em mm (`$INSUNITS=4`; `LINE`, `CIRCLE`, `SPLINE`, `LWPOLYLINE` reta) e PLT/HP-GL (40 unidades/mm; `IN`, `PU`, `PD`, `PA`, `PR`, `SP0`/`SP1`). DHE não é lido nem escrito pelo aplicativo.

## 7. Validações e gates

Validações em camadas, do arquivo de entrada ao arquivo de saída:

1. **Importação**: validação estrutural completa antes de extrair geometria (DXF: seções únicas, `$INSUNITS=4`, entidades suportadas; PLT: comandos suportados, caneta 1, limites de tamanho e coordenadas). Arquivos inválidos são recusados com mensagem; o resultado anterior não pode ser exportado como se pertencesse ao arquivo novo.
2. **Plano**: só contornos fechados com área entram no preenchimento; parâmetros positivos e finitos; limites de linhas, itens e trabalho (`Core/FillPlanner.cs`); planos parciais são recusados.
3. **Grade DST (BL-015)**: quantização 0,1 mm com rejeição de sobreposição colinear entre trajetos distintos e de deslocamentos acima de 12,1 mm, aplicada na codificação antes de abrir a escolha de destino — não é possível gravar um DST inconsistente por estes fluxos.
4. **Cobertura (BL-016)**: diagnóstico por região antes de salvar CSV ou DST; omissões, exclusões ou incertezas exigem ciência explícita.
5. **Bastidor (BL-014)**: conferência do percurso real (bytes do DST) contra a área útil retangular informada, com primeira saída identificada.
6. **Sequência (BL-025)**: revisão das contagens e dos grupos de saltos antes da escolha do destino; incompatibilidades ficam explícitas.
7. **Gravação conferida (BL-018)**: temporário → releitura do disco → comparação evento a evento e do cabeçalho com o plano → mover sem sobrescrever.
8. **Leitura independente**: o CI lê a fixture DST sintética com `pyembroidery` (`tools/verify_dst.py`), que não partilha código com o escritor nem com o leitor do aplicativo.

**Testes** (`Tests/`): runner de console sem framework de testes — uma lista de casos `(nome, ação)`, com linhas `PASS`/`FAIL`, resumo `X/Y passaram` e código de saída não zero em caso de falha (`Tests/Program.cs`). São 17 casos em linha no `Program.cs` mais 20 classes de testes registadas (`SequinGeometryTests`, `DstExportTests`, `DstVerificationTests`, `DstResolutionTests`, `RuntimeParityTests`, `ComparisonTests`, `HoopTests`, `HoopReviewContractTests`, `DstReaderTests`, `SequenceReviewTests`, `MaterialTests`, `DecorationTests`, `DecorationProfileTests`, `FixturePairTests`, `CoverageTests`, `CoverageRowTests`, `ImportStructureTests`, `CurvePrecisionTests`, `CancellationTests`, `DstCancellationTests`). A opção `--synthetic-only` exclui as duas regressões privadas FRUTAS (amostras fora do repositório); `--dst-fixture <caminho>` gera o par de fixtures DST (linha e adornos) para a leitura independente. `dotnet test` isolado não executa esta suíte.

**Interface** (`UiTests/`): harness que executa a janela real na thread STA, com importador PLT controlado e sem automatizar diálogos nativos de arquivo, máquina ou estação do operador. Modos: fluxos do operador e cancelamento, e `--layout` com a matriz de DPI 100%, 125% e 150%.

**Governança** (`AGENTS.md`, `GOVERNED-AGENT.md`): especificação antes da implementação; branch isolada; regressão antes da correção; hook local `.agent/hooks/guard.py` (`pre-edit`, `integrity`, `verify`) a proteger os testes existentes — edição, remoção ou renomeação exige trailer `Test-Change`/`Test-Only` com motivo de pelo menos dez caracteres e revisão humana; revisão independente e aprovação do mantenedor antes de merge ou release; só desenhos sintéticos em PRs, CI e capturas.

**CI** (`.github/workflows/`):

- `ci.yml` (push e pull request, `windows-latest`, permissão só de leitura): job `layout` (build do `UiTests` e fluxos de teclado/layout a 100%, 125% e 150%) e job `test` (suíte sintética com fixture DST, leitura independente com pyembroidery, build do Desktop, fluxos do operador, medição de prévias com `tools/Bl022Paint`, publicação autocontida e verificação de arranque com `tools/verify_windows.ps1`, e construção/extracção/verificação do pacote de QA sem o publicar).
- `governed-agent.yml` (pull request e push fora de `main`, `ubuntu-latest`): `test-integrity` (conferência de `guard.py` contra a base comum) e `guard-tests` (testes unitários do guard em repositórios Git temporários).
- `release.yml` (depois do CI da `main` aprovado, ou `workflow_dispatch` na `main`): se a versão ainda não tem tag, repete os testes, gera e abre o executável e publica o pré-lançamento do commit aprovado. Só o job `publish` tem permissão de escrita.
- `qa-candidate.yml` (só `workflow_dispatch`, só `main`): repete regressões sintéticas, leitura independente, fluxos do operador e medição de prévias; gera e verifica o candidato com `tools/qa_package.py` e `tools/qa_delivery.py` e anexa o ZIP e a soma como artefato temporário (14 dias).

Nota: `ci.yml` usa `actions/checkout@v4`, `actions/setup-dotnet@v4` e `actions/setup-python@v5`; `governed-agent.yml` usa `actions/checkout@v4`; `qa-candidate.yml` fixa por SHA as versões v4/v4/v5. Todas miram o Node.js 20 (depreciado no runner, que as força para o Node.js 24 com aviso). A correção em curso (branch `chore/node24-actions`) cobre `ci.yml` e `governed-agent.yml`; `qa-candidate.yml` não está incluído nesse patch — não confirmado se será atualizado em separado.

## 8. Decisões de arquitetura e limites conhecidos

- **Núcleo sem UI**: toda a geometria, conversão de unidades e validação vive em Core; o Desktop só apresenta e orquestra. Isto permite testar o núcleo no Linux e manter a interface substituível.
- **Sem dependências de terceiros no aplicativo**: o único leitor externo (`pyembroidery`) existe só no QA, fora do código distribuído.
- **Validação por releitura, não por confiança no escritor**: o DST gravado é comparado com uma expectativa derivada do plano por código independente (`DstVerifier`), e o CI relê a fixture com um leitor externo. Um erro do escritor não se confirma a si próprio.
- **Conservadorismo em vez de reparação**: contornos abertos, seções DXF desconhecidas, comandos PLT não suportados e planos inconsistentes são recusados com mensagem, nunca corrigidos silenciosamente. A única "reparação" admitida é a aproximação poligonal de curvas com tolerância garantida de 0,01 mm, recusando a importação quando o limite de subdivisão não a permite.
- **Nada é homologação**: códigos de dispositivo, lados, equipamento, firmware e dosador são declarados pelo operador a cada trabalho; a correspondência de escopo (`DecorationProfile.Compare`) só vincula um escopo a uma evidência externa, e não existe cadastro de perfis homologados no aplicativo.
- **Sutileza documentada no código**: `DstExport` quantiza com `Math.Round(valor × 10, AwayFromZero)`; `DstVerifier` implementa o décimo por truncamento com limiar de 0,5 em `double`, e o seu comentário regista que converter para `decimal` arredondaria primeiro e poderia mudar o décimo. As duas implementações seguem o mesmo contrato (SPEC BL-018), mas por caminhos numéricos distintos — é intencional (independência do verificador) e deve ser preservado.
- **Experimental por desenho**: a versão 0.2 está em desenvolvimento; todos os DST são de inspeção. A validação controlada na DAHAO A15 (issue #6) é física, feita pelo operador na máquina, e está pendente: dimensões, modo de aplicação, dosador e resultados em teste controlado. Sem ela, nenhum formato gerado é certificado.
- **Limites conhecidos**: Tatami horizontal sem arremates, cortes, compensação de tração ou sequência industrial; saltos entre trajetos mantêm o fio ligado e alguns leitores/controladores podem interpretá-los como cortes; a contagem de saltos especiais não representa o número de peças; vãos entre curvas até 0,02 mm estão abaixo da resolução DST e não têm garantia de separação; a análise de cobertura tem orçamento de 20.000.000 de passos e reporta diagnóstico incompleto ao excedê-lo; o pacote de QA deteta troca de arquivos pelo manifesto, mas não prova a origem de um pacote substituído por inteiro (a soma tem de chegar por outro canal).
- **Dados privados**: desenhos e CSVs são dados privados; o `.gitignore` cobre as amostras em `samples/`, e PRs, CI e capturas usam só desenhos sintéticos. As regressões FRUTAS dependem de amostras locais autorizadas e ficam pendentes em clone público.

## 9. Mapa SPEC.md ↔ código

`SPEC.md` é a fonte da verdade do comportamento; cada seção é implementada como indicado. (BL = issue; `#n` = issue no GitHub.)

| SPEC.md | Implementação |
| --- | --- |
| Contratos e critérios (I1, I2, G1, G2, F1, F2, S1, V1, E1, T1, H1) | `Core/DxfImporter.cs`, `Core/FillPlanner.cs`, `Core/MaterialPlan.cs`, `Core/SimulationCsv.cs`, `Desktop/PreviewCanvas.cs` |
| BL-001 — PLT (incremento 0.2) | `Core/PltImporter.cs`, `Desktop/Program.cs` (seleção DXF/PLT, exemplo) |
| Governança de testes (#12) | `.agent/hooks/guard.py`, `.github/workflows/governed-agent.yml`, `GOVERNED-AGENT.md` |
| BL-003 — geometria de lantejoulas | `Core/FillPlanner.cs` (`Sequins`, `Region.Clear`) |
| BL-004 — DST experimental (linha) | `Core/DstExport.cs` (`Encode`), `Core/DstReader.cs`, `tools/verify_dst.py` |
| BL-009 — materiais do operador | `Core/MaterialPlan.cs`, `Desktop/Program.cs` (materiais e parâmetros) |
| BL-010 — DST de adornos | `Core/DstExport.cs` (`EncodeDecorations`), `Desktop/DecorationDialog.cs`, `docs/BL010_DST_ADORNOS.md` |
| BL-024 — fixtures de controle | `Tests/FixturePair.cs` (par de fixtures via `--dst-fixture`) |
| BL-023 — estrutura da importação | `Core/DxfImporter.cs` (`ValidateSections`), `Core/PltImporter.cs` |
| BL-033 e BL-038 — visão realista | `Desktop/RealisticPieces.cs`, `Desktop/PreviewCanvas.cs` |
| BL-032 — tela principal | `Desktop/Program.cs`, `Desktop/Theme.cs`, `Desktop/ThemedControls.cs`, `Desktop/WelcomePanel.cs` |
| BL-026 — abertura de CDR | `Core/CdrImporter.cs`, `Desktop/Program.cs` |
| BL-020 — precisão das curvas DXF | `Core/DxfImporter.cs` (`CurveTolerance = 0.01`, `Spline`, `Circle`) |
| BL-014 — bastidor | `Core/HoopCheck.cs`, `Desktop/HoopDialog.cs` |
| BL-018 — DST gravado vs. plano | `Core/DstVerifier.cs`, `Core/DstFile.cs` |
| BL-017 — mapeamento e evidência | `Core/DecorationProfile.cs`, `Desktop/DecorationDialog.cs` |
| BL-019 — candidato de QA | `tools/qa_package.py`, `tools/qa_delivery.py`, `.github/workflows/qa-candidate.yml`, `docs/BL019_CANDIDATO_QA.md` |
| BL-015 — grade DST | `Core/DstExport.cs` (`RejectOverlaps`, `Quantize`) |
| BL-016 — cobertura | `Core/CoverageAnalyzer.cs`, `Desktop/CoverageDialog.cs`, `docs/BL016_COBERTURA.md` |
| BL-029 — escolha de contornos | `Core/ContourOwners.cs`, `Core/MaterialPlan.cs`, `Desktop/CoverageDialog.cs`, `UiTests/ChoiceScenarios.cs` |
| BL-030 e BL-036 — miçangas no contorno | `Core/OutlinePlanner.cs`, `Core/MaterialPlan.cs`, `Core/DstExport.cs`, `Core/DstVerifier.cs`, `UiTests/OutlineScenarios.cs` |
| BL-044 — padrão e distâncias na tela | `Core/OutlinePlanner.cs` (`SequinPattern`, `LeastEdge`), `Desktop/ThemedControls.cs` (`Slider`, `Choice`), `Tests/PatternTests.cs`, `UiTests/OutlineScenarios.cs` |
| BL-025 — sequência e ligações | `Core/DstSequenceReview.cs`, `Desktop/SequenceDialog.cs` |
| BL-022 — cancelamento e prévias | `Desktop/Program.cs` (`BeginWork`/`CancelWork`), `Desktop/CachedPreview.cs`, `UiTests/CancellationScenarios.cs`, `tools/Bl022Paint` |
| BL-021 — regressão da UI Windows | `UiTests/` (`Program.cs`, `LayoutScenarios.cs`), job `layout` em `.github/workflows/ci.yml`, `Desktop/AppWindow.cs` (escala/DPI) |
| BL-002 — inspeção DST | `Core/DstReader.cs`, `Desktop/DstInspectionForm.cs`, `docs/BL002_DST_READER.md` |
| BL-008 — comparação DXF/PLT | `Core/DrawingComparison.cs`, `Desktop/ComparisonForm.cs`, `docs/BL008_COMPARISON.md` |
| BL-013 — .NET 10 LTS | `Core/Core.csproj`, `Desktop/Desktop.csproj`, `Tests/Tests.csproj`, `global.json`, `docs/BL013_DOTNET10.md` |
| BL-005/BL-007 — DHE | Sem implementação. Só evidência parcial: `docs/DHE_EVIDENCE_BL005.md`, `docs/DHE_MATERIAL_CORRELATION_BL005.md`, `docs/DHE_DECODE_BL005.md`, `tools/inspect_dhe.py`, `tools/decode_dhe.py` |
| BL-006 — validação DAHAO A15 | Sem implementação. Validação física pelo operador; não há código que a represente além dos avisos na UI e dos campos declarativos de `DecorationProfile` |

---

*Leitura de base: `main` em 25/12/2026 (commit `3a99e188`). Se o código mudar, este documento fica desatualizado — a fonte da verdade do comportamento continua a ser `SPEC.md`.*
