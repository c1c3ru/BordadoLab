# REA-07 — Ícones, payload DHP e os 93 diálogos sem título

**Alvo:** emCADPro 2.10.0.7070 (Dahao), instalador `3-Setup_emCADPro_2.10.0.7070.exe`
(SHA-256 `7b491f85dadc059678bc40d95804799b8f99e18f947933054d4aeddbca199256`, confirmado no REA-02).
**Data:** 01/01/2027. **Âmbito:** análise estática apenas, continuação dos REA-02 a REA-06.
**Base:** `REA-emCADPro-mapeamento-arquitetural.md` (21/12/2026), `REA-02` (12:01), `REA-03` (12:34),
`REA-04` (12:53), `REA-05` (15:24), `REA-06` (19:43). REA-02 a REA-05 mergeados no BordadoLab como
PR #110 (main `7c258a0a`, 01/01/2027 18:58 -03); REA-06 e este REA-07 são rascunhos locais.

**Limites duros (respeitados):** sem execução de binários; sem instalar driver/certificado/registo;
sem tocar em HASP/Sentinel; sem executar nem analisar para execução `2-Key.exe` / `dongleext.exe` /
Test Mode; sem neutralizar licença; sem remover proteção de PDFs; sem upload para serviços externos.
Análise em sandbox (`run-sandboxed`, sem rede) sempre que aplicável.

**Marcas de confiança (em todas as afirmações):**
- **[Observado]** — lido diretamente dos bytes/recursos, com contagem ou hash.
- **[Inferência]** — dedução a partir de evidência estática (ordem, posição, partilha de IDs, semelhança).
- **[Desconhecido]** — sem elo estático; só validável em Windows licenciado e isolado.

**Ficheiros de apoio (neste diretório):**
- `rea07/rea07_icons.json` — inventário completo de ícones/grupos (227 PNGs em `rea07/icons/`).
- `rea07/sheets/` — 9 pranchas de contacto dos ícones + `bitmaps_preview.png` (bitmaps 521–567 etc.).
- `rea07/rea07_dhp.json` — análise do payload DHP (68 ficheiros).
- `rea07/rea07_analysis.json` — cruzamentos (ícone↔toolbar/menu/diálogo, emparelhamentos).
- `rea07/untitled_dialogs_dump.txt` — assinatura dos 93 diálogos sem título.
- Scripts: `scripts/rea07_icons.py`, `scripts/rea07_sheets.py`, `scripts/rea07_dhp.py`,
  `scripts/rea07_bmp_sheet.py`.

---

## 1. RT_ICON / RT_GROUP_ICON — inventário e cruzamento

### 1.1 Contagens [Observado]

| Ficheiro | RT_ICON | RT_GROUP_ICON | RT_TOOLBAR | Tamanhos | bpp |
|---|---|---|---|---|---|
| English.dll | 140 | 105 | 21 | 101× 32×32, 36× 16×16, 3× 48×48 | 4:103, 8:23, 24:14 |
| emCADPro.exe | 87 | 77 | 31 | 73× 32×32, 11× 16×16, 3× 48×48 | 4:49, 8:23, 24:15 |

- **227 PNGs convertidos, 0 erros** [Observado]. Extração: recurso RT_ICON → BMP (BITMAPINFOHEADER +
  máscara AND) → PNG; grupos RT_GROUP_ICON validados entrada a entrada.
- **Nenhuma entrada de grupo aponta para um ícone em falta** [Observado] (ENG 105 grupos / 140 entradas;
  EXE 77 grupos / 87 entradas; grupos multi-entrada com 2 variantes cada).
- **Erros de método corrigidos durante o trabalho:** o formato GRPICONDIRENTRY usa nID como WORD,
  não DWORD (`<BBBBHHIH`, 14 bytes); a primeira versão do extrator lia 16 bytes e falhava.

### 1.2 English.dll vs emCADPro.exe [Observado]

- Os **77 IDs de grupo do EXE são todos também IDs de grupo da ENG** (subconjunto); os **87 IDs de
  ícone do EXE existem todos na ENG** — mas **só 1 tem o mesmo SHA-256** (mesmo ID, imagem diferente
  em 86 dos 87).
- Os **3 ícones 48×48 são byte-idênticos** entre ENG e EXE (grupos 438, 466, 467).
- A ENG tem **~28 grupos a mais** que o EXE: 176–178, 255–261, 327–334, 431–434, 562–566.
- Grupos ENG: 128, 129, 176–178, 205–235 (com lacunas), 250–261, 270, 326–334, 431–467, 562–566,
  581, 585, 1580, 1648–1656, 1680. Grupos EXE: 128, 129, 205–235, 250–254, 270, 326, 435, 438–467,
  581, 585, 1648–1656, 1680.
- **Grupo 129 difere entre ficheiros:** ENG = {32×32 4bpp "DOC1", 16×16}; EXE = {32×32 24bpp
  logótipo emCAD}. Grupo 128: ambos = {32×32 24bpp, logótipo emCAD}. Grupo 585: só {16×16 8bpp,
  cursor de mão}. Grupos 438/466/467: só {48×48 8bpp} cada.
- Ícones 24bpp ENG: 1 (logo), 29–34 (g228–233), 36–39 (g250–254), 54–55 (g270, g326), 138 (g1680).
  EXE 24bpp: 1, 2 (logo), 22–27 (g228–233), 29–34 (g250–254, g270, g326), 85 (g1680).

### 1.3 O que os ícones mostram [Observado]

