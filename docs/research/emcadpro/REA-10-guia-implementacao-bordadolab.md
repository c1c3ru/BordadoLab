# REA-10 — Guia de implementação para o BordadoLab (consolidação do REA do emCADPro 2.10.0.7070)

**Data:** 02/01/2027 · **Estado:** rascunho, não enviado ao Drive nem ao GitHub ·
**Base:** REA original de 21/12/2026 (`REA-emCADPro-mapeamento-arquitetural.md`) e REA-02 a REA-09
(`~/workspace/emcadpro-rea/`) ·
**Escopo:** apenas análise estática dos ficheiros já extraídos do instalador. Nenhum binário foi
executado, nenhum driver/certificado/registo foi instalado, nada do licenciamento HASP/Sentinel foi
tocado, analisado para execução ou neutralizado. Os ficheiros `2-Key.exe`, `dongleext.exe` e
`1 Test Mode Enable UAC Disable.exe` não foram executados nem analisados para execução. Os manuais
de cabeça única (Adobe.PubSec) continuam por ler — nenhuma proteção foi removida.

**O que este documento é:** a consolidação de nove sessões de REA numa só referência de
implementação para o BordadoLab. Não traz análise nova — reúne, com a fonte e o grau de confiança
de cada item, tudo o que as sessões propuseram como contrato, tudo o que continua por validar, e
todas as correções que as sessões fizeram umas às outras, para que o guia não repita versões velhas.
Nada aqui é afirmado como provado para além do grau registado.

**Marcas de confiança:** [Observado] = lido diretamente do ficheiro/recurso; [Inferência] =
deduzido da forma dos dados, sem prova de execução; [Suposição] = preenchimento fraco de lacuna;
[Desconhecido] = não determinável por via estática.

**Estado da série:** REA-02 a REA-05 mergeadas no BordadoLab como PR #110 (main `7c258a0a`,
01/01/2027); REA-06 a REA-08 mergeadas como PR #111 (main `d64b2043`, 02/01/2027), em
`docs/research/emcadpro/`. A REA-09 é rascunho local, a caminho do remoto. Este REA-10 é rascunho
local.

## 0. Identidade do alvo — verificar antes de usar este guia

| Item | Valor [Observado] |
|---|---|
| Instalador | `3-Setup_emCADPro_2.10.0.7070.exe`, NSIS-3 Unicode, 174 membros, 108.992.475 bytes |
| SHA-256 instalador | `7b491f85dadc059678bc40d95804799b8f99e18f947933054d4aeddbca199256` (confirmado no REA-02 por download independente) |
| `emCADPro.exe` | PE32 x86, 14.782.464 bytes, SHA-256 `fe409f39ebba73d520d0fb2fbe8da3fb1313c9d71982c667a7114ae96fa2584e` |
| `English.dll` | 3.874.816 bytes, 803 recursos, 0 exports, versão interna 2.1.0.3239 (mais antiga que a 2.10 — REA-04 §4) |
| `MathLib.dll` | 1.556.480 bytes, 55 exports, linker VS2005, timestamp 12/08/2014 |
| `ImageProcessLib.dll` | 4.894.720 bytes, 2.208 exports |
| `gdiplus.dll` / `zlib1.dll` / `updater.exe` | 609 / 76 exports; updater UPX, 16 descritores de imports |
| Secções do exe | `.text` 7,5 MB, `.rdata`, `.data`, `.vmp0` 28.552 bytes, `.rsrc` 3,9 MB, `.protect` 2,2 MB — entropia ~8,0 em todas exceto `.rsrc` (5,633) |
| Imports legíveis do exe | 30 descritores, 23 DLLs únicas, **115 funções legíveis** — total legível, não total real (REA-02 §2) |

**Regras de uso deste guia [Observado nas fontes]:**

1. **Não copiar implementação proprietária.** Os contratos abaixo descrevem operações e formatos
   observáveis (nomes de exports, estruturas de ficheiros, valores de diálogo) para reimplementação
   limpa. O OpenCV embutido é o 2.4.3 (2012–2013) — mapear para OpenCV 4.x, não copiar a DLL
   (REA-04 §2.6). Os ícones são arte do Dahao (4/8bpp, 2009–2023, com placeholders repetidos) — não
   copiar; reutilizar só a taxonomia (REA-07 §1.5).
2. **Não inferir ausência a partir de tabelas incompletas.** A tabela de imports do exe está
   danificada/ofuscada (7 descritores com ILT/IAT inválidos, delay imports ilegíveis, secções
   `.vmp0`/`.protect`); `ImageProcessLib.dll`, `English.dll` e `zlib1.dll` não aparecem nos imports
   legíveis, mas isso não prova ausência de ligação (REA-02 §2.3).
3. **Os menus ENG e EXE são duas versões, não duas traduções.** A mesma função tem IDs diferentes
   (ex.: Coil `33009` ENG vs `35523` EXE). Qualquer cruzamento tem de indicar de que ficheiro vem
   cada ID (REA-06 §1.3).
4. **O manual é V03, de 2015; o instalador é de 2023.** Tudo o que vem do manual pode ter mudado de
   nome, ícone ou posição na 2.10.0.7070 (REA-03 §1.2).
5. **Bytes `0xCDCDCDCD` / `0xCCCCCCCC` são memória não inicializada serializada** (heap/stack de
   debug do MSVC), não dados de formato. Não os confiar nem reproduzir (REA-07 §2.8).

## 1. Contratos de geometria — MathLib.dll (G1–G11)

**Fonte:** REA-04 §1 (55 exports, todos nomes C++ decorados, funções livres, nenhuma classe
exportada; desmangling manual MSVC, marcado [Inferência]; ordem/sentido exato dos parâmetros
[Desconhecido]). **Limite [Observado]:** o exe só importa 1 das 55 funções na tabela legível —
`MatrixMove` (REA-02 §2.2). O uso real das outras 54 pelo núcleo é [Desconhecido].

Famílias: Bézier 13, Matriz/XFORM 18, Distância/comprimento/ângulo 8, Pertinência 3,
Interseção/retas 10, Retângulo 3. Tipos próprios revelados pelos nomes [Observado nos nomes]:
`tag_POINT`/`tagPOINT`, `tag_RECT`/`tagRECT`, `tag_XFORM`, `tag_STITCHPOINT`, `_LineForm`,
`ShearMode` (enum), `CPoint`/`CRect` (MFC). 11 funções existem em pares de sobrecarga com tipos
gémeos (`tagPOINT`/`tag_POINT`, `CPoint`/`CRect`) — duas gerações de tipos em paralelo. Nenhuma
definição destes tipos está nos exports — tamanhos/campos só por análise dinâmica ou descompilação.

| # | Contrato | Base | Grau | Falta validar |
|---|---|---|---|---|
| G1 | Avaliar ponto de Bézier cúbica por parâmetro t, e valor escalar 1-D | `BezierVal` ×2 | [Inferência] | Ordem dos 4 pontos de controlo; sentido de t |
| G2 | Amostrar Bézier em array de pontos (4 pontos + ponteiro + contagem) | `BzrPtArray` | [Inferência] | Contagem vs espaçamento; ordem de saída |
| G3 | Termos de Bernstein / base de Bézier (4/3/2 doubles) | `BzrTermA/B/C` | [Inferência] | Papel exato de cada termo |
| G4 | Raízes da derivada de Bézier, com array de saída | `BzrDerivatedRoot` | [Inferência] | Dimensão do array; critério de raiz |
| G5 | Contagem de interseções Bézier–reta (`BzrLineCnt` ×2) e retângulo envolvente da curva e do casco convexo (`GetBezierRect`, `GetBzrHullRect` ×2) | `BzrLineCnt`, `GetBezierRect`, `GetBzrHullRect` | [Inferência] | O que conta `BzrLineCnt` (interseções? pontos?) |
| G6 | Teste ponto-em-Bézier (array + contagem + ponto + 2 doubles + int) | `PtInBzr` | [Inferência] | Tolerâncias nos doubles |
| G7 | Transformação afim 2-D por `XFORM`: compor (`MatrixMul`), inverter (`MatrixInvert`), normalizar (`MatrixNorm`, teste `IsMatrixNorm`), transladar (`MatrixMove`, 2 doubles), rodar (`MatrixRotate`, 3 doubles), escalar (`MatrixScale`, 4 doubles), cisalhar (`MatrixShear`, 4 doubles); aplicar a ponto (`MatrixPoint`, `RotatePoint`, `ScalePoint`, `ShearPoint`) e a retângulo (`MatrixRect`) | família Matriz, 18 exports | [Inferência] | `MatrixScale/Shear` com 4 doubles sugerem (sx, sy, cx, cy); `MatrixRotate` com 3 doubles sugere (ângulo, cx, cy) — não provado |
| G8 | Distâncias ponto–reta (`PtLineDist`), ponto–segmento (`PtSegDist`), comprimento entre dois pontos incluindo pontos de ponto (`LenAB` ×3, com `STITCHPOINT`) | `PtLineDist`, `PtSegDist`, `LenAB` | [Inferência] | Unidades; `STITCHPOINT` vs `POINT` |
| G9 | Interseções: reta–reta (`TwoLineIts`), segmento–segmento (`TwoSegIts`), raio–reta (`RayItsLine`), raio–segmento (`RayItsSeg`); reta por dois pontos (`TwoPtLine`); perpendicular (`PtPerpLine`); ponto sobre reta, 1.ª/2.ª interseção (`PtAt1Line`, `PtAt2Line`); ponto–ângulo–reta (`PtAglLine`) | família Interseção, 10 exports | [Inferência] | Valor de retorno int (contagem? booleano?) |
| G10 | Pertinência: ponto em retângulo (`PtInRect` ×2) e em triângulo (`PtInTriangle`); retângulo por dois pontos (`TwoPtRect` ×2); conversão de retângulo de desenho (`ConvertDesignRect`) | `PtInRect`, `PtInTriangle`, `TwoPtRect`, `ConvertDesignRect` | [Inferência] | Semântica de `ConvertDesignRect` |
| G11 | Ângulo entre dois pontos (`CalcAngle`) e ajuste de ângulo a múltiplos de 15° (`angle15`) | `CalcAngle`, `angle15` | [Inferência] | `angle15` casa com o manual: Ctrl restringe linhas a incrementos de 15° (REA-03 §2.3) |

