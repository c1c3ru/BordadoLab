# REA-09 — emCADPro 2.10.0.7070: .mot, .pat e resíduos (diálogos e comandos)

**Data:** 02/01/2027. **Âmbito:** continuação estática do REA (REA-02 a REA-08 + REA original de 21/12/2026).
**Base:** `~/workspace/emcadpro-rea/` — `extract/English.dll`, `extract/emCADPro.exe`, manuais em `rea03/`,
inventários de diálogos em `rea05/rea05_dialogs.json` e `rea06/exe_dialogs.json`,
strings em `rea06/exe_strings_rt.json`.

**Limites duros (respeitados):** nenhum binário executado; nenhum driver/certificado/registo instalado;
nada de HASP/Sentinel; `2-Key.exe` / `dongleext.exe` / Test Mode nem executados nem analisados para execução;
nenhuma neutralização de licença; nenhuma remoção de proteção de PDFs; nenhum upload para serviços externos.
Apenas leitura estática (em sandbox via `run-sandboxed` quando aplicável). Nada enviado ao Drive nem ao GitHub,
nada mergeado.

**Método novo nesta sessão (pass 8/9):** parser próprio do diretório de recursos PE + descodificação de
`RT_DLGINIT` (tipo 240) e `RT_STRING` (tipo 6) de ambos os ficheiros. O parser do REA-05 usava o layout
errado para o DLGINIT e falhava em 28/29 recursos; o layout correto é
`[u16 ctl_id][u16 msg=0x0403][u32 len][data len bytes]`, com 2 bytes de terminador no fim de cada recurso.
Com este layout, os 29 recursos (English.dll) e 32 (exe) descodificam-se na totalidade, sem truncaturas.
Scripts: `scripts/rea09_pass8.py`, `scripts/rea09_pass9.py`; saídas: `rea09/rea09_pass8.json`,
`rea09/rea09_pass9.json`. Os passes 1–7 (`.mot`/`.pat`) estão em `scripts/rea09_pass1.py` … `pass7.py`
e `rea09/rea09_pass1.json` … `pass7.json`.

**Marcas:** `[Observado]` = lido diretamente na fonte; `[Inferência]` = dedução com evidência indicada;
`[Suposição]` = preenchimento de lacuna, fraco; `[Desconhecido]` = sem evidência.

---

## 1. `.mot` — estrutura completa [Observado]

O REA-07 não o tinha decodificado (73% de u16 a zero, contagens "fixas"). A estrutura está agora
totalmente decodificada; as contagens "fixas" do REA-07 eram um artefacto de não se ver que escalam
com o número de secções (ver §1.5).

### 1.1 Contentor e cabeçalho

| Campo | Valor [Observado] |
|---|---|
| Magia | `.DHP` (igual ao `.pat`); distingue-se por u16 `[6:8] = 1` (outros tipos: 0) |
| Cabeçalho | 160 bytes; payload com u32 `[0] = tamanho − 160` |
| Cabeçalho do payload | 88 bytes = 22 i32: `[len−24, 88, 0, n, x1, y1, x2, y2, C, 0, 18, 1, 0, 0, 0, 0, 0, 1, 1, 0, 0, 0]` |
| `(x1,y1,x2,y2)` | bounding box em **0,01 mm**, com `y1 > y2` |
| `n` (i32[3]) | 1–3 |
| `C` (i32[8]) | contagem — ver §1.6 |
| i32[23] | **offset em bytes, relativo a payload+88, da última (principal) secção de registos** |

A região de dados começa com `[1, X, 1, 32, 1210, 40, 40, 0, 700, 40, 2, 56, 0, 400, …]`, com `X` a variar
por ficheiro (13820, 10628, 7948, 7884, 5108, 4948, 2172). Semântica interna desta região [Desconhecido].

### 1.2 Secções de registos

Seja `m` = número de secções de registos no ficheiro (1–5); secções extra = `m − 1`.

| Elemento | Estrutura [Observado] |
|---|---|
| Cabeçalho da secção | 32 bytes: `[2, S, 1, 20, N, 0, 0xCDCDCDCD, 0xCDCDCDCD]`, com `S = 32×(N+1)` |
| Registos de costura | `N` registos de 32 bytes `[P0, flags, P1, P2]`, pontos i32 em 0,01 mm — **o mesmo formato de registo do `.pat`/`.seq`/`.bdr`** |
| Trailer | 128 bytes fixos (32 i32) — ver §1.3 |
| Footer | 28 bytes (7 i32) — ver §1.4 |
| Total da secção | `32×(N+1) + 156` |

Verificação: o fim da última secção coincide exatamente com o fim do payload em **16/16 ficheiros**.

### 1.3 Trailer de 128 bytes