Descrição visual das pranchas (`rea07/sheets/`, 9 folhas):

- **g128** — logótipo "emCAD" (24bpp, 32×32), igual nos dois ficheiros.
- **g129** — ENG: documento "DOC1" (4bpp); EXE: logótipo emCAD (24bpp).
- **g176–178** — padrões zigzag de ponto.
- **g205–207, g222–223, g225** — formas em Y azuis (3 braços); **g208** — X cruzado.
- **g209–212, g216–219** — barras horizontais/verticais azuis; **g213–215** — barras diagonais;
  **g221** — V; **g228** — círculo com cruz + mais laranja; **g229** — curva com pegas quadradas
  (edição Bézier); **g230** — círculo com grelha; **g231** — linha tracejada diagonal com quadrados;
  **g232** — elos de corrente laranja; **g233** — setas laranja em zigzag; **g235** — prata em branco (vazio).
- **g250–252** — círculos azuis (seta direita, quadrado/stop, pausa); **g254** — setas verdes.
- **g255–257** — linhas verticais com círculo vermelho; **g258** — seta diagonal; **g259** — eixos com
  setas; **g260–261** — zigzag com "8" vermelho / losango vermelho.
- **g270/g326** — círculos verdes com quadrado amarelo / lápis laranja.
- **g327–334** — linhas verticais com curva vermelha (densidade de cetim).
- **g439** — círculo com 3 buracos; **g563/g435/g1648** — texto "NOT APPLY".
- **g562–566** — linhas horizontais com setas.
- **g440–467 (30 grupos)** — arcos/janelas com lamelas horizontais (motivos em arco, todos semelhantes
  com variações).
- **g431–434** — ondas zigzag.
- **g1649–1656** — glifos angulares "N"/zigzag; **g1651** — quadrado.
- **g581** — diagonal tracejada vermelha com quadrados amarelos; **g1680** — espiral/corda laranja com
  quadrados amarelos (coil).
- **g438/g466/g467 (48×48, 8bpp)** — pente em arco, pente de barras verticais, leque radial — idênticos
  entre ENG e EXE.
- **g585** — cursor de mão (16×16, 8bpp).

**Placeholders [Observado]:**
- Os ícones **16×16 são quase todos um placeholder repetido**: 34 dos 36 da ENG partilham um só
  SHA-256 (`ffd9b48e…`) — padrão azul/preto com cruzes ciano/brancas; 10 dos 11 do EXE partilham o
  mesmo SHA. Exceções: ENG ic3 g129 (documento DOC) e ic137 g585 (mão); EXE ic84 g585 (mão).
- O ícone "em branco" prata (SHA `5a41ad4b…`) repete-se 3× na ENG e 2× no EXE (grupo 235 entre eles).

### 1.4 Cruzamento com toolbars, menus e diálogos — o resultado é negativo, com duas exceções reais

**Verificado [Observado]:**
- **IDs de comando das toolbars NÃO intersectam IDs de ícone nem IDs de grupo** em nenhum dos dois
  ficheiros (confirma o REA-06). Não existe, nos recursos, nenhuma tabela ícone↔comando.
- **IDs de recurso de toolbar intersectam IDs de grupo só em 128** — IDR_MAINFRAME: o ícone da
  aplicação (grupo 128) partilha o ID com a toolbar principal, por convenção MFC. É a única
  correspondência recurso↔grupo.
- **IDs de grupo vs IDs de diálogo e vs IDs de bitmap intersectam numericamente** (ex.: 217, 218, 219,
  251, 270, 331, 334, 441–467) — mas são **tipos de recurso distintos com o mesmo número; não é um
  elo**. Registado como coincidência de numeração, não como ligação.
- **As tiras RT_BITMAP das toolbars são marcadores em branco** [Observado, REA-06]: tira ENG 133
  (input) é literalmente 4.896 bytes `0x77` (prata, sem desenho); ENG 143/153/190/605/700/701/702
  idem (prata/branco sólido); EXE 133 tem 14 células brancas + 1 prata, EXE 143 tem 13 prata + 5
  brancas. Só a tira 128 (ficheiro) e poucas outras têm ícones reais. **Os ícones coloridos vistos no
  vídeo (REA-04) têm de vir de outro recurso em execução** — candidato: os RT_ICON, cujos IDs não
  intersectam os de comando.

**Ligação real nova — diálogo→bitmap [Observado]:**
- **44 controlos SS_BITMAP** nos diálogos da English.dll referenciam bitmaps **por ordinal** (`#atomNNN`):
  diálogo 100 About → `#atom618`; 139 Input C Property → `#atom140`, `#atom141`; 378 Auto Underlay →
  `#atom620` (2×); 444 Start/End Setting → `#atom453` (3×); 488–517 → `#atom521`–`#atom567` (um por
  diálogo); 555 → `#atom530`; 556 → `#atom567`; 557 → `#atom574`; 558 → `#atom532`; 559 → `#atom529`.
- Estes bitmaps vivem no **emCADPro.exe** (ex.: 140 = 102×46 24bpp; 141 = 158×71 24bpp; 453 = 180×135
  24bpp; 521–567 = imagens 4bpp ~190–230 px; 567 = 98×100 24bpp; 574 = 123×117 24bpp; 618 = 32×32
  8bpp; 620 = 113×39 24bpp). **Ou seja, os diálogos da English.dll referenciam bitmaps do EXE —
  ligação estática real diálogo→bitmap.** Os diálogos 488–517 e 555–559 **não existem no exe** (só na
  English.dll); os títulos chineses do exe confirmam: 100 `关于 emCAD`, 139 `等宽输入方法` (Input C),
  140 `复合填针` (Complex Fill), 378 `自动下缝` (Auto Underlay), 444 `开始/停止设置` (Start/End Setting).