**Contexto no BordadoLab:** o BordadoLab já resolve curvas DXF com erro ≤ 0,01 mm (#33, PR #48).
Estes contratos cobrem o que lhe falta do lado da edição (REA-04 §1.3).

## 2. Contratos de processamento de imagem — ImageProcessLib.dll (I1–I8)

**Fonte:** REA-04 §2 (2.208 exports, 0 sem nome, 0 forwarders). **Decomposição [Observado]:**
API C do OpenCV (`cv*`) 399 (18,0%), C++ `cv::` decorado 1.723 (78,0%), operadores livres `cv::`
64 (2,9%), infra legada 17 (0,8%), **API própria da Dahao só 5 (0,2%)**. Ou seja, 2.203/2.208
(99,8%) são OpenCV. **Versão [Observado, nas strings]:** `General configuration for OpenCV 2.4.3`,
`Install path: C:/Program Files/OpenCV2.4.3/build project/install`, caminhos
`opencv/modules/{core,imgproc,highgui}/src/...`; módulos evidenciados: core, imgproc, highgui,
video (`VideoCapture` 17, `VideoWriter` 23), gpu (`GpuMat` 62), flann, Hough 16. **0 ocorrências**
de SURF/SIFT/ORB/Cascade por palavra-chave — ausência de nome não prova ausência de funcionalidade
[Desconhecido]. Imports da DLL [Observado]: AVIFIL32, MSVFW32, AVICAP32 (captura de vídeo), GDI+.

As 5 funções próprias [Observado]:

| Função | Evidência adicional | Leitura [Inferência] |
|---|---|---|
| `ImageCreateDesignObjectFunc` | só o nome | Criar objeto de desenho a partir de imagem — entrada do fluxo "foto para pontos" |
| `ImageDecreaseColorFunc` | Classes `CDecreaseColorDlg`; string "Decease Image color" (sic) | Reduzir cores (quantização); casa com `Stitch > Photo to Stitches` |
| `ImageSmoothFunc` | Classes `CSmoothDlg`; string `cvSmooth` | Suavizar contorno, por cima de `cvSmooth` |
| `FreeDllDesignContainerMemoryFunc` | só o nome | Libertar a memória do contentor de desenho criado pela DLL |
| `ProcessCamera` | imports AVICAP32/MSVFW32 | Captura por câmara; casa com `File > Input Image By Camera` (menu 129) |

| # | Contrato | Base | Grau | Falta validar |
|---|---|---|---|---|
| I1 | Entrada por imagem: carregar (`cvLoadImage`/`cvDecodeImage`), capturar por câmara (`ProcessCamera`, `cvCreateCameraCapture`) | §2.3, §2.4 | [Inferência] | Parâmetros das 5 funções próprias |
| I2 | Redução de cores (quantização) antes de digitalizar | `ImageDecreaseColorFunc` + `CDecreaseColorDlg` | [Inferência] | N.º de cores; algoritmo |
| I3 | Suavização de contorno (`ImageSmoothFunc` sobre `cvSmooth`) | §2.3 | [Inferência] | Parâmetros |
| I4 | Conversão de cor e limiarização (`cvCvtColor`, `cvThreshold`, `cvAdaptiveThreshold`, `cvEqualizeHist`) | §2.4 | [Inferência] | Parâmetros de limiar |
| I5 | Extração de contornos e simplificação (`cvFindContours`, `cvApproxPoly`, `cvArcLength`, `cvBoundingRect`, `cvContourArea`, `cvConvexHull2`, `cvPointPolygonTest`) — ponte entre imagem e os contornos fechados do Complex filling | §2.4 | [Inferência] | Tolerâncias de aproximação |
| I6 | Filtros e deteção de arestas (`cvCanny`, `cvSobel`, `cvDilate`, `cvErode`, `cvMorphologyEx`, `cvFilter2D`) | §2.4 | [Inferência] | Parâmetros |
| I7 | Transformação geométrica da imagem (`cvWarpAffine`, `cvWarpPerspective`, `cvResize`, `cvFlip`) | §2.4 | [Inferência] | Parâmetros |
| I8 | Gestão de memória do contentor de desenho (`FreeDllDesignContainerMemoryFunc`) — quem cria liberta | §2.3 | [Inferência] | Par criar/libertar se o BordadoLab expuser API nativa |

## 3. Contratos de formato de ficheiro

### 3.1 Contentor comum de 160 bytes — .DHP / .mot / .pat / .seq / .bdr

**Fontes:** REA-06 §5.1 (4 ficheiros, 4 extensões), refinado na REA-07 §2.1 (68/68 ficheiros),
REA-09 §1–§2. **Grau:** [Observado] para o mapa; [Inferência] para a leitura dos campos.

| Offset | Campo | Valor [Observado] |
|---:|---|---|
| 0–3 | Magia ASCII | `.DHP` (.mot/.pat), `.SEQ`, `.BDR` |
| 4–5 | u16 variável | ex. pat `0xD1EF`, mot `0x092A`, seq `0x957A`, bdr `0xD404` |
| 6–7 | u16 | 0, **exceto `.mot` = 1** |
| 8–9 | u16 constante por tipo | mot 2072, pat 1548, seq 1547/1550/1565/1794/1820, bdr 2586 |
| 10–11 | u16 | **2012, exceto alguns `.seq` com 2014** (correção à REA-06 — ver §7) |
| 12–15 | u32 | **tamanho do ficheiro − 160**, em todos (68/68) |
| 16–17 | u16 | `0x0101` |
| 18–19 | ASCII | `"ME"` |
| 20–21 | u16 variável | ex. mot `1f 07`, pat `16 05`, seq `31 05`, bdr `20 08` |
| 24–27 | 4 bytes | 3 bytes variáveis + [27]=0x01 + [28]=0xA0 |
| 29–~155 | zeros | — |

**Hipótese de checksum testada e rejeitada [Observado]:** u32 [24:28] não é CRC32, Adler32 nem soma
dos bytes do payload (REA-07 §2.1). **Contrato de leitura (proposto, a validar):** validar magia +
`2012` no offset 10 + `"ME"` no offset 18 + `tamanho−160` no offset 12, e ler o payload a partir do
offset 160. **Não afirmar** a semântica de [4:6], [8:10], [20:22], [24:27].

### 3.2 Registos de 32 bytes — a unidade de ponto

**Fontes:** REA-07 §2.3–§2.6 (68 ficheiros), REA-09 §1.2, §2. **Grau:** [Observado] para a forma;
[Inferência] para a semântica das flags.

- Cada registo = **4 pares (i32, i32): `[P0, (a,b), P1, P2]`** — P0, P1, P2 são pontos; (a,b) é um
  par de flags. Coordenadas i32 em unidades prováveis de **0,01 mm**.
- **Geometria validada [Observado]:** `Circle.bdr` = círculo de raio ~1000 (20 mm de diâmetro);
  `Rectangle.bdr` = retângulo 50×20 mm, espaçamento 222; `Heart.bdr` = coração 116×60 mm;
  `.seq` = caminhos com espaçamento ~333 (3,33 mm), continuidade confirmada entre registos.
- **Flags (a,b) [Observado; semântica Desconhecida]:** valores (0,0), (1,0), (0,1); nunca (1,1).
  Hipótese a=1 cetim/zigzag vs a=0 run **enfraquecida** (11.pat/12.pat têm (0,0) com poucos
  colineares). b=1 ocorre no máximo 1× por `.seq`, sempre em índice ímpar — possível marcador
  [Desconhecido].
- **Terminador [Observado]:** o último registo de um objeto/secção tem `P1==P2` (geralmente (0,0),
  por vezes uma coordenada obsoleta/stale). **0 ocorrências de `P1==P2` em registo não-final** em 68
  ficheiros (REA-09 §2.3). Exceção: objetos `.pat` com k∈{8,12} e os 3 `.bdr` **não** têm terminador
  — a regra verdadeira é [Desconhecido]; "loop fechado ⇒ sem terminador" é [Inferência fraca].
- **Contrato de leitura (proposto, a validar — REA-07 §2.11):** ler u32[2]=nobj; por objeto, cabeçalho
  de 56 bytes `[56, k, 0, 12, 0,...]` + k registos de 32 bytes; ignorar o 2.º par (flags) para a
  geometria; o último registo (P1==P2) é um terminador, não um ponto de costura; ignorar bytes
  `0xCD`/`0xCC` e a secção [32:68] (segunda metade do cabeçalho do objeto 0 — REA-09 §2.2).

### 3.3 .pat — padrão multi-objeto

**Fontes:** REA-07 §2.5, REA-09 §2. **Grau:** [Observado].

- u32[2] = n.º de objetos. Cada objeto = cabeçalho de 56 bytes `[56, k, flag, 12, ?, f32, ?, f32,
  ?, f32, ?, f32, ?, ?]` + k×32 bytes de registos. Verificado exato em 06.pat (1052 bytes, nobj=6)
  e 02.pat (380 bytes, nobj=2).
- `flag=1` para k∈{8,12}, `flag=0` para k∈{2,3,4,5,6,9} [Observado, semântica Desconhecida].
- **Escala resolvida [Observado]:** coordenadas em 0,01 mm; os spans enormes do REA-07 (x≈−65000)
  eram artefacto de incluir o valor de preenchimento do terminador. Excluído o terminador: 05.pat
  ~9,3 mm, 08.pat ~6,6 mm, 02.pat ~7,8 mm, 15.pat ~4,9×4,2 mm, 17.pat ~9,0×2,0 mm. Os x≈−65000
  são offsets de colocação no espaço da biblioteca.
- Secção [32:68] = segunda metade do cabeçalho do objeto 0: quatro f32 limpos ±(4..7,5) (dois
  vetores 2D quase iguais, magnitude ~8–9,5), slots de lixo/ponteiros e aspeto de ponteiros heap
  (~0x0147xxxx / 0x0280xxxx). Significado [Desconhecido]; hipótese [Inferência]: lixo não
  inicializado de computação anterior.

### 3.4 .mot — motivo multi-secção

**Fontes:** REA-09 §1. **Grau:** [Observado] para a estrutura; [Inferência] para a interpretação.

- Magia `.DHP`; distingue-se por u16 [6:8] = 1 (outros tipos: 0). Cabeçalho de 160 bytes; payload
  com u32[0] = tamanho − 160.
- Cabeçalho do payload: 88 bytes = 22 i32:
  `[len−24, 88, 0, n, x1, y1, x2, y2, C, 0, 18, 1, 0, 0, 0, 0, 0, 1, 1, 0, 0, 0]`, com
  `(x1,y1,x2,y2)` = bounding box em 0,01 mm (y1 > y2), n (i32[3]) = 1–3, i32[23] = offset em bytes,
  relativo a payload+88, da última (principal) secção de registos.
- m = número de secções de registos (1–5). Cada secção = cabeçalho de 32 bytes
  `[2, S, 1, 20, N, 0, 0xCDCDCDCD, 0xCDCDCDCD]` (S = 32×(N+1)) + N registos de 32 bytes (o mesmo
  formato do §3.2) + trailer de 128 bytes + footer de 28 bytes. Total da secção: 32×(N+1) + 156.
- O fim da última secção coincide com o fim do payload em **16/16 ficheiros**.
- Footer final (principal): `[0, 47, 24, x1×100, ymid×100, x2×100, ymid×100]`, com
  `ymid = (y1+y2)/2`, verificado em 16/16. Footer não-final: constante
  `[0, 8, 568, 2676, 1880, 0, 0]` — semântica [Desconhecido].
- Trailer (128 bytes, 32 i32): `[22, 12, 0, 4, A, 5, B, 7, 0, 8, 0, 9, X, Y, 10, X, Y, 19, 16, 0, 0,
  20, 16, 0, 0, 21, 32, 0, X, Y, 0xCCCCCCCC, 0]`; (X,Y) = ponto de preenchimento do terminador,
  repetido 3× [Inferência forte]; restantes campos [Desconhecido].
- **Secções extra = sub-motivos partilhados [Observado]:** byte-idênticas entre ficheiros com o mesmo
  m (ex.: 001–004 partilham secções com N=6, 11, 5, 19). [Inferência]: o `.mot` é um motivo composto
  por m sub-motivos, os primeiros vindos de uma biblioteca partilhada. A contagem `C` (i32[8]) é
  igual a N da secção principal em 12/16 ficheiros; diverge em 001–004 — [Desconhecido].
- Blocos de parâmetros entre secções (gaps de 1392 bytes, primeiro gap `1168 + m×1004` bytes,
  molduras de 502 i16) — semântica interna [Desconhecida].

### 3.5 .seq e .bdr — objeto único

**Fontes:** REA-07 §2.2–§2.3, REA-09 §2.3. **Grau:** [Observado].

- `.seq`: objeto único (u32[2] sempre 1), 29/29 terminam com `P1==P2==(0,0)`. Tamanhos em degraus
  de 64: só 324, 388, 452 e 516 bytes (REA-03 §5).
- `.bdr`: objeto único, 3/3 sem terminador (k=8, 12). Circle e Rectangle têm 612 bytes; Heart 484.
- Payload: `payload_len = 68 + 32×u32[4]` vale para 29/29 `.seq` e 3/3 `.bdr` (REA-07 §2.3).

### 3.6 .mft — configuração de máquina (não métrica de fonte)

**Fontes:** REA-08 §1 (refuta a REA-06 §5.3). **Grau:** [Observado] para a estrutura e os textos;
[Inferência] para as flags; [Desconhecido] para os campos numéricos não confirmados.

- 1.344 bytes = 336 u32; 298/336 u32 idênticos nos 7 ficheiros. **Os 3 "blocos" são texto UTF-16LE
  legível em chinês** — a vista u32 escondia-o (lição de método: perante bytes com muitos `00`
  intercalados, tentar UTF-16LE antes de concluir "empacotado").
- 7 ficheiros = 7 modelos Dahao: 001 XX6 plano; 002 XX6 fita (盘带); 003 XX6 lantejoula simples
  (单金片, registo C diz 右金片 — "lantejoula da direita"); 004 XX6 lantejoula dupla; 005 XX6
  três-em-um (plano + lantejoula + fita); 006 XX6 plano, 500 trocas de cor; 007 **CX9**
  quatro-em-um (plano + lantejoula + fita + toalha 毛巾). Todos: 6 agulhas, 12 cabeças, 850 rpm.
- Mapa de bytes [Observado]: cabeçalho fixo de 23 u32 (0–91); zeros (92–159); registo A (160–359:
  prefixo u32 `0x00980405` + texto, campo de 200 bytes); zero separador (360–363); registo B
  (364–563: mesmo texto, sem prefixo); registo C (564–763: texto "6针12头850转…"); zona
  `1210, 30, 700` (764–775); zona mista int/float (776–895); flags esparsas (896–1035); cauda
  (1036–1343, zeros exceto no 007: `259:1, 260:6, 261–266:3`).
- **Campos confirmados pelo texto [Observado]:** u32[199]=12 (cabeças, = `12头`), u32[201]=850 (rpm,
  = `850转`), u32[198]=250 (500 só no 006, = `500次换色`). Por explicar: `1210, 30, 700, 300.0,
  500, 4.0, 4000.0, 800.0` — `4000.0×800.0` como 400×80 mm (0,1 mm) é só [Suposição].
- **Flags de capacidade [Inferência, correlação forte]:** plano simples (001, 006) tem todas as
  flags a zero; multi-função (005, 007) tem-nas todas ligadas; uma só função tem um subconjunto
  (002 fita: `225=2, 248=1`; 003 1 lantejoula: `225=1, 246=1`; 004 2 lantejoulas: `225=1, 230=1,
  246=1, 247=1`). A atribuição de cada índice a uma capacidade é [Desconhecido]. u32[194]=1 só no
  007 (único CX9). Prefixo `0x00980405` e o `U+00AB` do registo C do 001.mft: [Desconhecido].
- **Contrato (proposto, a validar — REA-08 §1.8):** descodificar os textos como UTF-16LE; aceitar o
  prefixo u32 do registo A; ler 12 cabeças em u32[199] e 850 rpm em u32[201]. **Não usar .mft como
  métrica de fonte** — nenhuma ligação .mft↔.dhf (nenhum tamanho de .dhf ocorre nos .mft; o NSIS
  instala `Font/*.dhf` e `MFT/*.mft` em grupos separados).

### 3.7 .dhf — fontes de Lettering (contentor próprio, por mapear)

**Fontes:** REA-03 §5, REA-06 §5.2. **Grau:** [Observado] só o prefixo.

- 7 ficheiros (Arial 51.360, Batang 100.152, Caiyun 51.308, Hupo 25.576, Lishu 46.096, Xingkai
  52.528, Xinwei 36.384 bytes), entropia 6,12–6,73 (o tipo mais denso).
- Prefixo `44 00 46 00` = "D.F." em UTF-16LE, seguido do nome da fonte em UTF-16LE (Arial, Batang,
  nomes em chinês), seguido de zeros até ~offset 192. Não usam o contentor de 160 bytes do §3.1.
  Formato por mapear além do prefixo.

### 3.8 Paletas .tch — classe A/B por espessura da linha

**Fontes:** REA-02 §4, REA-06 §6, REA-08 §3. **Grau:** [Observado] para as contagens; [Inferência
forte] para a regra; [Desconhecido] para o limiar exato e C/D.

- 60 ficheiros, 17.189 linhas, estados `ok` 17.183 / `ambiguo` 5 / `rgb_invalido` 1 (REA-02, PASS
  reproduzido; regeneração com `paletas.py` byte-idêntica ao `paletas.csv`). Formato UTF-16LE com
  BOM, linhas CRLF, `codigo,catalogo,nome,classe,r,g,b`. Vírgulas finais: 32 registos com um campo
  vazio extra, 381 com dois.
- **A classe é por ficheiro, não por cor [Observado]:** 48 ficheiros só A (16.692 cores), 7 só B
  (492 cores), 0 mistos. Os 7 B: AURIfil Filato Lana 12, Ackerman Isacord 30, Filato Lana - T 12,
  Madeira Burmilana, R-A Card 304-4 (#7 Floss), R-A Card 40e (600D Rayon), R-A Card 70c (SL
  Cotton).
- **Regra proposta [Inferência forte]:** classe = tipo de linha pela espessura — A = standard 40wt
  (e mais finas/especiais); B = substancialmente mais grossa que 40wt (wt ≤ 30, 12wt, floss, 600D).
  6 dos 7 catálogos B confirmados como grossos por fontes externas (12wt lã ×3, Isacord 30wt, floss
  6 cabos, 600D rayon); o 7.º (R-A 70c SL Cotton) não foi confirmado. Nenhum dos 48 catálogos A é
  uma linha grossa conhecida. Armadilha: números no nome do catálogo (`Angelking #6`, `Skylab
  No. 12`, `SSR-6`, `S-55`) são números de produto/cartão, não de peso.
- **Mecanismo confirmado no programa:** manual EN §6.1 (pp. 50–51) — *"Interval deviation is the
  compensation according to the types of embroidery thread. The different types of thread have the
  different thread width."* Diálogo 389 `Auto Spacing` (66 controlos): grupo `Stitch(mm)` com
  tabela Length/Spacing (11 linhas, IDs 1089–1111) e grupo `Spacing Offset` com Thread Type A/B/C/D,
  cada um com campo em mm.
- **Contrato (proposto, a validar — REA-08 §3.5):** ler a classe do `.tch` como tipo por espessura
  (A = 40wt standard, B = grossa/especial); para cor de classe B, alargar o espaçamento de cetim
  (princípio do manual) — com os 0,45–0,5 mm do manual para 30wt como ponto de partida, não como
  facto do programa. Não inferir peso de números no nome do catálogo.
- **6 exceções, causa-raiz nos bytes de origem [Observado] (REA-06 §6.3):** as 5 linhas `?A` têm um
  `?` **literal** no nome (`C a f ? A` em UTF-16LE, provavelmente um `é` perdido — "Café") **e** o
  campo classe em falta (6 campos em vez de 7); a linha Madeira PolyNeon 40:136 tem nome vazio e
  verde `"59  1"` corrupto na origem. Reação do programa a ambas [Desconhecido].

### 3.9 Templates .TPL e configurações

**Fontes:** REA-02 §5, REA-03 §4. **Grau:** [Observado].

- `Normal.TPL` e `Factory.TPL`: XML válido, raiz `Template`, 310 elementos, 81 tipos; diferem a
  partir do byte 611. **As 12 diferenças são todas em `/Template/Default`** (a cópia
  `/Template/Styles/Style` é idêntica); Factory é uma variante de valores por omissão — mais virada
  para lantejoulas (motivo pré-selecionado grupo `a`, motivo `001`, 2000×1598; motor mais pequeno),
  com auto-save ligado e corridas mais curtas. Nenhuma diferença muda a estrutura de input methods
  ou de stitch methods.
- Valores por omissão úteis (Normal.TPL, `/Template/Default/Property/`): Satin `Stitch_Spacing 0.4`,
  `Length 7.0`, `Min_Stitch 0.4`, `Satin_Count 1`, `Auto_Split 1`, `Adjust 100`, `Both_Side 1`;
  Tatami `stitch_length 400` (= 4,00 mm), `space 40` (= 0,40 mm), `stitch_min 40`, `angle 90`,
  `offset_a/b 0.25`, `sequence0 48`, `sequence1 49`, `size_sequence 2`; InputC `width 300`,
  `percent 0.5`, `turning 0.5`, `align 0`; Complex `Angle 0`, `Offset 0`, `OverlapLine 0`; ZigZag
  `Stitch_Space 100`; Contour `space 40`, `length 360`, `offset 25`. O template tem `Property/InputC`
  mas **não há elementos `InputA` nem `InputB`**.
- `playSound="1"` em `/Template/Default/Options/SysProperty` nos dois .TPL — valor persistido da
  opção de som (ver §5).
- `settings.ini` vs `settings_S.ini`: 6 secções, 39 chaves cada; diferem numa única linha — URL de
  atualização `.../emcad/update/...` vs `.../emcad_s/update/...`. `SewConfig.ini` vazio (0 bytes).
- `lng/english.xml` e `lng/chinese.xml`: ambos XML **inválido** na mesma linha 164, no mesmo elemento
  `IDS_RESTORE_EXPLANATION` — fecho corrompido `</<input type="password" ><input type="password" >
  IDS_RESTORE_EXPLANATION>` (coluna 274 EN vs 112 ZH). Causa do conteúdo, não da codificação. Nenhum
  reparo feito.
- Diferença 11 do diff: `fill_style`/`line_width` `-842150451` = `0xCDCDCDCD` — marcador de memória
  não inicializada do heap de debug do MSVC [Inferência]; sugere que o `Factory.TPL` foi gravado a
  partir de valores por omissão não inicializados nesse elemento.

### 3.10 Formatos de saída DHP / DST / DSB / DHA

**Fontes:** REA-03 §2.7 (manual §13.1, p.126), REA-05 §2, REA-06 §4. **Grau:** [Observado] no
manual; [Inferência] na prática de leitura.

- **DHP** guarda toda a informação de desenho (contorno, método de input, propriedades) — formato
  de projeto editável. **DST/DSB** guardam só os pontos em coordenadas relativas — sem contorno,
  método de input ou propriedades. **DHA** tem pontos, linha de cor e cor da agulha, para o sistema
  de controlo Dahao (`*.DHA (DaHao Assistant)` — manual ZH §16.1).
- Diálogo 307 `DST、DSB File Open Options` (12 controlos): `Jump Stitches To Trim`, `Trim Stitch As
  New Object`, `Identify Contour`, `Identify Manual Stitch`, `Sequin Switch As New Object` — a
  abertura DST/DSB identifica contornos e pontos manuais [Inferência a partir dos rótulos].
- Diálogo 726 `U盘输出` (USB output): formatos DST/DSB/TBF/**DHA** — DHE **não** está aqui.
- **.DHE [Inferência / Desconhecido]:** formato (ou variante) de dados de **lantejoulas** da Dahao,
  usado só como um dos dois lados de uma conversão DHA↔DHE no diálogo 739 do exe (grupo
  `转换方式` com rádios `DHE->DHA` `2206` e `DHA>DHE` `2209`; grupo `转换规则` com `8金片转换1/2`,
  `AB珠CD片`, `多色珠子`, `4色珠子2色片`; combos lantejoula atual/destino). Não é formato de
  Abrir/Gravar (não está nos filtros nem na saída USB). Estrutura de bytes, expansão do acrónimo e
  relação exata com o DHA: [Desconhecido] — **não há amostra .dhe no instalador**.

## 4. Contratos de interface — menus, comandos, diálogos

### 4.1 Menus — os dois menus 129

**Fontes:** REA-04 §4.2, REA-06 §1. **Grau:** [Observado].

- English.dll, menu 129: 230 itens, 12 menus de topo (File, Edit, View, Insert, Stitch, Special,
  Arrange, Image, Machine, Language, Window, Help). **Ausentes: Drawing, Display, Transform,
  Travel, Other.**
- emCADPro.exe, menu 129 (chinês): 517 itens, 17 menus de topo — os 12 acima + 图形 (Drawing),
  显示 (Display), 变换 (Transform), 运行 (Travel/Run), 其他 (Other) e 常用 (Common). **Isto resolve
  a divergência da REA-04** (a hipótese "construídos em execução" fica refutada para estes 5).
- O vídeo da REA-04 mostra 15 menus, compatível com os 17 do exe.
- Outros menus: 128 (menu principal reduzido em chinês), 184 (contexto `Function`), 196 (contexto
  `Object Property`, com `Object Sequin Converting...` `33222`), 216 (contexto `Stitch List`), 217
  (contexto `Move Or Paste Here`).

### 4.2 Mapa de comandos — 618 IDs, 52 resolvidos por tooltip na REA-09

**Fontes:** REA-05 §4–§5, REA-06 §2, REA-09 §4. **Grau:** [Observado] para os rótulos de menu e
tooltips; [Inferência] para os cruzamentos posicionais.

- União de menus (ENG + EXE), toolbars e aceleradores: **618 IDs de comando distintos**. Com rótulo
  de menu: 463. Com acelerador: 55. Em toolbars da English.dll: 178 IDs distintos. 89 dos 178
  botões resolvem-se por menu (50%). 257 IDs só existem no menu do exe (chinês).
- **Método-chave da REA-09 [Observado]:** as tooltips dos botões das toolbars estão na `RT_STRING`
  **indexadas pelo ID do comando**: string ID = command ID; bloco = `(ID>>4)+1`, índice =
  `ID & 15`. Verificado com comandos conhecidos (32797 → `平针\n平针(Shift+N)` Run; 32803 →
  `圆形\星形` Circle/Star). Aplica-se à English.dll (826 strings) e ao exe (788 strings).
- **Input A/B/C e Complex Fill [Observado]:**
  - Menu Insert > Embroidery Object (ENG): Input A `32784`, Input B `32782`, Input C `32792`,
    Complex Fill `32795`, Auto Applique `33105`, Lettering `32796`, Run `32797`, Triple Run `32798`,
    Motif Run `32799`, Manual `32802`, Triple Manual `32800`, Circle `32803`, Ring `32804`,
    Star `32989`, Template Design `33255`, Outline `32806`.
  - Toolbar 133 (barra de input, 17 botões): posições 0–1 `32793`/`32805`, 2 Complex Fill `32795`,
    3 Auto Applique `33105`, 4 Lettering `32796`, 5 Input C `32792`, 6 Run `32797`, 7 Triple Run
    `32798`, 8 Motif Run `32799`, 9 Manual `32802`, 10 Triple Manual `32800`, 11–13 `33250`/
    `33248`/`33249`, 14 Circle `32803`, 15 Ring `32804`, 16 Outline `32806`.
  - **Tooltips (REA-09) [Observado]:** `32793` = Input A / 对称输入法 (Symmetric Input);
    `32805` = Input Method B / 非对称输入法 (Asymmetric Input); `33250` = Three Points Arc;
    `33248` = Circle\Ellipse; `33249` = Rectangle. **Isto confirma a hipótese posicional da REA-06
    e passa-a a [Observado]** — mas o menu tem Input A/B com outros IDs (`32784`/`32782`), por
    isso a equivalência toolbar↔menu continua por provar. `33253` (exe, entre Circle e Ring) =
    Pattern / 针迹花样模板. `35740` = 绳绣 (Cord embroidery), menu do exe `插入 > 绳绣`.
- Outros resolvidos por tooltip (REA-09 §4.2): toolbar 150 `32833` = Auto Trace; toolbar 153
  `32811` Reserve\Ignore Last Stitch, `32812` Stop Code, `32814` Left Key Null\Right Key Jump,
  `32815` Stitch Angle, `32818` Cancel(ESC,X), `32844` Auto Jump, `32845` Shortening, `32847`
  Adjust, `33079` Smart Corners, `32851` Trapunto, `32852` User Defined Split, `32853` Gradual
  Spacing, `32854` 3D Shape, `32855` Flexible Split, `32856` Florentine Effect, `32857` Water Wave,
  `35460`–`35463` Straight/Coil/Perpendicular/Island Coil Stitch, `33080` Sequin Config; toolbar 190
  `35427` = Show Start and End Icon; toolbar 192 `32887`–`32890` = Stitch List / Color\Object List /
  Lettering Box / Team List; toolbar 275 `33107` Generate Penetrations, `33108` Generate Borers,
  `33112` Generate TeamNames; toolbar 33251 `33091` Align, `33166`/`33167` Reserved/Unreserved
  Symmetry, `33241` Move Objects, `33256` Run Stitch, `33200` Sequin Fill, `33131` Manual Satin
  Stitch Sequin On/Off, `33233` Snap to Grid, `33230` Input Continuously, `33225` Pencil Input
  Mode; toolbar 605 `35433`–`35436` = Array / Mirror / Circlet / Kaleidoscope; `33245`/`33246`/
  `33247` = Needle Up/Down Halt / Second Origin (só ENG).
- **Por resolver — 35 comandos [Desconhecido]** (REA-09 §4.3): nenhum aparece em menu, acelerador,
  controlo de diálogo ou string. Toolbar 154 `32858` (só ENG, legado); toolbar 239 `33081`;
  toolbar 195 pos 0 `33074`; toolbar 605 pos 2–12 `35437`–`35447` e pos 15–21 `35450`–`35456`;
  toolbars 271–274 `34980`–`34986` + `34990`–`34996`. Os IDs `35448`–`35449` e `34987`–`34989` são
  gaps, não botões. Anomalia: toolbar 33251 tem 8 itens finais com ID `1` (IDOK) — parece
  enchimento/padding, não 8 botões reais.
- **Aceleradores (REA-05 §5):** tabela 128 com 63 entradas + tabela 30997 com 3. Ctrl+Z/Y =
  33067/33068 (Undo/Redo), Ctrl+N/O/S/P e Ctrl+C/X/V = IDs standard MFC. **Shift+M/I/N
  (32838/32837/32797) e U (33100) existem na tabela — consistente com o manual (Tatami/Satin/Run/
  Auto Underlay)** [Inferência; a ligação comando→função não está provada estaticamente]. Não há
  atalho para "preencher" nem para Complex Fill.

### 4.3 Diálogos — inventário e identificação

**Fontes:** REA-04 §4.3, REA-05 §3, REA-07 §3, REA-09 §3. **Grau:** [Observado] para contagens e
controlos; [Inferência] para as identificações por labels/emparelhamento.

- English.dll: **200 diálogos, 4.160 controlos** (196 DLGTEMPLATEEX + 4 standard, IDs 30721–30734,
  um com título chinês `新建` = "Novo"). Classes: STATIC 1.869, BUTTON 889, EDIT 874, spin 362,
  COMBOBOX 123, ListView 25, LISTBOX 10, ComboBoxEx32 5, trackbar 2, tab 1. 107 com título; 93 sem
  título no template.
- emCADPro.exe: **225 diálogos** (221 EX + 4 standard), 83 IDs de diálogo do exe não existem na
  English.dll. A English.dll é a camada de recursos em inglês, não a totalidade da interface
  (REA-05 §1.4).
- **Diálogos focados (controlos transcritos — REA-05 §3.1):** 140 `Complex Fill` (11 controlos: 3
  campos numéricos com spin — Overlapping Rows, Angle, Offset); 139 `Input C Property` (33);
  307 `DST、DSB File Open Options` (12: Jump Stitches To Trim, Identify Contour/Manual Stitch,
  Sequin Switch As New Object); 320 `Fill Stitch` (1 único controlo, um STATIC a cobrir o diálogo);
  241 `Auto Applique` (75: Guide Run / Track / Cover); 376 `General` (45, inclui o checkbox do som
  — ver §5); 458 `Wave` (7: Florentine, Liquid, Normal, Max — **não é áudio**); 389 `Auto Spacing`
  (66: tabela Length/Spacing + Thread Type A/B/C/D em mm); 444 `Start/End Setting` (88, com 9
  rádios 3×3 sobre a foto bmp453 de flores roxas).
- **Os 93 sem título (REA-07 §3, REA-09 §3.2–§3.5):** 55 com identificação alta, 30 média, 8 por
  identificar no fim da REA-07. Famílias: A — páginas de valores de ponto (200 Satin, 220 Tatami,
  350/351/352, 353 Motif Fill, 354/369 Coil, 355, 356 Run, 357 Triple Run, 358 Motif Run, 370, 371
  duas camadas, 391 E-stitch, 400/456/457 seletores de Type, 442 Fill, 454/455 Motif); B — linhas
  compactas (461–485, 2616), emparelhadas com as páginas altas por IDs de controlos partilhados
  (479↔140 Complex Fill 5/5, 461↔139 Input C 3/3, 463↔220 8/8, etc.); C — Radiation/Bartack
  (488–513, 555) com bitmaps de pré-visualização dimensionados (521–554, letras a–g = campos do
  diálogo); D — máquina/acabamento (514 Underlay, 516 Sewing Start, 517 Sewing End, 518 Knife
  Action, 519 Thread Tension/Presser, 556 Bartack, 557 Bartack Half-Moon, 558 Ring, 559 Eyelet/
  Star); E — restantes (487 contentor tabulado com SysTabControl32 [Inferência forte], 575 Corner
  options, 30722 Print, 30723 Print preview toolbar, 189 caixa vazia, 203 lista, 305 preview,
  306 faixa sem texto, 460/485 faixas vazias, 484 tira Stitch Direction, 30734 vazio).
- **Resolvidos na REA-09 [Observado]:** 305 = File Preview/Extract Pattern (DHP/DST); 484 = tira
  "Stitch Direction" (DLGINIT `Outter, Inner` / `从外向里, 从里向外`); **516 vs 517** = Sewing
  Start/End — 516 numa aresta reta (bitmaps 523/524), 517 numa aresta curva (525/527); **556–559**
  = Bartack (standard), Bartack Half-Moon, Ring, Eyelet/Star (parâmetros e bitmaps 567/574/532/529).
  203 = popup de seleção por lista [Inferência]; 460/485 = faixas contentor [Inferência].
  **Por identificar [Desconhecido]:** 189, 306, 30734 (e 203 na função exata).
- **Premissa corrigida na REA-09 [Observado]:** a página Run é a **356** (§5.7 do manual exato);
  "350 vs 355 = Run vs Manual" não se sustenta. 350 = Zigzag ou E-Stitch [Inferência fraca — só
  Spacing; §6.2 e §6.4 dizem que ambos têm "only one option of Stitch Spacing"]; 351 e 352 ficam
  [Desconhecido]; a página do Manual não é identificável (candidatos: páginas "só Type" 400/456/457).
  A secção Forward/Back Count + Single Step do exe aparece em 200/220/350/351/352/355 e não
  distingue 350 de 355.

### 4.4 DLGINIT (tipo 240) — domínios de valores das combos

**Fontes:** REA-05 §4.1 (estrutura empírica), REA-08 §2 (semântica resolvida), REA-09 §3.1
(layout corrigido). **Grau:** [Observado].

- Estrutura: `[u16 ctl_id][u16 msg=0x0403][u32 len][data len bytes]`, repetido, terminador `WORD
  0x0000`. Palavra 2 = `1027` = `0x0403` = **`WIN16_CB_ADDSTRING`** (alias Win16 de `CB_ADDSTRING`);
  palavras 3–4 = o DWORD do comprimento (baixo = `len`, alto = `0`). Confirmado pela Technical Note
  24 do MFC e pelo código `ExecuteDlgInit` (MFC/ATL). Dados em texto ANSI/MBCS (GBK para os itens
  chineses), não UTF-16. Cada registo é `SendDlgItemMessage(A, CB_ADDSTRING, 0, "texto")`.
- Verificação nos dois binários: **61 recursos, 483 registos, todos com `msg=1027`** (206 ENG + 277
  EXE); 0 com `0x0401` (listbox) ou `0x1234` (ComboBoxEx); 0 sem NUL final; 61/61 com parse completo.
- Cruzamento A × combos do diálogo: ENG 22/29 exatos, EXE 15/32. As divergências seguem sempre o
  mesmo padrão — o diálogo tem uma combo extra sem itens DLGINIT, preenchida em execução: no EXE,
  em 10 dos 17 casos é a `1026` (`Stitch Type:`); no ENG, 3 dos 7. **55 diálogos ENG e 61 EXE têm
  combos sem qualquer recurso DLGINIT.** O exe tem DLGINIT mais rico que a English.dll para o mesmo
  diálogo (ex.: recurso 200: ENG só `1086`, EXE `1086, 1091`) — coerente com a REA-06.
- Itens por diálogo (REA-09 §3.1, seleção): 200 → 1086 (Satin Count) `1, 3, 5, 7, 9, 11, 13, 15`;
  241 → 1026 (Stitch Type) `None, Satin, E Stitch, Zigzag`; 483 → 1026 `None, Run, E Stitch,
  Zigzag`; 484 → 1363 `Outter, Inner`; 559 → 1338 (Hole Number) `2-Holes…5-Holes, 4-4…25-25`;
  556/557 → 1311 `Center, Beside Start, 0, 45, 90, 135, 180, 225, 270, 315`; 404 → 1316 `XX6,
  CX8, XX9, Rect, Circle, 250, 500, 1000`; 375 → 1142 `1…6, 中心, 中间, 拐角`; 447 → 1392 `细,
  正常的, 粗, 拐角, 上方, 13, 15, 18, 22, 27, 36`. Só no exe: 350/351/352/355 → 1086 + 1091
  (Forward/Back Count); 368 → 2171 `A, 1, 3, …, 29`; 758/2614 → 258 `不旋转, 旋转0/90/180/270`.
- **Consequência:** o exe é uma build **mais recente** que a English.dll — intervalos alargados (Run
  Count 3…15 → 3…29) e uma secção nova (Forward/Back Count + Single Step) ausente na English.dll.
- Tipo 241 = **TOOLBAR** (MFC): 21 recursos ENG (646 bytes, 239 itens, 8 separadores), 31 no exe.
  Formato: `u16 versão=1, u16 largura, u16 altura, u16 n_itens, n_itens × u16 id_comando`.

### 4.5 Ícones — inventário e o elo que não existe

**Fontes:** REA-06 §3, REA-07 §1. **Grau:** [Observado] para contagens e cruzamento negativo.

- English.dll: 140 RT_ICON (101× 32×32, 36× 16×16, 3× 48×48) + 105 grupos; exe: 87 RT_ICON +
  77 grupos. **227 PNGs convertidos, 0 erros.** Nenhuma entrada de grupo aponta para um ícone em
  falta. Os 77 grupos do EXE são subconjunto da ENG; os 87 IDs de ícone do EXE existem na ENG, mas
  **só 1 tem o mesmo SHA-256** (86 imagens diferentes com o mesmo ID). Os 3 ícones 48×48 são
  byte-idênticos (grupos 438, 466, 467 — pente em arco, pente de barras, leque radial).
- **Placeholders [Observado]:** 34 dos 36 ícones 16×16 da ENG partilham um só SHA-256 (padrão
  azul/preto repetido); o ícone "em branco" prata repete-se 3× na ENG e 2× no EXE. "NOT APPLY"
  (g563, g435, g1648) é texto no próprio ícone.
- **Tiras RT_BITMAP são marcadores em branco [Observado]:** tira ENG 133 (input) é literalmente
  4.896 bytes `0x77` (prata); ENG 143/153/190/605/700/701/702 idem (prata/branco sólido); EXE 133
  tem 14 células brancas + 1 prata. Só a tira 128 (ficheiro) e poucas outras têm ícones reais
  (443 bitmaps convertidos: 160 ENG + 283 exe).
- **Cruzamento negativo [Observado]:** IDs de comando das toolbars **não intersectam** IDs de ícone
  nem de grupo em nenhum ficheiro; a única correspondência recurso↔grupo é o 128 (IDR_MAINFRAME,
  convenção MFC). **Não existe, nos recursos, nenhuma tabela ícone↔comando.** Os ícones coloridos do
  vídeo têm de vir de outro recurso em execução — candidato: os RT_ICON, cujos IDs não intersectam
  os de comando.
- **Ligação real nova [Observado]:** 44 controlos SS_BITMAP nos diálogos da English.dll referenciam
  bitmaps do EXE por ordinal (ex.: 139 Input C → `#atom140/141`; 488–517 → `#atom521`–`#atom567`).
  Os bitmaps 521–554 são desenhos técnicos dimensionados (letras a–g = campos do diálogo).
- Hipóteses por ordem/posição/forma, todas [Inferência]: 30 arcos (grupos 438–467) ≈ 30 itens "Apply
  Style" do menu do exe (35769–35798); grupos 205–235 ≈ desenho/input; 250–254 ≈ playback/travel;
  327–334 ≈ densidade de cetim; 1680 (espiral/corda) ≈ coil; 585 (mão) ≈ pan. **Qual ícone é Input
  A/B/C ou Complex Fill continua [Desconhecido].**

## 5. Som do clique — o que está resolvido e o que não está

**Fontes:** REA-03 §2.8, REA-04 §4.4, REA-05 §1. **Grau:** [Observado] para a checkbox e os WAVs;
[Inferência] para o comportamento; [Desconhecido] para qual WAV toca.

- **Como se desliga [Observado]:** diálogo 376 `General`, controlo **1038, checkbox, texto `Sound
  when Input Desgin` [sic]**, em [17, 121, 120, 10]. É uma opção da página General das opções do
  programa. Desmarcá-la deve silenciar o som ao introduzir pontos — [Inferência]: o comportamento
  em execução não foi observado, e o caminho de menu até esse diálogo é [Desconhecido] por via
  estática. Corroboração: os dois `.TPL` trazem `playSound="1"` em
  `/Template/Default/Options/SysProperty` — o valor persistido dessa opção.
- **Os 3 WAVs [Observado]:** todos RIFF PCM, ~0,09–0,10 s. 347: 2.064 bytes, PCM 8-bit mono
  22.050 Hz, 0,0916 s, pico 64 (−6,0 dBFS), RMS 15,8, dominante 1.604,6 Hz, 61,9% quase-silêncio.
  348: 1.944 bytes, PCM 8-bit mono 22.050 Hz, 0,0862 s, pico 86 (−3,5 dBFS), RMS 27,8, dominante
  696,3 Hz, 58,9% quase-silêncio. 352: 18.060 bytes, PCM 16-bit estéreo 44.100 Hz, 0,1021 s, pico
  à escala total (0,0 dBFS), RMS ~17.400, 0,2% silêncio, dominante **1.703,7 Hz por canal**,
  canais quase idênticos (correlação L/R 1,0; |L−R| máx. 199) mas não mono duplicado. **O exe tem
  os mesmos 3 WAVs byte-idênticos** (mesmos IDs e SHA-256).
- 347/348 são sons diferentes entre si e têm perfil de clique curto [Inferência]; 352 é alto e
  contínuo, mais de alerta [Inferência]. **Qual dos 3 é o clique é [Desconhecido]:** não há nenhuma
  referência textual a `347`/`348`/`352` nem a nomes `.wav` nas strings do exe; o único elo é o
  import `PlaySoundW` (WINMM) no exe.
- Diálogo 458 `Wave` **não** é áudio — é o padrão de preenchimento onda (Florentine/Liquid).

## 6. Procedimento do manual — preencher uma estrela (não validado na 2.10)

**Fonte:** REA-03 §2–§3 (manual V03, 2015). **Grau:** transcrito do manual; a correspondência com a
interface 2.10.0.7070 **não foi verificada** — os ícones no manual são imagens e o `pdftotext` não
extrai os nomes deles.

- **Dois conceitos separados:** input method (criar o objeto: contorno + passos) vs stitching
  method (ponto aplicado ao objeto: direção, intervalo, divisão). Os pontos são gerados
  automaticamente a partir da figura de entrada + método escolhido (manual p.1).
- **Input A** = satin de largura variável (Symmetry); **Input B** = satin radial (Radial Satin);
  **Input C** = satin de largura igual / coluna paralela. **Complex filling** (§5.4) = método de
  input para área fechada de preenchimento: vários contornos fechados em sequência (o 1.º é o
  principal, os seguintes são assistentes que o repelem — é assim que se faz um furo/área em branco,
  §2.4.3); depois ponto inicial (losango), ponto final (cruz) e direção do ponto (segmento entre
  setas); Enter salta os passos restantes e usa os omissos.
- **"Compound Fill" não existe como botão.** A palavra "Compound" ocorre **0 vezes** no manual
  inglês; o termo do manual é **"Complex filling"**. "Compound Filling" é marketing do fornecedor
  para o mesmo termo chinês 复合填充. Na interface, o que existe é `Insert > Complex Fill`
  (REA-04 §3.3).
- **"Star fill" não é preencher uma estrela.** É o ponto radial do input Circle (§5.9): botão
  **direito** no primeiro eixo = preenchimento radial em estrela a partir do centro; botão esquerdo
  = cetim. Uma estrela desenhada como contorno fechado preenche-se com Complex filling + Tatami/Satin.
- **Regra de seleção Tatami vs Satin (§2.3.3):** largura > 4 mm → Tatami (comprimento por omissão
  4 mm); 2–8 mm → Satin; < 2 mm → Run. Satin abaixo de 2 mm parte o fio. **Atalhos (Apêndice 1):
  Shift+M Tatami, Shift+I Satin, Shift+N Run, U Auto Underlay.** Não há atalho para "preencher" nem
  para Complex filling.
- **Procedimento para uma estrela fechada (só segundo o manual):** (i) selecionar Complex filling na
  barra de input do objeto; (ii) desenhar o contorno fechado — botão esquerdo para pontos lineares,
  direito para pontos curvos (§2.4); (iii) Enter para terminar o contorno; Enter outra vez para
  saltar start/end/direction e usar os omissos; (iv) aplicar Tatami com Shift+M se a largura for
  superior a 4 mm, ou Satin com Shift+I entre 2–8 mm; (v) se a estrela tiver um furo, continuar a
  introduzir curvas fechadas assistentes antes de terminar.
- Desenho do contorno: curva de ajuste Bézier; Backspace apaga o ponto anterior, Esc cancela; Ctrl
  restringe linhas a incrementos de 15°.

## 7. Correções acumuladas — o que as sessões corrigiram umas às outras

Ler esta secção antes de citar qualquer REA anterior: estas correções substituem as versões velhas.

| # | Versão velha | Correção | Fonte |
|---|---|---|---|
| 1 | REA 21/12: inventário de imports do núcleo "incompleto" (ferramenta recusou) | A tabela está parcialmente **danificada/ofuscada**: 115 funções legíveis em 30 descritores / 23 DLLs, 7 descritores com ILT/IAT inválidos, delay imports ilegíveis, aviso de executável empacotado, secções `.vmp0`/`.protect` | REA-02 §2 |
| 2 | Orientação de 30/12: procurar o botão "Compound Fill" | **Não existe botão "Compound Fill".** O termo do manual é "Complex filling" (§5.4); "Compound" ocorre 0 vezes no manual EN | REA-03 §3 |
| 3 | Orientação de 30/12: "star fill" = preencher uma estrela | **"Star fill" é o ponto radial do input Circle** (§5.9): botão direito no 1.º eixo. Uma estrela desenhada preenche-se com Complex filling + Tatami/Satin | REA-03 §2.5 |
| 4 | REA 21/12 / REA-02: `.mft` sem identificação; REA-06 §5.3: hipótese "tabela de métricas das 7 fontes .dhf" | **Refutada na REA-08:** os .mft são **configuração de máquina** — texto UTF-16LE chinês, 7 modelos Dahao (XX6/CX9). Nenhum tamanho de .dhf ocorre nos .mft; o 7↔7 é coincidência | REA-08 §1 |
| 5 | REA-05 §4.1: tipo 240 com estrutura empírica `[u16 A, u16 1027, u16 len, u16 0]`, semântica das palavras 2 e 4 [Desconhecido]; parser do REA-05 falhava 28/29 recursos | **Resolvido na REA-08 e corrigido na REA-09:** layout correto `[u16 ctl][u16 msg=0x0403][u32 len][data]`; 1027 = `WIN16_CB_ADDSTRING`; palavras 3–4 = DWORD do comprimento; 61 recursos, 483 registos, 61/61 com parse completo | REA-08 §2, REA-09 §3.1 |
| 6 | REA-04: dominante do WAV 352 = 851,8 Hz, RMS 17.367,1 | **Correto: 1.703,7 Hz por canal**, RMS 17.401,9 (esq.) / 17.332,2 (dir.) — os valores velhos tratavam o estéreo entrelaçado como mono | REA-05 §1.2 |
| 7 | REA-04: 5 menus (Drawing/Display/Transform/Travel/Other) não estão no menu 129 — hipótese "construídos em execução" | **Refutada na REA-06:** estão no **menu 129 do exe, em chinês** (517 itens, 17 menus). Os menus ENG e EXE são duas versões, não traduções | REA-06 §1.2–§1.3 |
| 8 | REA-06 §2.2: 32793/32805 ≈ Input A/B por correspondência posicional [Inferência] | **Confirmado na REA-09 e passa a [Observado]:** tooltips RT_STRING indexadas pelo ID do comando (32793 = Input A / Symmetric, 32805 = Input Method B / Asymmetric). Mas o menu tem Input A/B com outros IDs (32784/32782) — a equivalência toolbar↔menu continua por provar | REA-09 §4.2, §4.4 |
| 9 | REA-06 §5.1: u16 [10:12] = 2012 constante | **Não é constante:** alguns `.seq` têm 2014 | REA-07 §2.1 |
| 10 | REA-07: contagens "fixas" nos .mot (40×85, 20×85, `0x8000`×36, `0xFFFF` ~217–252×) sugerem tabelas fixas | **Escalam com m:** contagem de `0x8000` = `8m−4` (m=1→4 … m=5→36); não são tabelas fixas | REA-09 §1.5 |
| 11 | REA-07: spans enormes dos .pat (x≈−65000) — escala por resolver | **Escala resolvida na REA-09:** coordenadas em 0,01 mm; os x≈−65000 são offsets de colocação no espaço da biblioteca, não coordenadas do desenho | REA-09 §2.1 |
| 12 | REA-07: secção [32:68] do payload como tabela/dados por interpretar | **É a segunda metade do cabeçalho do objeto 0** (campos u32 5–13); o "payload header" são só 12 bytes `[2, len, nobj]` + os primeiros 20 bytes do cabeçalho do objeto 0 | REA-09 §2.2 |
| 13 | REA-07: 516 vs 517 indistinguíveis (mesmos grupos); 556–559 com função exata [Inferência] | **Resolvido na REA-09 [Observado]:** 516 = aresta reta (bitmaps 523/524), 517 = aresta curva (525/527); 556 = Bartack, 557 = Bartack Half-Moon, 558 = Ring, 559 = Eyelet/Star | REA-09 §3.4–§3.5 |
| 14 | REA-07: premissa "350 vs 355 = Run vs Manual" | **Premissa errada:** a página Run é a **356** (§5.7 do manual exato). 350 = Zigzag ou E-Stitch [Inferência fraca]; 351 e 352 ficam [Desconhecido] | REA-09 §3.3 |
| 15 | REA-04 (script intermédio): bitmaps classificados como "wave" | Só os 3 recursos de tipo `WAVE` com cabeçalho RIFF são áudio (o tipo 3 é RT_ICON) | REA-05 §9 |
| 16 | REA-06: parser de menus lia títulos sem o 1.º carácter; parser de diálogos do exe com 223/225 "ok" falsos; Anexo A sem IDs | Corrigidos na própria REA-06 (§1.1, §9): popup sem palavra de ID; assinatura corrigida (225/225 ok, 221 EX + 4 standard); Anexo A regenerado | REA-06 §1.1, §9 |
| 17 | REA-05: parser de diálogos com `off += 18` (struct EX de 12 bytes); parser de aceleradores com formato de 10 bytes; parser do tipo 240 com alinhamento WORD | Corrigidos na própria REA-05 (§9): 200/200 diálogos; ACCEL de 8 bytes; registos DLGINIT contíguos | REA-05 §9 |
| 18 | REA-07: formato GRPICONDIRENTRY com nID como DWORD (16 bytes) | Corrigido: nID é WORD, 14 bytes (`<BBBBHHIH`) | REA-07 §1.1 |
| 19 | REA-08: primeira contagem de paletas usou `r[1]` (`linha`) como ficheiro — 200 "ficheiros" absurdos | Contagem correta usa `arquivo` + `classe` por `DictReader`: 60 ficheiros / 48 A / 7 B | REA-08 §5 |

**Ambiguidades que as correções não fecharam** (não as tratar como resolvidas): emparelhamento
tira↔página 469/471↔354/369 (qual tira vai com qual página Coil); tira 483 (Length+Type) ambígua
entre 355 e as páginas Coil; 462/464 — duas tiras Spacing+Type para um único candidato 350.

## 8. Tabela de pendências — o que só se valida em Windows licenciado e isolado

**Bloqueador de tudo isto:** a pergunta sobre licença/dongle legítimo, feita em 01/01/2027, continua
sem resposta. Sem ambiente Windows com licença legítima do emCADPro, nada abaixo avança. Cada linha
traz o teste concreto que a validaria — não um desejo genérico.

### 8.1 P0/P1 do REA original (REA 21/12 §5, reafirmado em todas as sessões)

| # | Pendência | Estado | Teste concreto de validação |
|---|---|---|---|
| P0-1 | Inventário de formatos públicos DST/DSB e amostras DHP/DHA criadas com licença autorizada | [Desconhecido] — nenhum DHP/DHA de referência no pacote | Criar no programa, com licença, um desenho mínimo (retângulo + círculo) e exportar DHP, DST, DSB e DHA; registar hashes e comparar com os contentores do §3.1–§3.5; nenhum dado de licença capturado |
| P0-2 | Confirmar na interface 2.10.0.7070 a ferramenta Complex filling e os atalhos Shift+M / Shift+I | [Desconhecido] | Abrir o programa, localizar Complex filling na barra de input e no menu Insert; premir Shift+M e Shift+I num objeto e registar o efeito; captura da barra de input |
| P1-1 | Validar o procedimento da estrela (§6) em execução | [Inferência] (só manual) | Executar os 5 passos do §6 num desenho de estrela fechada; registar se Enter salta os passos, se Tatami/Satin aplicam, e se o furo por contorno assistente funciona |
| P1-2 | Confirmar as ligações funcionais por observação dinâmica | [Desconhecido] | Observar em execução as arestas `emCADPro.exe → ImageProcessLib.dll / English.dll / zlib1.dll / updater.exe` (ex.: carregar imagem por câmara → `ProcessCamera`; mudar língua → English.dll) |
| P1-3 | Uso real das 55 funções MathLib; parâmetros das 5 funções próprias ImageProcessLib | [Desconhecido] | Traçar chamadas em execução (ex.: rodar/escalar um objeto → `MatrixRotate`/`MatrixScale`; reduzir cores → `ImageDecreaseColorFunc`) e registar argumentos |
| P1-4 | Validar fluxos normais: importação/exportação, edição, renderização, fontes, preenchimento Tatami/Satin/Complex | [Desconhecido] | Registar importação/exportação DHP/DST/DHA, edição, renderização, fontes e testes de regressão; sem modificação de controlos de licença |

### 8.2 Comandos e interface

| # | Pendência | Estado | Teste concreto de validação |
|---|---|---|---|
| C-1 | 35 comandos sem rótulo (REA-09 §4.3): 32858, 33081, 33074, 35437–35447, 35450–35456, 34980–34986, 34990–34996 | [Desconhecido] | Clicar cada botão das toolbars 605, 271–274, 154, 239 e o primeiro da 195, e observar o modo/ferramenta ativado (e a tooltip em execução, se houver) |
| C-2 | Equivalência toolbar↔menu para Input A/B (32793/32805 vs 32784/32782) | [Desconhecido] | Ativar Input A pela toolbar e pelo menu e comparar o comportamento (mesmo modo? modos distintos?) |
| C-3 | Qual ícone é Input A/B/C ou Complex Fill; se os RT_ICON 32×32 são os ícones das toolbars em execução | [Desconhecido] | Observar as toolbars em execução e registar a ordem/posição dos ícones; passar o cursor e ler as tooltips |
| C-4 | Anomalia dos 8 itens finais com ID `1` na toolbar 33251 | [Desconhecido] | Contar os botões visíveis da toolbar em execução; verificar se existem 8 botões ou se é enchimento |
| C-5 | Diálogos 189, 306, 30734 e função exata de 203 | [Desconhecido] | 189: observar que conteúdo preenche o painel em runtime; 203: que lista mostra; 306: em que janela aparece a faixa; 30734: em que contexto surge o template MFC |
| C-6 | Páginas 350/351/352/355 (Run vs Manual vs Zigzag vs E-Stitch) | [Desconhecido] | Selecionar cada tipo de ponto e ver que página de propriedades abre |
| C-7 | Emparelhamento tira↔página 469/471↔354/369 e tira 483 (355 vs Coil) | [Desconhecido] | Editar um objeto Coil e um objeto da página 355 e ver que tira compacta aparece |
| C-8 | Conteúdo das combos sem DLGINIT (ex.: `1026` Stitch Type em cada diálogo, `1051`, `1198`, `1431/1432`) | [Desconhecido] | Abrir cada diálogo e registar os itens das combos preenchidas em execução |

### 8.3 Áudio

| # | Pendência | Estado | Teste concreto de validação |
|---|---|---|---|
| A-1 | Qual WAV é o clique (347/348/352) e quando toca cada um | [Desconhecido] | Introduzir pontos com o som ligado e registar qual som toca; repetir com cada WAV isolado se o programa o permitir |
| A-2 | Desmarcar `Sound when Input Desgin` (diálogo 376, controlo 1038) silencia o som na 2.10.0.7070 | [Inferência] | Antes/depois: introduzir pontos com a checkbox marcada e desmarcada; registar o silêncio; verificar se `playSound` no .TPL muda para `0` |
| A-3 | Caminho de menu até ao diálogo 376 | [Desconhecido] | Percorrer os menus até encontrar a página General das opções e registar o caminho |

### 8.4 Formatos

| # | Pendência | Estado | Teste concreto de validação |
|---|---|---|---|
| F-1 | Semântica das flags (a,b) dos registos DHP | [Desconhecido] | Gerar no programa objetos Satin, Run, Zigzag e Tatami e comparar os pares (a,b) dos registos gerados |
| F-2 | Regra do terminador (por que k∈{8,12} não tem terminador; o que decide o valor de preenchimento stale) | [Desconhecido] | Gerar `.pat`/`.mot`/`.seq` no programa com vários k e comparar os últimos registos |
| F-3 | Semântica dos blocos de parâmetros `.mot` (trailer, footer não-final, gaps de 1392 bytes, campo `C` divergente em 001–004) e dos 4 floats do cabeçalho de objeto `.pat` (secção [32:68]) | [Desconhecido] | Gerar motivos/padrões no programa e comparar os blocos; variar um parâmetro de cada vez e ver o que muda |
| F-4 | Estrutura do `.DHE` e o que a conversão DHA↔DHE faz aos dados | [Desconhecido] | Observar uma conversão DHA↔DHE (diálogo 739) e capturar um .DHE de amostra, com hash; comparar DHA antes/depois |
| F-5 | Campos numéricos .mft `1210, 30, 700, 300.0, 500, 4.0, 4000.0, 800.0`; atribuição exata das flags .mft (225, 226, 230, 246, 247, 248, 259–266); prefixo `0x00980405`; layout exato do cabeçalho .mft; `U+00AB` do registo C do 001.mft | [Desconhecido] | Selecionar cada modelo de máquina no programa e observar que funções ficam ativas; comparar com as flags; gerar/ler .mft de outra máquina, se disponível |
| F-6 | Limiar exato A/B e significado de C/D | [Desconhecido] | Testar um catálogo de peso entre 30wt e 40wt (ex.: 35wt/36wt, se existir) e ver a classe atribuída; procurar C/D na interface ou na documentação do fornecedor |
| F-7 | Valores em mm dos Thread Types A–D e tabela Length→Spacing por omissão (diálogo 389) | [Desconhecido] | Abrir o diálogo 389 `Auto Spacing` em execução e registar os 4 desvios e as 11 linhas da tabela |
| F-8 | Reação do programa às 6 linhas corruptas das paletas (5× `?A` sem classe; Madeira 1766 com verde `"59  1"`) | [Desconhecido] | Carregar os catálogos afetados no programa e ver se as cores aparecem, são ignoradas ou assumem classe A |
| F-9 | Manuais de cabeça única (EN e ZH) — proteção Adobe.PubSec | [Desconhecido] | Ler num leitor com suporte a Adobe.PubSec (sem remover a proteção); extrair o texto ou documentar o motivo da impossibilidade |

### 8.5 O que NÃO é pendência — está fechado estaticamente

Para não se gastar validação dinâmica no que já está provado:

- Identidade do instalador e hashes dos binários (REA-02 §1).
- Inventário de imports legíveis do exe e diagnóstico da tabela danificada (REA-02 §2).
- Paletas: contagens, regeneração byte-idêntica, causa-raiz das 6 exceções (REA-02 §4, REA-06 §6.3).
- Templates: 12 diferenças Normal vs Factory; valores por omissão (REA-03 §4).
- `english.xml` / `chinese.xml`: causa-raiz do erro (linha 164, `IDS_RESTORE_EXPLANATION`) (REA-02 §5.1, REA-03 §6).
- MathLib: 55 exports listados e desmanglados; ImageProcessLib: 2.208 exports agregados, OpenCV 2.4.3 (REA-04 §1–§2).
- Menus: dois menus 129 (ENG 230 itens / EXE 517 itens); mapa de 618 comandos; 52 resolvidos por tooltip (REA-06 §1–§2, REA-09 §4).
- DLGINIT: semântica resolvida, 483 registos, 61/61 com parse completo (REA-08 §2, REA-09 §3.1).
- Diálogos: 200 ENG + 225 exe com parse completo; 93 sem título identificados (55 alta / 30 média / 8 por identificar na REA-07; 5 dos 8 resolvidos na REA-09).
- .mft: configuração de máquina, 7 modelos, campos confirmados (REA-08 §1).
- Contentor DHP de 160 bytes; registos de 32 bytes; .mot multi-secção; .pat multi-objeto; escala 0,01 mm (REA-06 §5, REA-07 §2, REA-09 §1–§2).
- Som do clique: checkbox 376/1038 e os 3 WAVs caracterizados (REA-05 §1).
- Ícones: inventário de 227; cruzamento negativo ícone↔comando; tiras em branco (REA-06 §3, REA-07 §1).

## 9. Como usar este guia no BordadoLab — ordem sugerida

1. **Leitor DHP (§3.1–§3.5):** é o contrato com mais verificação (68 ficheiros). Implementar a
   validação do cabeçalho + leitura dos registos de 32 bytes + terminador, com testes sintéticos
   gerados a partir dos próprios ficheiros do instalador (Circle/Rectangle/Heart.bdr têm geometria
   conhecida: 20 mm, 50×20 mm, 116×60 mm). Não reproduzir bytes `0xCD`/`0xCC`.
2. **Geometria (G1–G11):** implementar os contratos de Bézier e XFORM como operações próprias
   (o BordadoLab já tem DXF ≤ 0,01 mm); validar contra os casos do §1 antes de ligar ao leitor DHP.
3. **Paletas e Auto Spacing (§3.8):** ler a classe como espessura; aplicar o desvio de espaçamento
   por tipo com os valores do manual como ponto de partida (0,45–0,5 mm para 30wt) e marcar como
   provisório até à validação F-7.
4. **Imagem (I1–I8):** mapear para OpenCV 4.x; o fluxo "foto para pontos" é redução de cores →
   suavização → contornos → Complex filling. Os parâmetros das 5 funções próprias são
   [Desconhecido] — não os inventar.
5. **Interface:** usar o mapa de comandos (§4.2) para a taxonomia de ferramentas (Input A/B/C,
   Complex Fill, tipos de ponto) e os domínios DLGINIT (§4.4) para os valores das combos. Não usar
   os ícones do Dahao; desenhar ícones novos a partir da taxonomia.
6. **Não implementar a partir de [Desconhecido]:** os 35 comandos sem rótulo, as flags (a,b), o
   .DHE, os valores em mm do Auto Spacing e os campos .mft por explicar ficam fora do âmbito até à
   validação dinâmica (§8).

## 10. Ficheiros e referências

- Documentos (em `~/workspace/emcadpro-rea/`): `REA-emCADPro-mapeamento-arquitetural.md` (21/12),
  `REA-02-continuacao-estatica.md`, `REA-03-manuais-e-templates.md`,
  `REA-04-exports-e-interface.md`, `REA-05-strings-dialogos-e-audio.md`,
  `REA-06-comandos-dhe-e-auxiliares.md`, `REA-07-icones-payload-e-dialogos.md`,
  `REA-08-mft-dlginit-e-paletas-ab.md`, `REA-09-mot-pat-e-residuos.md`, este `REA-10`.
- Apoio: `extract/` (174 ficheiros), `rea03/` (manuais extraídos, diff TPL, inventário aux),
  `rea04/` (exports JSON, strings, WAVs), `rea05/` (WAVs extraídos, diálogos JSON),
  `rea06/` (menus/toolbars JSON, 443 bitmaps PNG), `rea07/` (227 ícones PNG, pranchas, DHP JSON),
  `rea08/` (análise .mft/DLGINIT/paletas), `rea09/` (DLGINIT/RT_STRING JSON), `scripts/`.
- No BordadoLab (`c1c3ru/BordadoLab`, `docs/research/emcadpro/`): REA-02 a REA-05 (PR #110, main
  `7c258a0a`), REA-06 a REA-08 (PR #111, main `d64b2043`). REA-09 e este REA-10 são rascunhos locais.

**Entrega:** rascunho local. Nada enviado ao Drive nem ao GitHub; nada mergeado.