32 i32: `[22, 12, 0, 4, A, 5, B, 7, 0, 8, 0, 9, X, Y, 10, X, Y, 19, 16, 0, 0, 20, 16, 0, 0, 21, 32, 0, X, Y, 0xCCCCCCCC, 0]`.

| Campo | Valor [Observado] |
|---|---|
| `(A,B)` | (0,0) na maioria; (0,160) nas secções principais de 001/003/004; (160,0) na de 002; (0,1164) na secção 4 de 001–004 |
| `(X,Y)` | ponto de preenchimento do terminador (ver §2.3), repetido 3× no trailer [Inferência forte] |
| Semântica dos restantes campos | [Desconhecido] |

### 1.4 Footer de 28 bytes

| Secção | Footer (7 i32) [Observado] |
|---|---|
| Final (principal) | `[0, 47, 24, x1×100, ymid×100, x2×100, ymid×100]`, com `ymid = (y1+y2)/2`, verificado em 16/16 (ex. 005.mot: `[-890200, 320150, -840000, 320150]`) |
| Não-final | constante `[0, 8, 568, 2676, 1880, 0, 0]` — semântica [Desconhecido] |

### 1.5 Blocos de parâmetros entre secções e correção ao REA-07

| Facto | Valor [Observado] |
|---|---|
| Primeiro gap | `1168 + m×1004` bytes |
| Gaps entre secções | 1392 bytes, começando `[1, 0, 0, 0, …]` |
| Periodicidade | molduras de 502 i16 (1004 bytes) na região inicial |
| Grupos de `0x8000` (−32768) | i16 143, 493, 645, 995, 1147, 1497, 1649, 1999, 2151 no 001.mot (padrão alternado +350/+152) |
| Outros | slots `0xCDCD` (i16 −12851) e clusters de −1 |

**Correção ao REA-07:** as contagens "fixas" (40×85, 20×85, `0x8000`×36, `0xFFFF` ~217–252×) **não** são
tabelas fixas — escalam com `m`. Por secção: valor 40 ×17, 20 ×17, 1 ×~15,6, 24 ×~12, 32/300/7 ×8,
25 ×7, 70 ×6, 16/80 ×5, 400 ×4; contagem de `0x8000` = `8m−4` (m=1→4, m=2→12, m=3→20, m=4→28, m=5→36).
Os ficheiros 005/006/007 (m=1) são idênticos em i16[17..1131] (1250/1368 i16 iguais no comprimento comum),
diferindo só no cabeçalho e na cauda de pontos. Semântica interna dos blocos de parâmetros [Desconhecido].

### 1.6 Secções extra = sub-motivos partilhados; a contagem `C`

As secções extra são **byte-idênticas entre ficheiros com o mesmo `m`** [Observado]:

| Ficheiros | Secções extra partilhadas (N) | Spans |
|---|---|---|
| 001–004 | 6, 11, 5, 19 | `[-9053,0,0,5071]`, `[-10000,0,0,4804]`, `[-10002,0,0,4702]`, `[-25488,-2485,-4275,-477]` |
| 013–016 | 6, 11 | — |
| 009 | 11 (= secção principal de 007) | — |
| 010/011 | 11, 8 (= principais de 007 e 009) | — |

A última secção é o motivo próprio do ficheiro. [Inferência]: o `.mot` é um **motivo composto por `m`
sub-motivos**, os primeiros vindos de uma biblioteca partilhada.

**Contagem `C` (i32[8])**: igual a `N` da secção principal em 12/16 ficheiros; diverge em 001–004
(`C`=39, 6, 70, 71 vs `N`=19, 7, 9, 10) — [Desconhecido]; hipótese fraca [Inferência]: campo desatualizado
(stale) após re-gravação, sem prova.

### 1.7 Veredicto `.mot`

| Formato | O que é [Observado / Inferência] |
|---|---|
| `.mot` | ficheiro de **motivo (motif) multi-secção**, com blocos de parâmetros; cada secção é um sub-motivo |
| `.pat` | padrão **multi-objeto** |
| `.seq` | lantejoula de **objeto único** |
| `.bdr` | bordo de **objeto único** |

Os quatro partilham o cabeçalho de 160 bytes e o registo de 32 bytes `[P0, flags, P1, P2]` em 0,01 mm.

---

## 2. `.pat` — escala resolvida, secção `[32:68]` e terminador

### 2.1 Escala das coordenadas — RESOLVIDA [Observado]

As coordenadas `.pat` usam a **mesma unidade de 0,01 mm** do `.seq`/`.bdr`. Os spans enormes do REA-07
eram artefacto de incluir o valor de preenchimento do terminador. Excluído o terminador:

| Ficheiro | Objeto | Span (0,01 mm) | Tamanho real |
|---|---|---|---|
| 05.pat | obj0/1 | 929×929 | ~9,3 mm (loops fechados) |
| 08.pat | — | 661×660 | ~6,6 mm |
| 02.pat | obj0 | 783×789 | ~7,8 mm |
| 15.pat | obj0 | 493×419 | ~4,9 × 4,2 mm |
| 17.pat | obj0 | 900×201 | ~9,0 × 2,0 mm |

Os `x ≈ −65000` são offsets de colocação no espaço da biblioteca, não coordenadas do desenho.
Validação cruzada com os `.bdr` validados (Circle 20 mm, Rectangle 50×20 mm, Heart 116×60 mm):
a mesma unidade de 0,01 mm reproduz essas dimensões — a escala é consistente nos quatro formatos.

### 2.2 Cabeçalho de objeto (56 bytes = 14 u32) e secção `[32:68]`

Cabeçalho de objeto: `[56, k, flag, 12, ?, f32, ?, f32, ?, f32, ?, f32, ?, ?]`;
`flag=1` para k∈{8,12}, `flag=0` para k∈{2,3,4,5,6,9}.
Correção ao REA-07: o "payload header" (`[2, len, nobj, 56, k, flag, 12, …]`) são na verdade só
12 bytes `[2, len, nobj]` + os primeiros 20 bytes do cabeçalho do objeto 0.

A secção `[32:68]` do payload é a **segunda metade do cabeçalho do objeto 0** (campos u32 5–13):

| Índice u32 | Conteúdo [Observado] |
|---|---|
| 5, 7, 9, 11 | quatro f32 limpos, valores ±(4..7,5); ex. 01.pat: −6,5493, 0,0, −6,5249, −4,3789; 08.pat: −7,3544, 6,1103, −7,3444, 6,0705 — dois vetores 2D quase iguais, magnitude ~8–9,5 |
| 4, 6, 8, 10 | slots de lixo/ponteiros (por vezes floats plausíveis como 176,3659) |
| 12, 13 | aspeto de ponteiros heap (~0x0147xxxx / 0x0280xxxx) |

Significado dos floats [Desconhecido]; hipótese [Inferência]: lixo não inicializado de computação anterior
do mesmo tipo. A secção `[32:68]` **não** é uma tabela nem dados de costura — é o resto do cabeçalho do objeto 0.

### 2.3 Censo do terminador (todos os 68 ficheiros DHP) [Observado]

Regra empírica: o último registo de um objeto/secção tem `P0` = ponto real e `P1==P2` = preenchimento.
**0 ocorrências de `P1==P2` em registo não-final** em 68 ficheiros.

| Caso | Terminador? |
|---|---|
| Objetos `.pat` com k∈{8,12} | **Não** têm terminador (último registo normal de 3 pontos) |
| Todos os outros objetos `.pat` | Têm |
| `.seq` | 29/29 terminam com `P1==P2==(0,0)` |
| `.bdr` | 3/3 sem terminador (k=8, 12) |
| `.mot` | todas as secções terminam com `P1==P2` (geralmente (0,0)) |

O valor de preenchimento é geralmente (0,0), mas por vezes é uma **coordenada obsoleta (stale)**:

- `.pat`: (5374,−487), (−9155,408), (−22233,840), (0,863), (0,1154), (83243,−10333), (104001,−13344),
  (43848,137239), (7081,−9764), (53,−2), (−35170,72852), (−45124,66098)
- `.mot`: (−933,1274) na secção principal de 001; (−162,−2484) na de 002; (−2485,−477) na secção 4 de 001–004

O trailer `.mot` repete esse ponto (X,Y) 3× [Inferência forte].
A explicação "loop fechado ⇒ sem terminador" é [Inferência fraca] (02.pat obj0 fecha geometricamente
e tem terminador); a regra verdadeira é [Desconhecido].

---

## 3. Diálogos

### 3.1 DLGINIT descodificada — itens dos combos [Observado]

Método novo: layout `[u16 ctl][u16 msg=0x0403][u32 len][data]` (ver cabeçalho). Itens por diálogo
(English.dll; entre parênteses as diferenças do exe, quando existem):