### 1.5 Ícone↔função — o que dá para aproximar, e o que não dá

**Veredicto: o elo direto não existe nos recursos.** Não há nenhuma tabela, nome ou referência que
ligue um ícone a um comando (Input A/B/C, Complex Fill). O que resta são hipóteses por **ordem,
posição e semelhança visual** — todas [Inferência], nenhuma prova:

| Hipótese | Base | Confiança |
|---|---|---|
| 30 arcos (grupos 438–467) ≈ 30 itens "Apply Style" do menu do exe (`35769`–`35798`, 样式1–30) | contagem igual (30) + ordem | [Inferência] |
| Grupos 205–235 (barras/linhas/Y/X/V) ≈ ferramentas de desenho/input da toolbar 133 | forma (linhas) + proximidade numérica | [Inferência] |
| Grupos 250–254 (círculos/setas) ≈ playback/travel (play/stop/pausa) | forma | [Inferência] |
| Grupos 327–334 (curva vermelha) ≈ densidade de cetim | forma (curva de densidade) | [Inferência] |
| Grupos 562–566 (linhas com setas) ≈ run stitch | forma | [Inferência] |
| Grupo 1680 (espiral/corda) ≈ coil | forma | [Inferência] |
| Grupo 585 (mão) ≈ pan/arrastar | forma | [Inferência] |
| Grupos 1648–1656 (glifos angulares) ≈ tipos de ponto | forma | [Inferência] |
| Grupos 176–178 (zigzag) ≈ preenchimentos zigzag | forma | [Inferência] |
| Grupos 431–434 (ondas) ≈ ondas/Florentine | forma | [Inferência] |
| "NOT APPLY" (g563, g435, g1648) ≈ placeholder de "sem ícone" | texto no próprio ícone | [Observado] |

**O que continua [Desconhecido] sem execução:** qual ícone é Input A, Input B, Input C ou Complex
Fill; a ordem exata dos ícones nas toolbars em execução; se os RT_ICON 32×32 são de facto os ícones
das toolbars (e não, por exemplo, ícones de caixas de diálogo); a que correspondem os 3 ícones
"NOT APPLY" em execução.

**Nota para o BordadoLab:** não copiar os ícones (são arte do Dahao, 4bpp/8bpp de 2009–2023, com
placeholders repetidos). O que se pode reutilizar é a *taxonomia* — formas de ponto, arcos de motivo,
densidade de cetim — desenhada de novo.

---

## 2. Payload DHP a partir do offset 160

Base: 68 ficheiros (16 `.mot`, 20 `.pat`, 29 `.seq`, 3 `.bdr`), análise em
`rea07/rea07_dhp.json`. O REA-06 mapeou o cabeçalho comum de 160 bytes; aqui segue-se o que vem depois.

### 2.1 Cabeçalho de 160 bytes — refinado [Observado, 68/68 ficheiros]

| Offset | Conteúdo |
|---|---|
| [0:4] | magia (`.DHP` / `.SEQ` / `.BDR`) |
| [4:6] | u16 variável |
| [6:8] | 0, **exceto `.mot` = 1** |
| [8:10] | constante por tipo: mot 2072, pat 1548, seq 1547/1550/1565/1794/1820, bdr 2586 |
| [10:12] | **2012, exceto alguns `.seq` com 2014** — correção ao REA-06, que dizia 2012 constante |
| [12:16] | u32 = tamanho−160, em todos |
| [16:18] | `0x0101` |
| [18:20] | `"ME"` |
| [20:22] | variam por ficheiro (ex.: mot `1f 07`, pat `16 05`, seq `31 05`, bdr `20 08`) |
| [24:27] | 3 bytes variáveis + [27]=0x01 + [28]=0xA0 (160) |
| resto | zeros até ~156 |

Regiões não-nulas do cabeçalho: [0,7], [8,14], [16,22], [24,29].
**Hipótese de checksum testada e rejeitada [Observado]:** u32 [24:28] **não** é CRC32, Adler32 nem soma
dos bytes do payload (valores comparados em 01–03.pat, 01–02.seq, 001–002.mot).

### 2.2 Prefixo do payload [Observado]

- **`.pat` / `.seq` / `.bdr` partilham** `[2, payload_len, nobj?, 56, k, 0, 12|0xCCCCCCCC, ...]`:
  u32[0]=2 constante; u32[1]=payload_len em 20/20 `.pat`, 29/29 `.seq`, 3/3 `.bdr`; u32[2] = 1–6
  (`.pat`), sempre 1 (`.seq`/`.bdr`); u32[3]=56 constante; u32[4] = pequeno (2–12); u32[5] = 0 ou 1;
  u32[6] = 12 (`.pat`, 20/20) ou `0xCCCCCCCC` (`.seq`/`.bdr` — não inicializado); u32[7] = 0 na
  maioria, por vezes lixo.
- **`.mot` é diferente:** `[payload_len−24, 88, 0, 1–3, ...]` — u32[0]=len−24 em 16/16, u32[1]=88
  constante, u32[2]=0, u32[3]=1 (13 ficheiros), 2 (2), 3 (1).

### 2.3 Registos de 32 bytes — geometria validada [Observado]