| DLGINIT (diálogo) | Controlo | Itens |
|---|---|---|
| 200 | 1086 (Satin Count) | 1, 3, 5, 7, 9, 11, 13, 15 |
| 241 | 1026 (Stitch Type) | None, Satin, E Stitch, Zigzag |
| 336 | 1433 | Bmp Files(*.bmp), Jpeg Files(*.jpg) |
| 357 | 1112 (Run Count) | 3, 5, 7, 9, 11, 13, 15 (exe: 3…29) |
| 360 / 365 | 1054 | 代码, 商标, 说明, 粗细 (, 图表 em 360) |
| 363 / 401 | 1047 / 1241 | A, B, C, D (exe 760: A…H) |
| 366 | 1122 | Connector After Object, Connector Inside Object |
| 367 / 408 | 1027 | Free Baseline, Fixed Baseline, Clockwise Arc, Unti-Clockwise Arc, Clockwise Circle, Unti-Clockwise Circle, Any Shape, Fixed Vertical Baseline, Free Vertical Baseline, Reserved |
| 374 | 1132 | 5.00, 10.00, 15.00, 20.00, 25.00 (×2), 沿X和Y, 沿X方向, 沿Y方向 |
| 375 | 1142 | 1, 2, 3, 4, 5, 6, 中心, 中间, 拐角 |
| 385 | 1156 | 0.5, 1.0, 2.0, 0.17, 0.20, 0.30, 0.40 (exe: + 0.17, 0.20, 0.30, 0.40) |
| 386 | 203 | 5.00, 10.00, 15.00, 20.00, 25.00 |
| 394 | 203 | Top Left, Top Middle, Top Right, Middle Left, Center, Middle Right, Down Left, Down Middle, Down Right |
| 404 | 1316 | XX6, CX8, XX9, Rect, Circle, 250, 500, 1000 |
| 445 | 1363 | 从外向里, 从里向外 |
| 447 | 1392 | ϸ*, 正常的, 粗, 拐角, 上方, 13, 15, 18, 22, 27, 36 (*primeiro item corrompido/ilegível) |
| 451 | 1430 | 0, 1, 2, 3, 4, 5 (×2, depois 0…7) |
| 468 | 1359 | From Up To Down, From Down To Up |
| 482 | 1122 | Connector After Object, Connector Inside Object, Off, Always Tie In, Tie In If, Off, Always Tie Off, " Tie Off If" |
| 483 | 1026 (Stitch Type) | None, Run, E Stitch, Zigzag |
| 484 | 1363 | Outter, Inner (exe: 从外向里, 从里向外) |
| 519 | 1552 | 1, 2, 3, 5 |
| 556 / 557 | 1311 | Center, Beside Start, 0, 45, 90, 135, 180, 225, 270, 315 |
| 559 | 1338 (Hole Number) | 2-Holes, 3-Holes, 4-Holes, 5-Holes, 4-4, 5-5, …, 25-25 |
| 580 | 205 | Right, Left |

Só no exe: 350/351/352/355 → 1086 + 1091: 1, 3, 5, …, 15 (×2 — Forward Count e Back Count);
368 → 2171: A, 1, 3, …, 29; 371 → 1027: 正常, 交点, 交点中间; 383 → 1692: 0, 1;
674 → 2130: 1…10, 1…5; 684 → 2152: 1, 3, …, 15 (×2); 758/2614 → 258: 不旋转, 旋转0/90/180/270.

Consequência: o exe é uma build **mais recente** que a English.dll — intervalos alargados
(Run Count 3…15 → 3…29; Satin Count 1…15 nos dois) e uma secção nova
(Forward/Back Count + Single Step) nas páginas 200/220/350/351/352/355, ausente na English.dll.

### 3.2 Os 8 diálogos sem título

| ID | Veredicto |
|---|---|
| 189 | **[Desconhecido]**. Só na English.dll; estilo `0x40080048` (WS_CHILD\|WS_BORDER); 187×362; só OK (id 1) em (130,0,50,14) e Cancel (id 2) em (75,0,50,14), **no topo**; sem DLGINIT, sem contraparte no exe, nenhum diálogo do exe com o mesmo rect. Conteúdo preenchido em runtime — um painel-filho cuja área principal é criada em código. Função [Desconhecido]. |
| 203 | **[Inferência] popup de seleção por lista; função exata [Desconhecido]**. Em ambas; estilo `0x80800048` (WS_POPUP); 130×137; ListBox 1901 (129×122) + Static 1900 em baixo; **sem OK/Cancel** — fecha ao escolher um item. Os IDs 1900/1901 não ligam ao diálogo 381 (lá são outro controlo de classe diferente — os IDs são reutilizados entre diálogos). |
| 305 | **Diálogo de pré-visualização de ficheiro com Extract Pattern (DHP/DST)** [Observado]. Em ambas; estilo `0x5600006d` (WS_CHILD visível); 378×187. ENG: 4 controlos (File Preview `&P`, Advanced `&S`, painéis 1119/1695). EXE: 7 — acrescenta 1354 "提取花样" (Extract Pattern), 2212 "DHP", 2213 "DST". |
| 306 | **[Desconhecido]; [Inferência fraca] barra de opções de importação**. Só na English.dll; estilo `0x40000048` (WS_CHILD); faixa 436×23, sem rótulos: ComboBox 1352 (125 px), edits 1033/1034/1036 com spins 1353/1035/1037, ComboBoxEx32 1027 (86 px). Os IDs 1352/1353 caem no bloco 135x de importação partilhado com 305/307 — mas com classes diferentes (em 307 são checkboxes), por isso a ligação é fraca. |
| 460 / 485 | **[Inferência] faixas contentor/espaçador vazias da barra de propriedades**. ENG 640×21 / 338×21, EXE 640×17 / 471×17, 0 controlos, WS_CHILD. Enquadram as tiras compactas 461–484; sem controlos próprios. |
| 484 | **Tira "Stitch Direction"** [Observado]. 132×16 (ENG) / 150×16 (EXE); label "Stitch Direction:" / "生成针迹方向:" + ComboBox 1363. DLGINIT: `Outter, Inner` (ENG) / `从外向里, 从里向外` (exe). O combo 1363 é partilhado com 445 (Input Outline) e 608 (Insert Offset Object) — ver §5.10 do manual (Outline Stitch: "Generate Stitch Direction … From outside to inside / From inside to outside"). |
| 30734 | **[Inferência] template-padrão MFC da família ficheiro/impressão; função exata [Desconhecido]**. Diálogo standard (não-EX), estilo `0x80c800c8`, 0 controlos, rect [9,26,183,70], fonte "8pt MS Shell Dlg", em ambas. Vizinhos: 30721 Novo (`新建`), 30722 Imprimir (打印/文档/页/打印机/端口), 30723 barra de pré-visualização de impressão (comandos 58112–58118). |

### 3.3 350 vs 355 (Run vs Manual) — a premissa está provavelmente errada

Páginas de ponto identificadas com segurança (rótulos + manual):

| Página | Identidade | Evidência |
|---|---|---|
| 200 | Satin | Satin Count, Auto Spacing, Auto Split, Both Side |
| 220 | Tatami | Spacing, Length, Min Length, Offsets A/B, Partition Line, Back Stitch, Random Factor — §6.3 |
| 241 | Auto Appliqué | Guide Run / Track / Cover / Frame Out — §5.5 |
| 353 | Motif Fill | Column/Row, Pattern, Size X/Y, Combination Split — §6.6 |
| 354 / 369 | Coil (duas variantes) | Coil Spacing/Width (+ Process em 354; + Height/Overlap em 369) |
| 356 | **Run** | Run Length, Min Length, Chord Gap, Variable Run Length — §5.7 exato |
| 357 | Triple Run | Triple Run Length, Run Count (3–15 ímpar), Min/ Chord Gap — §5.7 |
| 358 | Motif Run | Symbol Set, Size X/Y, Spacing, Keep First/Last Motif — §5.8 |
| 370 | Motif Fill (variante) | Column/Row, Layout, Clip Motifs, Rotation Angle |
| 371 | Two-layer [Inferência] | Second Layer Angle, Stitch Point Position |
| 391 | Easy Looping | Forward/Back Stitch Length, Spacing, Offset, Adjust Angle Range — §6.5 exato |

Por resolver neste grupo:

| Página | Parâmetros (ENG) | Veredicto |
|---|---|---|
| 350 | só Stitch Spacing (+ Type + Effects); no exe + Times (次数) + Forward/Back Count + Single Step | [Inferência fraca] **Zigzag ou E-Stitch** — §6.2 e §6.4 dizem que ambos têm "only one option of Stitch Spacing". A distinção Zigzag vs E-Stitch fica [Desconhecido]. |
| 351 | Spacing + Number of Runs (+ Type + Effects) | [Desconhecido] |
| 352 | Spacing + Length + Backstitch + Variable Length + Chord Gap + Random Factor + Type + Sharp corner | [Desconhecido] (a mais rica do grupo) |
| 355 | Length + Spacing (+ Type + Effects) | [Desconhecido] |

**Conclusão:** a página Run é a **356** (§5.7), por isso "350 vs 355 = Run vs Manual" não se sustenta
como está formulado. O Manual (§5.6) não tem parâmetros descritos no manual — a sua página,
se existir como página própria, não é identificável pelos rótulos; candidatos são as páginas
"só Type" 400/456/457 (só o combo 1026, sem mais nenhum controlo), mas a atribuição é [Desconhecido].
A secção Forward/Back Count + Single Step do exe (1780/1781/2109) aparece em 200/220/350/351/352/355
e **não** distingue 350 de 355.

Tiras compactas (confirmação do mapa do REA-07, com dois esclarecimentos): 465↔351, 475↔356, 477↔357,
476↔358, 469/471↔354/369 (qual das tiras vai com qual página Coil fica [Desconhecido] — as tiras só
mostram o subconjunto comum Length+Type+Coil Spacing+Coil Width), 470↔352, 463↔220, 472↔371,
473↔391, 474↔355, 462/464↔350 (duas tiras Spacing+Type para um único candidato 350 — a segunda pode
pertencer ao outro membro do par Zigzag/E-Stitch, [Desconhecido] qual). A tira 483 (Length+Type,
DLGINIT `[None, Run, E Stitch, Zigzag]`) é ambígua entre 355 e as páginas Coil — a lista de tipos
exclui 241 (`[None, Satin, E Stitch, Zigzag]`) mas não 354/369.