- Cada registo = **4 pares (i32, i32): `[P0, (a,b), P1, P2]`** — P0, P1, P2 são pontos; (a,b) é um par
  de flags. A secção de dados começa no **offset 68 do payload** (não 56).
- **Relação de comprimento:** `payload_len = 68 + 32×u32[4]` vale para 29/29 `.seq`, 3/3 `.bdr` e só
  8/20 `.pat`. Os 12 `.pat` restantes têm **múltiplos objetos** (ver §2.5).
- **Coordenadas i32 em unidades prováveis de 0,01 mm:**
  - `Circle.bdr` traça um **círculo de raio ~1000 (20 mm de diâmetro)** centrado na origem — pontos
    (0,−1000) → (175,−1000) → (347,−953) → (499,−866) → (998,−2) → (998,172) → … → (−177,−999),
    contínuo entre registos (gaps ~175 unidades, iguais ao espaçamento dentro dos registos).
  - `Rectangle.bdr` traça um **retângulo 50×20 mm** (x −5000..0, y −1000..1000), espaçamento 222.
  - `Heart.bdr` traça um **coração 116×60 mm** (x 0..11601, y −4000..2000).
  - `.seq` são caminhos com espaçamento ~333 unidades (3,33 mm), com zigzags (gaps (±180, ±312),
    (±333, ±333), (0, ±334)); `05.seq` repete o registo 0 no registo 4 (padrão periódico).
- **Continuidade confirmada:** os pontos P0/P1/P2 (saltando o par de flags) formam caminhos contínuos
  entre registos em todos os `.seq`/`.bdr` verificados.

### 2.4 Par de flags (a,b) [Observado; semântica Inferência/Desconhecido]

Valores observados: **(0,0), (1,0), (0,1); nunca (1,1).**

| Ficheiro | (a,b) | Colineares |
|---|---|---|
| Circle.bdr | (1,0) em 12/12 | 0 |
| Rectangle.bdr | (0,0) em 12/12 | 12/12 |
| Heart.bdr | (1,0)×6, (0,0)×2 | 0 |
| 08.pat | (1,0) em 12/12 | 0 |
| 01.pat | (0,0) em 9/9 | 6/9 |
| 11.pat / 12.pat | (0,0) em todos | 1/8 e 3/8 |

- Hipótese em aberto [Inferência]: **a=1 cetim/zigzag vs a=0 run** (Circle=cetim, Rectangle=run, Heart
  misto). Mas **a=0 não implica reto** — 11.pat/12.pat têm (0,0) com poucos colineares — a hipótese
  "a=curva" fica **enfraquecida**.
- **b=1 ocorre exatamente uma vez por ficheiro `.seq` (ou nunca: 01, 25–28.seq não têm), sempre em
  registo de índice ímpar (1 ou 3)** — possível marcador de fim/lantejoula [Desconhecido]. Em
  `.pat`/`.bdr`, b=1 nunca aparece na amostra.

### 2.5 Estrutura multi-objeto dos `.pat` [Observado]

- u32[2] = n.º de objetos. Cada objeto = **cabeçalho de 56 bytes `[56, k, 0, 12, 0,...]` + k×32 bytes**
  de registos.
- `06.pat` (len 1052, nobj=6): cabeçalhos em 12, 132, 252, 372, 492, 612 (espaçamento 120 = 56+2×32);
  objetos 0–4 com k=2; objeto 5 com k=12, registos de 668 a 1052 (668+384=1052 exato). Total:
  12 + Σ(56+32k) = 1052 ✓.
- `02.pat` (len 380, nobj=2): objeto 0 registos de 68 (k=5, até 228); objeto 1 cabeçalho em 228
  `[56, 3, 0, 12, 0,...]`, registos de 284 (k=3, até 380 exato). O alinhamento 284 foi confirmado
  contra 288/292/296 (só 284 dá registos limpos com o par de flags na posição 2–3 e resto 0).

### 2.6 Terminador de objeto [Observado, semântica Desconhecida]

O **último registo de cada objeto tem P1==P2**: `01.seq` `[(-5000,1000),(0,0),(0,0),(0,0)]`;
`05.seq` rec8 `[(1000,1000),(0,0),(0,0),(0,0)]`; `02.pat` obj0 `(5374,-487)` duas vezes; obj1
`(-9155,408)` duas vezes; `06.pat` obj1 `(0,863)` duas vezes; obj0 `(0,0)` duas vezes. O valor do
terminador varia e não é o último ponto do caminho nem o primeiro ponto do objeto seguinte.

### 2.7 Secção [32:68] do payload (36 bytes) [Desconhecido]

Valores float32 pequenos (±3..8) alternados com 0,0 (ex. `01.seq`: −5,85, 0, 4,5, 0, −5,65, 0, 4,5, 0;
`01.pat`: −6,55, 0, 0, 0, −6,53, 0, −4,38, 0) mais `0xCDCDCDCD` (ex. `01.seq` u32[16]=3452816845).
Leitura como array float32 produz NaNs (48/81 em `01.pat`) — não é uma interpretação limpa; os NaNs
vêm de bytes 0xCD/0xCC não inicializados intercalados.

### 2.8 Memória não inicializada no payload [Observado]

Preenchimentos **`0xCDCDCDCD`** (MSVC heap debug, memória não inicializada) e **`0xCCCCCCCC`** (stack
não inicializada) em várias regiões — 0xCDCD como u16 (52685) aparece 46× em cada `.mot`. **O payload
é uma estrutura em memória serializada com campos não inicializados, não um formato de fio limpo.**
Aviso para o BordadoLab: esses bytes não devem ser confiados nem reproduzidos.