### 3.4 516 vs 517 — RESOLVIDO [Observado]

Ambas são páginas de **Sewing Start / Sewing End** (ponto de fixação no início/fim da costura) da
família de parâmetros de máquina de caseado/bartack (503, 514–519: Knife Action, Presser, Thread Tension,
Underlay, Re-sewing, No.1/No.2 Bartack Part; o bitmap 526, no diálogo 503, é o desenho do caseado
de ponta redonda). Os rótulos são idênticos (30 controlos, mesmos nomes); a diferença está só nos bitmaps:

| Diálogo | Bitmaps | O que mostram [Observado] |
|---|---|---|
| 516 | 523 (zigzag) + 524 (reto) | ponto de fixação numa **aresta reta** (linhas verticais direitas) |
| 517 | 525 (zigzag) + 527 (reto) | o mesmo ponto de fixação numa **aresta curva** (arco) |

### 3.5 556–559 — função exata [Observado]

Páginas de propriedade dos objetos bartack/anel/olhal (ENG-only, 149–154 × 332–357, WS_CHILD):

| Página | Função | Parâmetros | Bitmap |
|---|---|---|---|
| 556 | **Bartack (standard)** | Length(a), Horizontal Stitch Spacing(b), Underlay Length(c), Run Stitch Length(d), First Stitch Length, Zigzag Spacing(e), Total Stitch Number, Needle-withdrawing Position/Angle (combo 1311: Center, Beside Start, 0–315°), Rotation, Length of Locking Stitch, End Stitch | 567 — barra em zigzag com cotas a–e |
| 557 | **Bartack Half-Moon** | como 556 + secção Half-Moon (Run Stitch Length(e), Height(f), Zigzag Spacing(g), Rotating Angle) | 574 — meia-lua com zigzag, cotas a–g |
| 558 | **Ring** | Outside Dia.(a), Inside Dia.(b), Underlay Sewing Dia., Stitch Number, Start/End Securing Stitch Number, Rotation (rádios 1/2/3), Feeding at Start Point, Real Stitch Number, Off/On | 532 — pontos radiais em anel, cotas a/b |
| 559 | **Eyelet / Star** | Hole Number (combo 1338: 2–5 Holes, 4-4…25-25), Hole Spacing, Number of Thread between Holes, Start Position (Upper Left/Upper Right), Start Stitch Length, Locking Stitch Length, Independent Stitch Form (Y/N), Connecting Method (Not Crossing/Crossing), Rotating Angle | 529 — estrela de 5 pontas com olhal em cada vértice, dentro de um círculo |

O menu só tem o Ring (`Insert > Embroidery Object > Ring — 32804`); Bartack/Eyelet/Half-Moon não têm
entrada de menu — a criação desses objetos é [Desconhecido] (possivelmente via ferramenta de caseado
ou via comandos da toolbar 605/271–274, ver §4).

---

## 4. Comandos sem rótulo — 52 resolvidos por tooltip, 35 por resolver

### 4.1 Método [Observado]

As tooltips dos botões das toolbars estão na `RT_STRING` **indexadas pelo ID do comando**:
string ID = command ID; bloco = `(ID>>4)+1`, índice = `ID & 15`. Verificação com comandos conhecidos:
32797 → 2050:13 = `平针\n平针(Shift+N)` (Run); 32798 → `三次平针` (Triple Run);
32802 → `手动针迹` (Manual); 32803 → `圆形\星形` (Circle/Star); 32804 → `环形` (Ring).
Aplica-se à English.dll (826 strings) e ao exe (788 strings) — `rea09_pass9.json`.
Isto resolve 52 dos 92 comandos da lista do REA-06 §7 (os 5 IDs "gap" 34987–34989 e 35448–35449
não são botões — ver §4.3).

### 4.2 Resolvidos (ENG | EXE)

Toolbar 133 (barra de input):

| ID | ENG | EXE (chinês) |
|---|---|---|
| 32793 | Input A | 对称输入法 (Symmetric Input) |
| 32805 | Input Method B | 非对称输入法 (Asymmetric Input) |
| 33250 | Three Points Arc | 三点圆弧针迹 |
| 33248 | Circle\Ellipse | 圆\椭圆针迹 |
| 33249 | Rectangle | 矩形针迹 |
| 32792* | Input C | 平行线输入法 (Parallel Input) |