### 2.9 `.mot` — estrutura diferente, não decodificada [Desconhecido]

- **Nenhum cabeçalho de objeto `[56, k, 0, 12, 0]` em 001–004.mot (0 ocorrências).**
- Payload com **73% de u16 a zero**, valores pequenos repetidos com contagens fixas em todos os 16
  ficheiros (40×85, 20×85, 1×78, 24×61, 300/7/32×40, 0x8000×36, 0xFFFF ~217–252×) — sugere **tabelas
  fixas (85/61/40 entradas)** e não pontos.
- Primeiros u32s: `[len−24, 88, 0, 1–3, −18932, 3174, −16900, 1576, 39, 0, 18, 1, 0, 0,...]`; zeros de
  ~48 a ~159; em 160: `[25][CD×8][10][9000][0][12][28][20][200]…` (números que parecem parâmetros).
- Fim do payload: `b01ce3ffbc9f0300f029e6ffbc9f0300` — par `(0x9FBC, 0x0003)` repetido.

### 2.10 Escala das coordenadas `.pat` — questão em aberto [Desconhecido]

Os pontos dos objetos `.pat` andam à volta de **x≈−65000, y≈3000–3900** (ex. `02.pat` obj0:
x −64926..5374, y −487..3857; obj1: x −65161..−9155), muito fora do espaço dos `.seq`/`.bdr`
(±10000). Hipóteses não resolvidas: unidade diferente, origem por objeto guardada na secção float,
ou desenho genuinamente deslocado. Os dois objetos de `02.pat` sobrepõem-se no mesmo espaço (x≈−65000).

### 2.11 Contrato de leitura proposto para o BordadoLab [Inferência, a validar]

1. Ler o cabeçalho de 160 bytes; validar magia, `u32[12:16] = tamanho−160`, `0x0101` em [16:18],
   `"ME"` em [18:20], `0xA0` em [28].
2. No payload: ler u32[0]=2 (`.pat`/`.seq`/`.bdr`) ou o prefixo `.mot` (ainda sem contrato).
3. Ler u32[2]=nobj; para cada objeto, ler o cabeçalho de 56 bytes `[56, k, 0, 12, 0,...]` e k
   registos de 32 bytes.
4. Cada registo: 4 pares (i32,i32); ignorar o 2.º par (flags) para a geometria; P0/P1/P2 são pontos
   em unidades prováveis de 0,01 mm.
5. O último registo do objeto (P1==P2) é um terminador — não é um ponto de costura.
6. **Ignorar** bytes `0xCD`/`0xCC` e a secção [32:68] (não interpretada).
7. **Não afirmar** a semântica das flags (a,b) nem a escala `.pat` até haver validação dinâmica.

---

## 3. Os 93 diálogos sem título — identificação

Base: `rea05/rea05_dialogs.json` (English.dll, 200 diálogos) e `rea07/untitled_dialogs_dump.txt`
(assinatura de cada um: rect, n.º de controlos, grupos, botões/radios, labels, bitmaps).

### 3.1 Como foram identificados [Observado]

Três vias, por ordem de força:
1. **Labels/grupos distintivos** no próprio diálogo (ex.: primeira label "Round-end Square").
2. **Emparelhamento por IDs de controlos partilhados** com uma página alta ou com um diálogo com
   título: a linha compacta partilha todos (ou quase todos) os seus IDs com a página correspondente.
   Ex.: 479↔140 Complex Fill (5/5 IDs), 463↔220 (8/8), 465↔351 (6/6), 467↔353 (7/7), 468↔442
   (5/5), 469↔354 (8/8), 470↔352 (8/8), 471↔369 (8/8), 472↔371 (8/8), 473↔391 (8/8), 474↔355
   (6/6), 475↔356 (4/4), 477↔357 (4/4), 461↔139 Input C (3/3), 476↔358 (5/5), 480↔2613 Resize
   Objects (8/9), 481↔367 Lettering (7/8), 478/2616↔2614 Sequin Fill (5/7 cada).
   Emparelhamentos mais fracos: 462↔350 (2/4), 483↔355 (3/4), 466↔358 (5/9), 482↔366 Connectors
   (3/4, empatado com 389 Auto Spacing).
3. **Bitmaps de pré-visualização** (ver §1.4): cada diálogo 488–517/555–559 mostra um desenho técnico
   dimensionado; as letras a–g do desenho correspondem aos campos do diálogo (ex.: 556/557).

Ligações secundárias a diálogos com título (bloco de controlos partilhado, [Inferência]):
200↔388 Shortening (8 IDs 1079–1089), 220↔408 Layout (8 IDs), 391↔241 Auto Applique (8 IDs),
454↔241 Auto Applique (7 IDs), 353↔379 Jagged Edge (9 IDs 1183–1191), 455↔2617 Motif (10 IDs),
354/369↔389 Auto Spacing (4 IDs).

### 3.2 Famílias

**A. Páginas de valores de ponto (altas, 236×332 aprox.)** — cada uma é a página de parâmetros de um
tipo de ponto, mostrada no diálogo tabulado de propriedades do objeto (contentor provável: diálogo
487, que tem um `SysTabControl32` + OK/Cancel/Preview — ver §3.4).

| Diálogo | Nome proposto | Base |
|---|---|---|
| 200 | Satin — Auto Spacing / Auto Split | labels: Satin Count, Minimum Stitch, Auto Spacing, Auto Split [Inferência] |
| 220 | Tatami | labels: Offsets, Back Stitch, Partition Line, Random Factor, Angle, Sequence [Inferência] |
| 350 | Run (ou Manual) — só Spacing + Type | labels mínimas [Inferência] |
| 351 | Run — Number of Runs | label "Number of Runs:" [Inferência] |
| 352 | Zigzag / Variable Length | grupos: Backstitch, Variable Length, Type; Chord Gap [Inferência] |
| 353 | Motif fill — Column/Row + Combination Split | grupos: Column, Row, Combination Split; Pattern, Size X/Y [Inferência] |
| 354 | Coil | labels: Coil Spacing/Width; radios Process Former/Latter [Inferência] |
| 355 | Manual (ou Run) — Length + Spacing | labels: Stitch Length, Spacing [Inferência] |
| 356 | Run — Variable Run Length | labels: Variable Run Length, Run Length, Min Length, Chord Gap [Inferência] |
| 357 | Triple Run | labels: Triple Run Length, Run Count, Min Length, Chord Gap [Inferência] |
| 358 | Motif Run | labels: Motif, Symbol Set, Motif Name, Size X/Y [Inferência] |
| 369 | Coil (variante — Height/Overlap) | labels: Coil Spacing/Width/Height/Overlap [Inferência] |
| 370 | Motif fill — grelha Column/Row | labels: Column/Row, Clip Motifs to fit sharp, Rotation Angle [Inferência] |
| 371 | Satin de dupla camada ("Angel of Second Layer" [sic]) | label "Angel of Second Layer" [Inferência] |
| 391 | E-stitch / compensação de backstitch | labels: Forward/Backstich Lenth [sic], Backstich Offset, Adjust Angle Range, Ignore Last Stitch [Inferência] |
| 400 | Seletor de Stitch Type (stub — só combo) | só "Stitch Type:" + ComboBoxEx32 [Inferência] |
| 442 | Fill — Row/Column/Offset/Error/Fill Direction | labels: Row/Column/Offset/Error/Fill Direction/Stitch Direction/Fix With Shape [Inferência] |
| 454 | Motif — Pattern Size / Special Pattern | labels: Pattern Size, Special Pattern, Keep First/Last Motif [Inferência] |
| 455 | Motif fill — Motif1/Motif2 | labels: Column/Row/Motif1/Motif2, Scale/Clip Motifs to Fit Grid [Inferência] |
| 456 / 457 | Seletor de Type (stub — só combo) | só "Type:" + ComboBoxEx32 [Inferência] |

**Nota de honestidade:** a atribuição exata 350 vs 355 (Run vs Manual) é [Desconhecido] — os dois têm
só Spacing/Length e o manual não distingue as páginas. O mesmo vale para o tipo exato de 200 e 220:
os nomes acima são a melhor leitura das labels, não uma confirmação.

**B. Linhas compactas (faixas de 15–21 px de altura)** — as mesmas páginas em forma de uma só linha,
provavelmente a barra de propriedades rápida. Nome pela página emparelhada (§3.1, via 2) [Observado]:

| Diálogo | Emparelhado com | Nome |
|---|---|---|
| 461 | 139 Input C Property (3/3) | Input C — Column Width (compacto) |
| 462 | 350 (2/4) | Run/Manual (compacto) |
| 463 | 220 (8/8) | Tatami (compacto) |
| 464 | — (labels = 350: Spacing + Type) | Run/Manual (compacto) [Inferência] |
| 465 | 351 (6/6) | Number of Runs (compacto) |
| 466 / 476 | 358 (5/9 e 5/5) | Motif Run (compacto) |
| 467 | 353 (7/7) | Motif fill (compacto) |
| 468 | 442 (5/5) | Fill Direction/Row/Column (compacto) |
| 469 | 354 (8/8) | Coil (compacto) |
| 470 | 352 (8/8) | Zigzag/Variable Length (compacto) |
| 471 | 369 (8/8) | Coil variante (compacto) |
| 472 | 371 (8/8) | Dupla camada (compacto) |
| 473 | 391 (8/8) | Backstitch (compacto) |
| 474 | 355 (6/6) | Manual/Run (compacto) |
| 475 | 356 (4/4) | Variable Run Length (compacto) |
| 477 | 357 (4/4) | Triple Run (compacto) |
| 478 | 2614 Sequin Fill (5/7) | Sequin Fill (compacto) |
| 479 | 140 Complex Fill (5/5) | **Complex Fill (compacto)** — Overlapping Rows, Angle |
| 480 | 2613 Resize Objects (8/9) | Resize Objects — Width/Height % (compacto) |
| 481 | 367 Lettering (7/8) | Lettering — Alphabet/Height/Width % (compacto) |
| 482 | 366 Connectors (3/4) | Connectors — Tie In/Off (compacto) [Inferência] |
| 483 | 355 (3/4) | Stitch Length/Type (compacto) |
| 484 | — (1 ID partilhado, inconclusivo) | Stitch Direction (compacto); página-pai [Desconhecido] |
| 2616 | 2614 Sequin Fill (5/7) | Sequin Fill — Stitch Type/Spacing/Direction (compacto) |
| 460 / 485 | — (0 controlos) | Faixa vazia [Observado] |

**C. Páginas de ponto especial "Radiation" / Bartack (236×332, com bitmap de pré-visualização)** —
todas com bitmap `#atom521`–`#atom567`. O nome é a primeira label do diálogo [Observado]:

| Diálogo | Nome | Bitmap |
|---|---|---|
| 488 | Radiation (base) | 534 — arco com divisões verticais [Inferência: nome não está nas labels] |
| 489 | Round-end Square | 543 |
| 490 | Semi-circle Square | 550 |
| 491 | Circle Square | 551 |
| 493 | Square | 552 |
| 494 | Radiation Shpae [sic] | 553 |
| 495 | Eyelet Radiation | 554 |
| 496 | Semi-circle Radiation | 537 |
| 497 | Square Semi-angle | 535 |
| 498 | Radial Semi-circle | 533 |
| 499 | Eyelet Semi-circle | 531 |
| 500 | Semi-circle | 536 |
| 501 | Square Circle | 538 |
| 502 | Radial Circle | 539 |
| 503 | Eyelet Circle | 526 |
| 504 | Semi-Circle Circle | 540 |
| 505 | Circle | 541 |
| 506 | Square Bar Bartack | 542 |
| 507 | Radial Bar Bartack | 528 |
| 508 | Eyelet Bar Bartack | 544 |
| 509 | Semi-circle Bar Bartack | 545 |
| 510 | Square Long Tail Bartack | 546 |
| 511 | Radial Long Tail Bartack | 547 |
| 512 | Eyelet Long Tail Bartack | 548 |
| 513 | Semi-Circle Long Tail Bartack | 549 |
| 555 | Square | 530 |

Parâmetros comuns da família: Radiation Angle, Left/Right Ratio(%), Bartack Width Adjustment,
Left/Right(mm), Width of Swing Stitch, Left Knife, Right Knife, Parallel/Bartack Part Stitch Spacing,
Stitch Number of Radiation Shape, Length of Circle Pattern, Length for Cutting Cloth.

**D. Páginas de máquina / acabamento (236×332, com bitmap):**

| Diálogo | Nome proposto | Base |
|---|---|---|
| 514 | Underlay | grupos: Underlay, Fabric Rolled-in at Start of Underlay, Joint Underlay, Re-sewing; bitmaps 521+522 [Observado] |
| 516 | Sewing Start | grupos: Sewing Start, Sewing End; bitmaps 523+524 [Observado] |
| 517 | Sewing End | grupos: Sewing Start, Sewing End; bitmaps 525+527 [Observado] |
| 518 | Knife Action / Thread-holding / Sewing Speed | grupos: Knife Action, Electronic Thread-holding, Sewing Speed; Max Speed Limits, Underlay Limits [Observado] |
| 519 | Thread Tension / Presser / Start Position | labels: Thread Tension at Sewing End / at Thread-trimming / at Joint Sewing (0~200), Presser Type/Width (3.0~10.0)/Length (10.0~120.0), Sewing Start Position (2.5~110.0), Multiple Action of Knife [Observado] |
| 556 | Bartack (standard) | grupos: Bartack, Underlay Sewing, Preferred Method, End Stitch; labels Length(a), Spacing(b), Length(c), Run Stitch Length(d), First Stitch Length, Zigzag Spacing(e), Total Stitch Number, Needle-withdrawing Position/Angle, Rotation, Length of Locking Stitch; bitmap 567 (zigzag com dimensões a–e) [Inferência] |
| 557 | Bartack — Half-Moon | grupos: End Stitch, Bartack, Underlay Sewing, Half-Moon; bitmap 574 (arco em meia-lua com dimensões a–g) [Inferência] |
| 558 | Ring (anel) | grupos: Rotation + grupo sem nome; labels Outside/Inside Dia.(a/b), Underlay Sewing Dia., Stitch Number, Start/End Securing Stitch Number, Feeding at Start Point, Real Stitch Number; bitmap 532 (sol radial com a/b) [Inferência] |
| 559 | Eyelet / Star (ilhos) | grupo: Start Position; labels Hole Number, Hole Spacing, Number of Thread between Holes, Length of Start/Locking Stitch, Rotating Angle, Independent Sttich Form [sic], Connecting Method (Not Crossing/Corssing [sic]); bitmap 529 (estrela de 5 pontas num círculo) [Inferência] |

**Nota:** 516 vs 517 — as duas têm os mesmos grupos ("Sewing Start", "Sewing End") e bitmaps
diferentes; o que distingue as duas páginas é [Desconhecido]. 556/557/558/559 são páginas de tipos de
ponto especiais (provavelmente lantejoula/sequin e anel/ilhós); a função exata é [Inferência].

**E. Restantes:**

| Diálogo | Nome proposto | Base |
|---|---|---|
| 189 | Caixa vazia (só OK/Cancel) | 2 controlos, sem texto [Observado] |
| 203 | Página de lista (ListBox + Static) | função [Desconhecido] |
| 218 | Stitch Length / Stitch Number (diálogo pequeno) | labels + OK/Cancel [Inferência] |
| 305 | Preview (Preview(&P) + Advanced(&S) + 2 painéis) | botão Preview; função exata [Desconhecido] |
| 306 | Faixa de propriedades (combo + 3 campos numéricos) | sem texto; função [Desconhecido] |
| 487 | **Contentor tabulado de propriedades** | SysTabControl32 (1361) + OK/Cancel/Preview + lista — é o diálogo-pai que alberga as páginas A/C/D [Inferência forte] |
| 575 | Corner options (Auto Trim / Speed-down) | labels: Add Auto Trim Function code, Reduce Speed when Sharp Corner, Corner Angle (0~180), Stitches of Speed-down (1~5), Common/Extend Dimension [Observado] |
| 30722 | Print (chinês: 打印/文档/页/打印机/端口) | labels chinesas [Observado] |
| 30723 | Print preview toolbar (chinês: 打印/下一页/前一页/放大/缩小/关闭) | botões chineses [Observado] |
| 30734 | Diálogo vazio (0 controlos) | [Observado] |