\* 32792 já era conhecido como menu (Input C); a tooltip confirma o significado.
**Correção ao REA-06 §2.2:** a hipótese posicional (32793≈Input A, 32805≈Input B) confirma-se e passa
a [Observado] — mas atenção: o menu tem Input A `32784` / Input B `32782` com IDs **diferentes** e sem
tooltip; toolbar e menu usam IDs distintos para os métodos de input. Se são o mesmo comando ou modos
distintos, é [Desconhecido]. 33253 (exe, entre Circle e Ring) = Pattern / 针迹花样模板.

Toolbar 150 (desenho): `32833` = Auto Trace / 自动识别.

Toolbar 153 (stitch type / efeitos):

| ID | ENG | EXE |
|---|---|---|
| 32811 | Reserve\Ignore Last Stitch | — (só ENG) |
| 32812 | Stop Code | 停车码 |
| 32814 | Left Key Null\Right Key Jump | 左键空针\右键空跳针 |
| 32815 | Stitch Angle | 针迹角度 |
| 32818 | Cancel(ESC,X) | 取消(ESC,X) |
| 32844 | Auto Jump | 自动跳针 |
| 32845 | Shortening | 短针步 |
| 32847 | Adjust | 微调 |
| 33079 | Smart Corners | 智能拐角 |
| 32851 | Trapunto | 走轮廓边缘 |
| 32852 | User Defined Split | 用户定义分割针迹 |
| 32853 | Gradual Spacing | 渐变间隔 |
| 32854 | 3D Shape | 3D变形 |
| 32855 | Flexible Split | 柔性分割 |
| 32856 | Florentine Effect | 波浪效果 |
| 32857 | Water Wave | 双波浪效果 |
| 35460 | Straight Stitch | 直线针 |
| 35461 | Coil Stitch | 螺纹针 |
| 35462 | Perpendicular Stitch | 垂直填针 |
| 35463 | Island Coil Stitch | 周线螺纹针 |
| 33080 | Sdquin Config [sic] | 金片绣配置 |

Toolbar 190 (display): `35427` = Show Start and End Icon / 显示起始结束图标.
Toolbar 192 (vistas): `32887` = Stitch List(Shift+J) / 针迹清单; `32888` = Color\Object List(Shift+L) /
颜色\对象清单; `32889` = Lettering Box / 文字框; `32890` = Team List... / 目录队列...
Toolbar 195 (lantejoulas): `33080` (ver acima).
Toolbar 275: `33107` = Generate Penetrations / 绣针放入; `33108` = Generate Borers / 雕孔器放入;
`33112` = Generate TeamNames (só ENG).
Toolbar 33251 (miscelânea): `33091` = Align / 对齐和分布; `33166` = Reserved Symmetry / 对称复制;
`33167` = Unreserved Symmetry / 以参照线对称翻转; `33241` = Move Objects / 移动对象;
`33256` = Run Stitch / 运行平针; `33200` = Sequin Fill / 金片填充;
`33131` = Manual Satin Stitch Sequin On/Off / 手动平针金片开\关;
`33233` = Snap to Grid / 对齐网格线(G); `33230` = Input Continuously / 连续线迹;
`33225` = Pencil Input Mode On/Off / 手绘输入.
Toolbar 605: `35433` = Array / 数组; `35434` = Mirror / 反射; `35435` = Circlet / 饰环;
`35436` = Kaleidoscope / 万花筒.
Outros: `33245` = Needle Up Halt (só ENG); `33246` = Needle Down Halt (só ENG);
`33247` = Second Origin (só ENG).
Menu do exe (não tooltip): `35740` = **绳绣 (Cord/Rope embroidery)** — `插入 > 绳绣`, entre Motif Run
e Manual na toolbar 133 do exe. Não tem tooltip em nenhum dos ficheiros.

### 4.3 Por resolver — 35 comandos [Desconhecido]

Nenhum aparece em menu (ENG ou EXE), acelerador, controlo de diálogo ou string (ENG ou EXE).
Só existem como botões de toolbar. As tiras de bitmap das toolbars 605 e 271–274 foram vistas:
a 605 é uma faixa branca vazia e a 271 são 3 quadrados azuis (marcadores) — **nenhuma informação visual**,
confirmando o REA-06 §3.

| Grupo | IDs | Contexto |
|---|---|---|
| Toolbar 154 (1 botão, 24×24) | 32858 | Toolbar só existe na English.dll — removida no exe (legado) |
| Toolbar 239 (1 botão) | 33081 | 24×24 na ENG, 16×16 no exe; sem tooltip em nenhum |
| Toolbar 195, pos 0 | 33074 | Primeiro botão da toolbar de lantejoulas na ENG, antes de Manual Sequin (33075); o exe retira-o da 195. Função [Desconhecido] |
| Toolbar 605, pos 2–12 | 35437–35447 (11) | Família de transformação/ornamento (Array, Mirror, Circlet, Kaleidoscope + 18 por identificar) |
| Toolbar 605, pos 15–21 | 35450–35456 (7) | idem |
| Toolbars 271–274 | 34980–34986 (7) + 34990–34996 (7) | 4 toolbars pequenas (16×15), 3–4 botões cada; sem rótulo em lado nenhum |