### 3.3 Os bitmaps de pré-visualização [Observado]

Prancha em `rea07/sheets/bitmaps_preview.png`. Os bitmaps 521–554 são **desenhos técnicos
dimensionados** (fundo cinzento, contorno preto, linhas de cota tracejadas) — cada um é o desenho de
uma variante de bartack/radiacao, e as letras **a–g** do desenho correspondem aos campos do diálogo
(ex.: 556 usa Length(a), Horizontal Stitch Spacing(b), Length(c), Run Stitch Length(d), Zigzag
Spacing(e); 557 usa a–f + Height(f)).

Casos especiais:
- **bmp453 (180×135): foto de flores roxas** (petúnias) — imagem de amostra usada no diálogo 444
  Start/End Setting, com 9 rádios em grelha 3×3 sobre a imagem (as 9 posições de início/fim).
- **bmp140 (102×46) e bmp141 (158×71):** diagramas do Input C (linha com losangos; zigzag com "1" e "2").
- **bmp618 (32×32):** logótipo emCAD (diálogo 100 About).
- **bmp620 (113×39):** diagrama do Auto Underlay com as margens 0, 1, 2, 3.

### 3.4 Resumo da identificação

- **93/93 diálogos com assinatura extraída** [Observado].
- **Identificados com confiança alta (nome nas labels ou emparelhamento de IDs): 55** — família C
  (25, exceto 488), família B (22: 461–463, 465–481, 483, 2616), família D (514, 516–519),
  575, 30722, 30723.
- **Identificados com confiança média ([Inferência], nome pelos parâmetros): 30** — família A (21),
  488, 464, 482, 556–559, 218, 487.
- **Por identificar ([Desconhecido] com controlos principais): 8** — 189 (caixa vazia), 203 (lista),
  305 (preview), 306 (faixa sem texto), 460/485 (faixas vazias), 484 (pai desconhecido), 30734
  (vazio) — mais as distinções 350 vs 355, 516 vs 517 e a função exata de 556–559.

---

## 4. O que continua só por validar em Windows licenciado

Bloqueador de tudo isto: **a pergunta sobre licença/dongle legítimo, feita em 01/01/2027, continua
sem resposta.** Sem ambiente Windows licenciado e isolado, isto fica por provar:

1. Qual ícone é Input A, Input B, Input C ou Complex Fill (e se os RT_ICON 32×32 são os ícones das
   toolbars em execução).
2. Uso real das 55 funções MathLib; parâmetros das 5 funções próprias ImageProcessLib; arestas
   funcionais `emCADPro.exe → ImageProcessLib.dll / English.dll / zlib1.dll / updater.exe`.
3. Semântica das flags (a,b) dos registos DHP; valor do terminador P1==P2; significado dos campos do
   cabeçalho ([4:6], [8:10], [20:22], [24:27], u32[3]=56, u32[2]=nobj); secção [32:68]; escala das
   coordenadas `.pat` (x≈−65000); estrutura do payload `.mot`.
4. Conteúdo dos 3 WAVs e qual é o clique; caminho de menu até ao diálogo 376 e se desmarcá-lo
   silencia o som na 2.10.0.7070.
5. Semântica das palavras 2 e 4 do tipo 240 (DLGINIT); significado dos comandos próprios
   (32787–33250) sem rótulo; estrutura do `.DHE` (sem amostra).
6. Blocos `.mft`; regra exata A/B das paletas e reação às 6 linhas corruptas.
7. Os 93 diálogos: distinções 350 vs 355, 516 vs 517, função exata de 556–559, e os [Desconhecido]
   do §3.4.
8. Manuais de cabeça única (Adobe.PubSec — nenhuma proteção removida).

---

## 5. Correções a REAs anteriores

1. **REA-06, cabeçalho comum:** u16 [10:12] = 2012 **não é constante** — alguns `.seq` têm 2014.
   O mapa de campos do §2.1 substitui o do REA-06.
2. **REA-04, WAV 352:** a dominante é 1.703,7 Hz por canal, não 851,8 Hz (artefacto de tratar o
   estéreo entrelaçado como mono) — já corrigido no REA-05.
3. **REA-06, ícones:** confirmado — IDs de comando não intersectam IDs de ícone/grupo; as tiras
   RT_BITMAP são marcadores em branco. A única correspondência recurso↔grupo é o IDR_MAINFRAME (128).

---

## 6. Inventário de ficheiros (REA-07)

- `REA-07-icones-payload-e-dialogos.md` — este documento.
- `rea07/rea07_icons.json` — inventário de ícones/grupos.
- `rea07/icons/` — 227 PNGs (140 ENG + 87 EXE).
- `rea07/sheets/` — 9 pranchas de contacto (`sheet_*.png`) + `bitmaps_preview.png`.
- `rea07/rea07_dhp.json` — payload DHP (68 ficheiros).
- `rea07/rea07_analysis.json` — cruzamentos e emparelhamentos.
- `rea07/untitled_dialogs_dump.txt` — assinatura dos 93 diálogos.
- `scripts/rea07_icons.py`, `scripts/rea07_sheets.py`, `scripts/rea07_dhp.py`,
  `scripts/rea07_bmp_sheet.py`.

**Entrega:** rascunho local. Nada enviado ao Drive nem ao GitHub; nada mergeado.