Notas: os IDs 35448–35449 e 34987–34989 **não são botões** (gaps na numeração: a toolbar 605 tem
22 botões para o intervalo 35433–35456; as 271–274 têm 14 botões para 34980–34996).
A toolbar 33251 continua com a anomalia dos 8 itens finais com ID `1` (REA-06 §2.5) — a string de ID 1
não existe em nenhum dos ficheiros; continua a parecer enchimento/padding, não 8 botões reais.
As toolbars só do exe (194, 624, 628, 662, 703, 704, 705, 717, 754, 764, 782) não contêm nenhum
destes IDs — ficam fora do âmbito desta sessão (a lista do REA-06 §7 era baseada na English.dll).

### 4.4 Correções ao REA-06 registadas nesta sessão

- §2.2: 32793/32805 passam de inferência posicional a [Observado] (tooltips Input A / Input Method B);
  mas o menu tem Input A/B com outros IDs (32784/32782) — a equivalência toolbar↔menu continua por provar.
- §2.4: a toolbar 605 resolve-se parcialmente (35433–35436); os restantes 18 continuam [Desconhecido].
- §7: 52 dos 92 comandos listados ficam resolvidos; restam 35 botões reais + a anomalia dos 8× `1`.
- Novo: `35740` = Cord embroidery (menu do exe); toolbars 154 e 33074 são legado ENG-only.

---

## 5. O que continua só por validar em Windows licenciado

Tudo o que exige execução — nada disto foi feito nem pode ser feito nesta sessão:

1. **Confirmar 350 vs 351/352/355** por observação dinâmica: selecionar cada tipo de ponto e ver que
   página de propriedades abre (a atribuição Run/Manual/Zigzag/E-Stitch é estática e parcial).
2. **Confirmar os 35 comandos por resolver** (§4.3): clicar cada botão das toolbars 605, 271–274, 154,
   239 e o primeiro da 195, e observar o modo/ferramenta ativado.
3. **Confirmar 189 e 203 e 306** em execução: que conteúdo preenche o 189 em runtime; que lista mostra o 203;
   em que janela aparece a faixa 306.
4. **Confirmar a semântica dos blocos de parâmetros `.mot`** (trailer, footer não-final, gaps de 1392 bytes,
   campo `C` divergente em 001–004) e **o significado dos 4 floats do cabeçalho de objeto `.pat`**
   (secção `[32:68]`): só com o programa a correr e ficheiros gerados por ele.
5. **Confirmar a regra do terminador** (por que k∈{8,12} não tem terminador; o que decide o valor de
   preenchimento stale) — gerar `.pat`/`.mot`/`.seq` no programa e comparar.
6. **Confirmar 30734** (template MFC sem controlos) e os 8× `1` da toolbar 33251 em execução.
7. **Validar a correspondência tira↔página** 469/471↔354/369 e 483 (355 vs Coil) em execução.
8. **P0/P1** do REA-08: tudo o que precisa de Windows licenciado e isolado continua bloqueado
   (a pergunta sobre licença/dongle legítimo, feita 01/01/2027, continua sem resposta).

---

## 6. Ficheiros produzidos nesta sessão

| Ficheiro | Conteúdo |
|---|---|
| `REA-09-mot-pat-e-residuos.md` | este documento |
| `scripts/rea09_pass8.py` | parser PE + DLGINIT (tipo 240), English.dll + exe |
| `rea09/rea09_pass8.json` | 29 (ENG) + 32 (exe) recursos DLGINIT descodificados |
| `scripts/rea09_pass9.py` | parser RT_STRING (tipo 6), English.dll + exe |
| `rea09/rea09_pass9.json` | 826 (ENG) + 788 (exe) strings com IDs |
| `scripts/rea09_pass1.py` … `pass7.py` + `rea09/rea09_pass1.json` … `pass7.json` | passes `.mot`/`.pat` (sessão anterior deste agente, reutilizados aqui) |

Erros registados (sem perda de trabalho): o parser DLGINIT do REA-05 usava o layout errado
(28/29 recursos com `ok: false`) — corrigido no pass 8; duas falhas de arranque do pass 8 dentro da
sandbox (offset do diretório de dados PE e `SizeOfOptionalHeader` vs Magic) — corrigidas; o pass 9
falhou uma vez por importar o pass 8 sem guarda `__main__` (a escrita do JSON do pass 8 foi recusada
como read-only) — corrigido com a guarda. Nenhum destes erros afetou os resultados finais.
