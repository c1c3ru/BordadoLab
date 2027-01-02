# REA-11 — Resíduos estáticos finais do emCADPro 2.10.0.7070

Documento de consolidação da ronda REA-11. Ataca apenas o que a REA-10 §8 deixou
como ainda potencialmente resolvível por via estática. Nada foi executado, nada foi
instalado, nada de HASP/Sentinel, 2-Key.exe / dongleext.exe / Test Mode nem
executados nem analisados para execução, nenhuma licença neutralizada, nenhuma
protecção de PDF removida, nenhum upload para serviços externos. Apenas leitura
estática, em sandbox (`/opt/hatch/bin/run-sandboxed`) quando aplicável.

Base: `~/workspace/emcadpro-rea/` — REA original de 21/12/2026, REA-02 a REA-10,
`rea03/`–`rea09/`, `scripts/`, instalador extraído em `extract/` (174 ficheiros),
venv Python com pefile em `venv/`.

Marca de confiança em cada afirmação, como nas sessões anteriores:
**[Observado]** (lido directamente da fonte), **[Inferência]** (dedução forte a
partir de evidência), **[Suposição]** (preenchimento de lacuna),
**[Desconhecido]** (não resolvível estaticamente, com o teste que o validaria).

## 0. Resumo executivo

| Tarefa | Resultado |
|---|---|
| 1. Blocos `.mot` | Maioria resolvida [Observado]: biblioteca por hash (18 conjuntos distintos), `i32[23]` confirmado 16/16, bbox = span principal 16/16, head constante, gaps = template fixo com flag 1 byte. Fica [Desconhecido]: campo C em 001–004, semântica interna do head, significado exacto da flag do gap. |
| 2. `.pat` floats + terminador | **Regra do terminador RESOLVIDA** [Observado, 73 objectos]: terminador ⟺ flag=0 ⟺ k∉{8,12}. Floats `[32:68]` ficam [Desconhecido], com restrições apertadas (ver §2). Correcção à REA-10 §3.2: o P0 do terminador É um ponto de costura. |
| 3. `.mft` | Maioria resolvida [Observado]: índices variáveis (38/336), zona numérica, flags de capacidade por correlação, prefixo limitado ao offset 160, U+00AB explicado. **Novo nesta ronda:** `[191]=1210`, `[192]=30`, `[193]=700` resolvidos via `FormatValue` do TPL (max stitch / min stitch / max jump). |
| 4. 35 comandos sem rótulo | **Correcção maior:** a conclusão da REA-09/10 estava errada por um off-by-one no cálculo de blocos RT_STRING. **10 dos 35 TÊM tooltip** (listados em §4). 25 continuam sem string. Os 17 hits u32 são artefactos explicados (deslocamentos de `call`, campos de directório de recursos, itens de toolbar já conhecidos). Nenhum dos 35 é ID de recurso. |
| 5. Tiras ↔ páginas, diálogos | **Resolvido em grande parte via atributos do TPL:** 350=Zigzag, 351=E-Stitch, 352=Contour, 355=Straight, 354=Coil, 369=IslandCoil, 356=Run, 357=Triple Run, 200=Satin, 220=Tatami, 391=Easy Looping, 358=Motif Run, 442=SequinFill, 241=AutoApplique, 353=ProgramSplit, 2614=Sequin. Tiras ligadas às páginas por IDs de controlo partilhados (tabela em §5). Ficam [Desconhecido]: qual das tiras 469/471 vai com 354/369 (só ordenação), 189, 306, 30734, e qual das páginas 400/456/457 é a Manual/None. |

**Descoberta transversal desta ronda:** o `emCADPro.exe` e o `English.dll` **não são
o mesmo conjunto de templates traduzido** — são builds diferentes. O exe (chinês)
tem o grupo "Single stitch" (triple: 1086/1091 + 2109) nas páginas 350/351/352/355,
que o English.dll não tem; o English.dll tem os diálogos 189, 306, 2613, 2616 que o
exe não tem; o exe tem as tiras 685, 762 que o English.dll não tem; e cada ficheiro
tem DLGINITs que o outro não tem (483 só em ENG; 350–355 só no exe). Para o
BordadoLab, os templates do **exe são os autoritativos** (é o programa; o DLL de
língua está desactualizado nestes pontos). Ver §6.5.

## 1. Semântica dos blocos `.mot`

Fontes: `rea11/rea11_pass1.json`, `rea11_pass1b.json` (scripts
`scripts/rea11_pass1.py`, `scripts/rea11_pass1b.py`).

### 1.1 Biblioteca de sub-motifs por hash [Observado]

- 49 secções em 16 ficheiros `.mot` colapsam em **18 conjuntos distintos de
  registos** (SHA-256 dos registos) e 22 secções completas distintas
  (cabeçalho+registos+trailer+footer).
- As secções extra são **byte-idênticas entre ficheiros com o mesmo `m`**, a
  coordenadas de biblioteca fixas (ex.: sec0 span `[-9053,3021,-7002,5071]`,
  sec1 `[-10000,4195,-9199,4804]`, sec2 `[-10002,4100,-9600,4702]`), na maioria
  disjuntas do span da principal.
- As principais também aparecem como extras noutros ficheiros: principal de 007
  (N=11) = extra 0 de 009/010/011; principal de 009 (N=8) = extra 1 de 010/011;
  principal de 012 (N=11) = extra 1 de 001–004/008/013–016; principal de 013
  (N=5) = extra 2 de 001–004/008.
- Assinaturas normalizadas (invariantes a translação) agrupam as mesmas formas
  entre ficheiros (6 grupos com >1 membro), mas a partilha é por **identidade
  byte exacta a coordenadas fixas**, não por cópias transladadas.

### 1.2 `i32[23]` confirmado 16/16 [Observado]

O i32 de índice 23 relativo ao payload (offset 92) = offset da última secção
(principal) menos 88. A leitura anterior estava correcta; o meu primeiro script
desta ronda tinha-o rotulado mal (comparava entradas do cabeçalho em vez do
offset). Correcção de erro próprio, não da REA-09.

### 1.3 Bbox do cabeçalho = span principal [Observado, 16/16]

A bbox `[x1,y1,x2,y2]` é igual ao span do P0 principal como
`[xmin, ymax, xmax, ymin]` (y1>y2). A comparação ingénua `bbox==span` do meu
script estava errada, não a REA-09. Verificação cruzada: o span principal de 001
(2000×1598) coincide com o motif 001 por omissão do `Factory.TPL` (2000×1598).

### 1.4 Head de dados é uma constante fixa [Observado]

Payload+88, 16 i32 =
`[1, X, 1, 32, 1210, 40, 40, 0, 700, 40, 2, 56, 0, 400, 40, 40]`, idêntico em
16/16 excepto X (offset da última secção). Os valores 1210 e 700 também ocorrem
na zona numérica do `.mft` (ver §3.5).

**Novo nesta ronda (§3.5):** o `FormatValue` do `Factory.TPL` / `Normal.TPL` diz
`stitch_length="1210" stitch_min="30" stitch_jump_max="700"`. Logo
1210 = comprimento máximo de ponto e 700 = salto máximo, em 0,01 mm
[Inferência forte, TPL + `.mft` [191]/[193] + head `.mot` a coincidirem].
A semântica interna de 40/56/400/2 continua [Desconhecido]
(40≈0,40 mm espaçamento satin, 400≈4,00 mm comprimento tatami são apenas
[Suposição]).

### 1.5 Gaps inter-secções (1392 bytes) são um template fixo [Observado]

- SHA idêntico em todos os ficheiros multi-secção.
- O gap após a secção 0 vs após a secção 1 difere em exactamente **1 byte no
  offset 628** (0 vs 1; i32s `[12,0,14,20]` vs `[12,1,14,20]`). Os gaps após as
  secções 1, 2, 3 partilham um SHA, portanto o byte 628 é 0 após a secção 0 e 1
  após as seguintes (flag primeiro-vs-resto, [Inferência]; significado exacto
  [Desconhecido]).
- Primeiro gap = `1168 + m×1004` bytes; ficheiros m=1 partilham todo o primeiro
  gap (2172 bytes); m=5 partilham os primeiros 228 bytes; m=2/m=3 partilham só
  4 bytes (X difere nos bytes 4–7).

### 1.6 Campo C [Desconhecido para 001–004]

C = N principal em 12/16 ficheiros; diverge só em 001–004 (C=39,6,70,71 vs
N=19,7,9,10). Nenhuma fórmula testada coincide (soma de N, soma de N+1, soma
dos extras, total de bytes das secções). O campo n do cabeçalho (i32[3]):
001=3, 003/004=2, resto=1; significado [Desconhecido].

### 1.7 Trailer/footer

- Footer não-final constante `[0,8,568,2676,1880,0,0]`; footer final
  `[0,47,24,x1×100,ymid×100,x2×100,ymid×100]` verificado 16/16 (já na REA-09).
- Trailer (X,Y) = ponto de preenchimento do terminador, repetido 3×
  [Inferência forte]. Restantes campos do trailer [Desconhecido].

## 2. `.pat`: floats do cabeçalho e regra do terminador

Fontes: `rea11/rea11_pass2.json`, `rea11_pass2b.json`, `rea11_pass2c.json`,
`rea11_pass2d.json`.

### 2.1 Semântica dos registos clarificada [Observado]

Cada registo de 32 bytes contribui com 3 pontos consecutivos de polilinha
(P0,P1,P2); os passos são uniformes (ex.: 05.pat#0: cada passo ≈72,8 em
0,01 mm). O registo terminador contribui só com o seu P0 como ponto real; o
seu P1==P2 é preenchimento.

### 2.2 Regra do terminador RESOLVIDA [Observado, 73 objectos: 41 `.pat` + 29 `.seq` + 3 `.bdr`]

**Terminador presente ⟺ flag=0 ⟺ k∉{8,12}; sem terminador ⟺ flag=1 ⟺ k∈{8,12}.**
Correlação perfeita nos 73 objectos.

**O fecho geométrico NÃO é o determinante** — isto refuta a inferência fraca da
REA-09 nos dois sentidos: 6 objectos terminados fecham exactamente (gap/passo
médio 0,0–0,067; ex.: 15.pat#0, 16.pat#0/#1, 04.pat#0) enquanto os 14 objectos
não-terminados fecham com gap/passo médio 0,987–1,25.

**Caracterização positiva dos objectos k∈{8,12} [Observado]:** contornos fechados
guardados como 8 ou 12 registos (24/36 pontos) SEM terminador; o segmento de
fecho implícito (último P2 → primeiro P0) é ≈ exactamente um passo médio
(rácio 0,987–1,25, 14/14). Contrato do leitor: adicionar um segmento de fecho.
(A contagem anterior de 14 objectos k=2 "fechados" era vácua — um objecto k=2 tem
1 registo nuclear, logo primeiro==último trivialmente.)

### 2.3 Correcção à REA-10 §3.2 — o P0 do terminador É um ponto de costura

**O P0 do terminador é um ponto real do caminho [Inferência forte]:** nos 6
objectos de rácio≈0,0 o P0 do terminador é exactamente igual ao primeiro P0
(ex.: 15.pat#0 último registo
`[(-56992,9586),(83243,-10333),(83243,-10333)]`). A frase da REA-10 §3.2 "o
último registo (P1==P2) é um terminador, não um ponto de costura" está
parcialmente errada — o seu P0 É um ponto do caminho (pelo menos nesses casos);
só P1/P2 são preenchimento. O caso k=2 (06.pat#0: diagonal recta de 4 pontos,
P0 do terminador continua a linha) é consistente com P0 real.

### 2.4 Flags (a,b) — significado continua [Desconhecido] (F-1)

Censo: a=1 em 98/454 registos; objectos com a sempre 1: 02.pat#1, 08.pat#0,
09.pat#0, 14.pat#0, 20.pat#0/#1; a misto: 02.pat#0, 03.pat#0, 17/18/19.pat#0.
Testado e rejeitado: a vs sinal de dy P0→P2 / P0→P1 (a=1: 53 para cima/39 para
baixo; a=0: 190 para cima/116 para baixo — proporcional, sem correlação). b=1 em
24 registos, todos em `.seq`, ≤1 por ficheiro, índice ímpar (consistente com
REA-07/10). 17.pat#0 em zigzag mostra a=1 nos traços descendentes, mas
08.pat#0 (todo a=1, ciclo a subir e a descer) quebra essa leitura.

### 2.5 Floats `[32:68]` — significado continua [Desconhecido], com restrições apertadas [Observado]

- Layout do cabeçalho: `[56, k, flag, 0xCCCCCCCC, 0, f, 0, f, 0, f, 0, f, 1, X]`
  em `.seq` (slots pares a 0); em `.pat` os slots pares são lixo/parecidos com
  ponteiros (raw12/13: 15/9 valores distintos, intervalos 0–41.969.568 /
  0–21.833.040). Quatro floats nos índices u32 5,7,9,11 = dois vectores vec1,
  vec2, magnitude 6,3–9,5.
- Em `.pat` vec1≈vec2 (ângulo <1° em 40/41; excepção 01.pat#0: 33,87°,
  vec1=(-6,5493, 0,0)); quase constante por ficheiro (jitter ~0,005–0,05);
  34 tuplos distintos / 41 objectos.
- Em `.seq` vec1 e vec2 diferem substancialmente (ex.: 03.seq vec1 (-4,48,4,34)
  vs vec2 (4,48,0,0), ~136° de diferença); vec2.y exactamente 0,0 em
  03/08/09/23.seq.
- **Os floats `.seq` são TODOS múltiplos de 1/128** (116/116 valores; recorrentes
  573/128=4,4765625, 637, 701, 765 diferem de 64); **os floats `.pat` NÃO são**
  (ex.: -7,4906×128=-958,8). Assinatura de ponto fixo só em `.seq`.
- Testado e rejeitado (todos com erros numéricos ≫0): centróide, centro do span,
  ângulo do primeiro/último segmento, eixo dominante PCA (objectos k=12 mostram
  vec-vs-PCA ≈ -5,5° mas a PCA é degenerada para ciclos quase quadrados —
  provável artefacto), direcção do preenchimento do terminador (dif. 146–178°),
  offset de posicionamento, cantos da bbox relativos ao centro / primeiro ponto
  (hipóteses A/B no pass2d; melhores erros ~5,5, ex.: Circle.bdr/21.seq).
- Os spans `.seq` são valores redondos em mm (`[-10,-10,10,10]`, `[-10,0,10,20]`,
  segmentos verticais/horizontais a -60/-80 mm, etc.); os caminhos `.seq`
  retraçam-se (ex.: 12.seq linha vertical para baixo e de volta para cima;
  21.seq estrela/gravata-borboleta pelo centro).
- Valores exactamente 0,0 (01.pat#0 vec1.y; 03/08/09/23.seq vec2.y) sugerem que
  alguns slots por vezes não são inicializados / são zero [Inferência fraca]. A
  hipótese "lixo não inicializado" da REA-09 sobrevive mas fica enfraquecida
  pelo paralelismo vec1≈vec2 em `.pat`.

## 3. `.mft`

Fontes: `rea11/rea11_pass3.json`, `rea11/rea11_pass5a.json`,
`rea11/rea11_pass5c.json`, `extract/Template/Factory.TPL`,
`extract/Template/Normal.TPL`.

### 3.1 Índices variáveis [Observado]

Só 38/336 u32 diferem entre os 7 ficheiros: 42–50, 92–100, 145–148 (caracteres
de texto), 194, 198, 225, 226, 230, 246, 247, 248, 259–266. O cabeçalho (23 u32)
é idêntico nos 7.

### 3.2 Zona numérica, índices exactos [Observado]

`[191]=1210`, `[192]=30`, `[193]=700`, `[194]=0` (XX6) / `1` (007 CX9 apenas),
`[195]=0`, `[196]=4000.0f`, `[197]=800.0f`, `[198]=250` (500 só em 006),
`[199]=12` (cabeças, confirmado pelo texto "12头"), `[200]=300.0f`, `[201]=850`
(rpm, confirmado pelo texto "850转"), `[202]=500` (todos os ficheiros),
`[203]=4.0f`. Todos constantes excepto `[194]` e `[198]`.

- `[198]=250/500` é a contagem de mudanças de cor [Inferência forte: o nome de
  006 diz "500次换色" e `[198]=500` só em 006; `[202]=500` em todos os ficheiros,
  portanto `[202]` é outra coisa].
- `[194]=1` só em 007 [Inferência: flag de modelo CX9].
- 1210/700 também aparecem no head de dados `.mot` [Observado, inter-formato].

### 3.3 [NOVO] `[191]`, `[192]`, `[193]` resolvidos via `FormatValue` do TPL [Observado]

O `Factory.TPL` e o `Normal.TPL` (ambos, idênticos neste ponto) contêm:

```
<FormatValue stitch_length="1210" stitch_min="30" stitch_jump_max="700"
             pname="大豪XX6平绣机"/>
```

Logo, em 0,01 mm: **[191]=1210 é o comprimento máximo de ponto (12,10 mm),
`[192]=30` é o ponto mínimo (0,30 mm), `[193]=700` é o salto máximo
(7,00 mm)**. O nome da máquina (Dahao XX6) coincide com o texto do registo A
do `.mft`. Isto resolve três dos oito números pendentes da REA-10 §8 e explica
também os valores 1210/700 do head `.mot` (§1.4).

Ficam [Desconhecido]: `[196]=4000.0f`, `[197]=800.0f`, `[200]=300.0f`,
`[202]=500`, `[203]=4.0f`. (O manual EN, rea03, diz que o ponto máximo a alta
velocidade é geralmente 8 mm — consistente com `[197]=800.0` se a unidade for
0,01 mm (8,00 mm) [Inferência fraca]. 4000,0×800,0 como 400×80 mm (0,1 mm)
continua [Suposição] (REA-08).)

### 3.4 Layout do cabeçalho [Inferência, parcial]

Os últimos 15 valores analisam-se como cinco triplos (100, tamanho, offset):
(100,12,764)=zona `[1210,30,700]`; (100,0,776)=secção vazia/placeholder em 776;
(100,120,776)=zona de floats `[776,896)`; (100,140,896)=zona de flags
`[896,1036)`; (100,308,1036)=cauda `[1036,1344)`. Os primeiros 8 valores
`[100,160,200,164,200,364,200,564]` NÃO se analisam limpamente como directório
— (100,160,200) isolado encaixa (tipo 100, offset 160, tamanho 200) para o
registo A; 164/364/564 são os offsets dos textos A/B/C. Estrutura dos primeiros
8 [Desconhecido].

### 3.5 Flags por índice [Inferência, correlação com os textos da máquina]

- `[224]=6` constante = número de agulhas (texto "6针").
- `[225]=2` ⟺ fita presente (002,005,007), `=1` ⟺ só sequin (003,004), `=0` ⟺
  nenhum (001,006).
- `[246]=1` ⟺ sequin presente (003,004,005,007) [Inferência forte].
- `[248]=1` ⟺ fita presente (002,005,007) [Inferência forte].
- `[247]=1` e `[230]=1` partilham o mesmo padrão (004,005,007) — sequin duplo;
  `[246]`=sequin direito / `[247]`=sequin esquerdo encaixa no registo C de 003
  ("右金片", sequin direito), mas a atribuição `[230]` vs `[247]` é
  [Desconhecido].
- `[226]=1` só em 005/007 (multi-função 3-em-1/4-em-1) [Inferência].
- `[259]=1`, `[260]=6` (vs 1 em todos os XX6), `[261–266]=3` (seis 3s) só em 007
  (CX9/máquina de toalha) — possivelmente uma tabela por agulha (6 agulhas) ou
  parâmetros do dispositivo de toalha [Suposição].
- A atribuição exacta de capacidade por índice continua [Desconhecido] (F-5).

### 3.6 Prefixo 0x00980405 [Desconhecido, delimitado]

Bytes `05 04 98 00` ocorrem SÓ no offset 160 (início do registo A) em cada um
dos 7 ficheiros `.mft`; pesquisado todo o extracto de 174 ficheiros, sem outro
hit (nem no exe/dll/outros ficheiros). O registo B não tem prefixo (mesmo
texto), o registo C também não. Não é uma magia global.

### 3.7 U+00AB no registo C de 001.mft — EXPLICADO [Observado]

U16s do registo C em 001:
`[0x36,0x9488,0x31,0x32,0x5934,0x38,0x35,0x30,0x8f6c, 0x0000, 0x00AB, 0x0000…]`
— texto "6针12头850转" (9 caracteres, idx 0–8), NUL no idx 9, depois 0x00AB no
idx 10, depois zeros. Em 002–007 o texto é mais comprido e o idx 10 contém um
carácter real (ex.: 002 idx 10 = 0x5e26 带). Portanto 0x00AB é um u16
residual/obsoleto visível só porque 001 tem o texto de registo C mais curto;
está um a seguir ao terminador NUL. Se é deliberado (sentinela/checksum) ou
resíduo de buffer é [Desconhecido]; hipóteses de checksum não testadas.

## 4. Última varredura dos 35 comandos sem rótulo — CORRIGIDA

IDs: 32858, 33081, 33074, 35437–35447, 35450–35456, 34980–34986, 34990–34996.
Controlos negativos (IDs de intervalo, não botões): 35448, 35449, 34987–34989.
Fontes: `rea11/rea11_pass4.json`, `rea11_pass4b.json`, `rea11_pass4c.json`,
`rea11_pass4d.json`, `rea11_pass4e.json`, `rea11_pass4f.json`,
`rea11_pass4g.json`, `rea11/rea11_pass5a.json`.

### 4.1 Correcção: 10 dos 35 TÊM texto em RT_STRING [Observado]

A conclusão da REA-09 §5 / REA-10 §8 — "os 35 IDs não têm string em nenhum dos
ficheiros" — estava **errada**. A causa: o cálculo de blocos RT_STRING estava
desfasado de um (usava `id//16 + 1` em vez de `id//16`; o bloco b cobre os IDs
16b–16b+15). Com o cálculo correcto, os blocos necessários são 2053, 2067, 2214,
2215, 2216, 2186, 2187 — e os blocos 2053, 2067, 2214, 2215 **existem** e contêm
texto para 10 dos 35. Verificação cruzada: `English.dll` e `emCADPro.exe`
concordam exactamente em presença/ausência em todos os 7 blocos, diferindo só
na língua (EN vs ZH). Parser independente (`scripts/rea11_pass5a.py`, pefile +
struct) com dump integral dos blocos.

| ID | English.dll (RT_STRING) | emCADPro.exe (RT_STRING) |
|---|---|---|
| 32858 | `\nMotif` | `\n主题花纹填针` (Motif fill) |
| 33081 | `\nShape(H)` | `\n对象整形(H)` (Shape objects) |
| 35437 | `\nPatch Convert Drawing Vectors` | `\n矢量图批量转换` (batch convert vector drawings) |
| 35440 | `\nMerge Overlapped Points of Drawing Vectors` | `\n矢量图形合并重合点` |
| 35441 | `Patch Convert` | `批量转换` (batch convert) |
| 35443 | `\nShow Start and End Icon` | `\n显示起始结束图标` |
| 35444 | `\nResize Objects with no Regenerating Stitches` | `\n不重新生成针迹的对象大小修改` |
| 35450 | `\nMirror` | `\n反射` |
| 35451 | `\nCirclet` | `\n饰环` |
| 35452 | `\nKaleidoscope` | `\n万花筒` |

Notas: o formato `\n<texto>` é o formato MFC de tooltip (o texto antes do `\n`
é o texto de menu/barra de estado; 35441 não tem `\n` inicial, logo é texto de
comando directo). 35437 ("Patch Convert Drawing Vectors") e 35441 ("Patch
Convert") são dois comandos distintos, não duplicados.

**Controlo negativo 35449 TAMBÉM tem tooltip** [Observado]: `\nArray` /
`\n数组`. Portanto 35449 É um comando real ("Array"); o "intervalo" 35448–35449
da toolbar 605 é, na realidade, só 35448 (string vazia). 35449 não é botão da
toolbar 605 — deve ser item de menu ou botão de outra toolbar.

### 4.2 Os 25 que continuam sem string [Observado]

- String vazia em bloco presente: 33074, 35438, 35439, 35442, 35445, 35446,
  35447, 35453, 35454, 35455 (e 35448, controlo de intervalo).
- Bloco 2216 ausente nos dois ficheiros (IDs 35456–35471): **35456**.
- Blocos 2186 e 2187 ausentes nos dois ficheiros (IDs 34976–35007):
  **34980–34986, 34990–34996** (14 IDs).
- Ausência confirmada pelos vizinhos presentes (2188, 2189, 2192; 2215, 2217) —
  não é erro de parse.

Correcção à afirmação da REA-09 "os IDs vizinhos TÊM tooltips (35433–35436,
35457–35465, 35000–35010, 32842–32857, 33075–33080)": **errada** para 35433–35436
(vazios no bloco 2214), 35457–35465 (bloco 2216 ausente) e 35000–35010 (bloco
2187 ausente; 35008–35010 vazios no bloco 2188). Correcta só para 32842–32857
(blocos 2052/2053, todos com texto) e parcial para 33075–33080 (só 33078
`Property(A)` tem texto; 33075–33077 e 33079–33080 vazios). O "intervalo" de
strings vazias/ausentes é portanto muito mais largo do que os 35 — os autores
só escreveram tooltips para alguns comandos da gama 354xx, intercalados
(35437, 35440–35441, 35443–35444, 35449–35452 com texto; o resto vazio).

### 4.3 Hits u32 brutos — todos explicados, nenhum é referência de comando [Observado]

17 hits u32 no total (`rea11_pass4b.json`):

- **`.text` do English.dll (7 hits): falsos positivos.** 35443, 35454, 34983,
  35449 (controlo) precedidos de `0xE8` = operando rel32 de `CALL` (o valor é
  um deslocamento de salto, não um ID). Os 3 hits de 34992 são sobreposição
  modrm+disp de instruções `MOV` (`89 B0 88 00 00 00`, `8B …`). O controlo de
  intervalo 35449 aparece da mesma forma — confirma coincidência.
- **`.rsrc` (10 hits): campos de estrutura, não referências.**
  - `emCADPro.exe` 0x1060EF0 (33081) → recurso RT_TOOLBAR 239, offset 8: o
    único item da toolbar 239 (já conhecido). 0x1060F00 (34982) → RT_TOOLBAR
    271, offset 12. 0x1060F20 (34992) → RT_TOOLBAR 273, offset 12. São os
    próprios itens das toolbars (u16 seguidos de 0x0000), já conhecidos.
  - `emCADPro.exe` 0xCB3D8C/0xCB3DA4/0xCB3AEC e `English.dll`
    0x10032194/0x100321AC/0x10031EF4 (35440/35456/34992): dentro dos
    directórios de linguagem dos ícones (nós `[3, N]`), no campo
    `OffsetToData` da entrada — offsets relativos das entradas de dados
    (diferem de 0x10 = tamanho de `IMAGE_RESOURCE_DATA_ENTRY` por ícone
    consecutivo). O valor é um offset, não um ID.
  - `English.dll` 0x1002DAB7 (35456): artefacto de fronteira no directório de
    tipo RT_ICON: byte `0x80` (bit alto do `Offset` da entrada anterior) +
    `0x8A` (byte baixo do `Name`=138 da entrada seguinte) + `00 00`.
    Verificado por caminhada da árvore de recursos (`rea11_pass4f.json`).
- **Controlos negativos:** os IDs de intervalo aparecem da mesma forma que os
  35 (ex.: 35449 como operando de `CALL`), o que confirma que os hits u32
  brutos são ruído.

### 4.4 Censo de IDs de recurso [Observado]

Enumerados TODOS os IDs de recurso por tipo nos dois ficheiros
(`rea11_pass4g.json`): CURSOR, BITMAP, ICON, MENU, DIALOG, STRING, ACCELERATOR,
GROUP_CURSOR, GROUP_ICON, VERSION, MANIFEST, DLGINIT, TOOLBAR (997 recursos no
exe, 803 no DLL). **Nenhum ID de recurso é igual a nenhum dos 35.** (Os
recursos de ID grande que existem — ex.: BITMAP 33251, DIALOG 35412, TOOLBAR
33251 — não estão entre os 35.)

### 4.5 Varredura de mensagens MFC, diálogos, aceleradores, bitmaps — zero [Observado]

- Padrão de message-map MFC (`0x111, 0, nID, nLastID`): **0 hits** nos dois
  ficheiros — consistente com o exe estar empacotado com VMProtect
  (`.vmp0`/`.protect`) e o English.dll ser só recursos; não é prova de ausência.
- Nenhum dos 35 aparece como número isolado em `rea06/exe_dialogs.json` ou
  `rea05/rea05_dialogs.json` (controlos de diálogo); os hits em
  `rea06/rea06_analysis.json` e `rea05/rea05_analysis.json` são só os próprios
  documentos de análise a mencionar os IDs; `rea06/bitmaps.json`: 0 hits.
- Nenhum dos 35 está em nenhuma tabela de aceleradores (tabela 128 com 63
  entradas + 30997 com 3, já na REA-05).

**Balanço da tarefa 4:** 10/35 resolvidos (tooltip); 25/35 ficam [Desconhecido];
a validação continua a ser o teste dinâmico C-1 da REA-10 (clicar em cada botão
da toolbar em Windows licenciado) — agora só para os 25 sem tooltip, mais a
confirmação de que os 10 com tooltip correspondem aos botões esperados.

## 5. Ligações tira ↔ página, diálogos 189/306/30734, função de 350/351/352/355 e página Manual

Método: (a) IDs de controlo partilhados entre tira e página (o código liga
pelo ID — o edit/combo da tira e o da página partilham o ID quando são o mesmo
parâmetro); (b) rótulos (EN no `English.dll`, ZH no exe); (c) atributos das
secções `Property` do `Factory.TPL`/`Normal.TPL` (os valores por omissão de cada
tipo de ponto); (d) manual EN §§5.6, 5.7, 6.1–6.8. Atenção: os IDs de controlo
são reutilizados entre diálogos com significados diferentes (ex.: 205 é edit de
espaçamento em 355, de comprimento em 354, de ângulo máximo em 2614 e combo em
2616; 1112 é combo de contagem em 357 e updown em 685; 1031/1032 são
edit/updown em 241 e checkboxes em 358) — o casamento por ID só vale combinado
com rótulos e semântica. Fontes: `rea11/rea11_pass5a.json`,
`rea11/rea11_pass5b.json`, `rea11/rea11_pass5c.json`,
`rea05/rea05_dialogs.json`, `rea06/exe_dialogs.json`,
`rea09/rea09_pass8.json`, `rea03/emCAD_User_Manual.pdftotext.txt`,
`extract/Template/Factory.TPL`.

### 5.1 Páginas ↔ tipos de ponto — resolvido via atributos do TPL [Observado/Inferência forte]

Os atributos TPL são os valores por omissão de cada tipo; o conjunto de
atributos de cada secção casa com o conjunto de controlos da página.

| Página | Tipo | Evidência |
|---|---|---|
| 200 | **Satin** | Manual §6.1 (Spacing, Satin Count, Auto Spacing, Auto Split) + TPL `Satin Stitch_Spacing/Satin_Count/Auto_Spacing/Adjust/Auto_Split/Length/Min_Stitch` + rótulos EN idênticos [Observado] |
| 220 | **Tatami** | TPL `Tatami back_stitch/stitch_length/space/stitch_min/offset/offset_a/offset_b/sequence0–7/size_sequence/angle/random` + rótulos EN (Spacing, Length, Min, A:, B:, Sequence:, Angle:, Random Factor) [Inferência forte] |
| 350 | **Zigzag** | TPL `ZigZag Stitch_Space="100"` (só espaçamento) + ENG 350 só Spacing + manual §6.2 "only one option of Stitch Spacing" [Inferência forte] |
| 351 | **E Stitch** | TPL `Estitch count_run="1" space="200"` + ENG 351 Spacing + Number of Runs [Inferência forte]. Conflito registado: o manual §6.4 diz que a página de E-Stitch tem "only one option, the Stitch Spacing" — o TPL e a página mostram count_run/Nº de runs; o manual está simplificado/desactualizado neste ponto, ou o count_run=1 por omissão não era exposto na versão do manual. |
| 352 | **Contour** | TPL `Contour space/length/offset/length_min/chord/radom/variable/backstitch` (8 attrs) ↔ controlos de 352 (Spacing, Length, Offset Fraction, Variable Length, Chord Gap, Random Factor, Vary Stitch Length, Backstitch) [Inferência forte]. Correcção: a REA-09/10 não tinha atribuído 352; a hipótese "352=Tatami" está errada — Tatami é 220. |
| 353 | **ProgramSplit** | TPL `ProgramSplit stitch_length/space/stitch_min/offset_a/random/style/extent/space_row/offset_row/space_col/offset_col` ↔ rótulos de 353 (Pattern, Size X/Y, Spacing, Offset, Stitch Spacing/Length/Min, Offset A, Random Factor) [Inferência] |
| 354 | **Coil** | TPL `Coil length/space/width/closed_former/closed_latter` ↔ rótulos de 354 (Length, Coil Spacing, Coil Width, Treatment front end 1680 / back end 1681 = closed_former/latter) [Observado] |
| 355 | **Straight** | TPL `Straight Stitch_Length="200" Stitch_Spacing="50"` ↔ ENG 355 Length + Spacing [Inferência forte] |
| 356 | **Run (OutlineRun)** | TPL `OutlineRun Run_Length/Min_Length/Chord_Gap/Variable_RunLength` + manual §5.7 exacto + rótulos EN [Observado] |
| 357 | **Triple Run (OutlineTripleRun)** | TPL `OutlineTripleRun` = OutlineRun + `Run_Count="3"` + rótulos EN (Triple Run Length, Run Count) + DLGINIT 1112 com ímpares 3–15 (manual §5.7 Triple Liner, ímpar 3–15) [Observado] |
| 358 | **Motif Run (MotifSatin)** | TPL `MotifSatin pgroup/pname/extent_x/y/space/reserve_first/reserve_last/sharp` ↔ rótulos de 358 (Symbol Set, Motif Name, Size X/Y, Spacing, Keep First/Last Motif, Sharp Process) [Inferência forte] |
| 369 | **IslandCoil** | TPL `IslandCoil length/space/width/height/overlap` ↔ rótulos de 369 (Length, Coil Spacing, Coil Width, Coil Height, Coil Overlap) [Observado] |
| 371 | **Perpendicular** | TPL `Perpendicular Stitch_Length/Stitch_Spacing/Angle="90"` ↔ 371 (Length, Spacing, "Angel of Second Layer") [Inferência] — o rótulo "Second Layer" vs "Angle" é um ligeiro desajuste; a hipótese alternativa é um ponto de duas camadas. |
| 391 | **Easy Looping (SimpleTowel)** | Manual §6.5 (Forward/Backstitch Length, Spacing, Offset, Adjust Angle Range) + TPL `SimpleTowel Fordward_Stitch_Length/Fordward_Stitch_Ignore/Backward_Stitch_Length/Backward_Stitch_Shirink/Space/Offset/Angle` (o TPL não tem secção "EasyLooping"; "SimpleTowel" é o nome interno do dispositivo/método) [Inferência forte] |
| 241 | **AutoApplique** | TPL `AutoApplique run_offfset/frame_out_*/stitch_method/satin_length/comb_*/zigzag_*` ↔ rótulos de 241 (Guide Run, Track, Cover, Frame Out, Stitch Length, Type, Width, Inside/Outside) [Inferência forte]. DLGINIT do combo Type (1026): ENG `[None, Satin, E Stitch, Zigzag]`; EXE `[无, 平针, E字形针, 锯齿形针]` — o segundo item diverge (ENG "Satin" vs EXE 平针 = ponto corrido/Run): discrepância de tradução ou de versão entre os dois ficheiros (ver §5.7). |
| 442 | **SequinFill** | TPL `SequinFill space_row/space_col/offset/dir/position/direction/fit/error` ↔ rótulos de 442 (Row, Column, Offset, Error, Fill Direction, Position, Stitch Direction, Fix With Shape) [Inferência forte] |
| 2614 | **Sequin (OutlineSequinDrop)** | TPL `OutlineSequinDrop drop_dir/angle_max/...` ↔ rótulos de 2614 (Drop Stitch Direction, Max Angle, Sequin Fill, Match Sequin) [Inferência forte]. 2614 é um diálogo popup com caption (estilo 0x10c00048), não uma página filha. |
| 2617 / 370 / 455 | **Motif Fill** | TPL `Motif space_col/offset_col/space_row/offset_row/scale/trim/angle/...` + grupos Motif1/Motif2 + Scale/Clip to fit [Inferência]. Três variantes de página de Motif Fill; só 2617 tem os selectores 1211–1215 (ver §5.2). |

Também resolvido pelo TPL: **1086 = "Satin Count" na página 200** (rótulo EN) e
"Forward count" (前进计数) nas páginas 350/351/352/355 do exe — o mesmo ID de
controlo reutilizado com significados diferentes por página; o DLGINIT
`[1,3,5,7,9,11,13,15]` é comum (contagens ímpares, manual §§5.6–5.7 triple).
**1091 = "Return count"** (返回计数) nas mesmas páginas do exe.

### 5.2 Tiras ↔ páginas por IDs de controlo partilhados

| Tira | Página | IDs partilhados (tira ⊆ página) | Confiança |
|---|---|---|---|
| 462 (Spacing, edit 1084) | **200 Satin** | 1026, 1084, 1085 exactos | [Observado] |
| 463 (Spacing+Length+Min) | **220 Tatami** | 1026, 1058, 1059, 1060, 1061, 1062, 1063 exactos | [Observado] |
| 464 (Spacing, edit 1058) | **350 Zigzag** | 1026, 1058, 1059; rótulos só Spacing | [Inferência] (1058/1059 também existem em 351/220; os rótulos desempatam) |
| 465 (Spacing+Runs) | **351 E-Stitch** | 1026, 1058, 1059, 1060, 1061; rótulos = 351 | [Inferência] (220 partilha os IDs; os rótulos desempatam) |
| 466 (Symbol/Motif ×2) | **2617 Motif Fill** | selectores 1211/1213/1212/1214 + Select 1182/1210 + Clear 1215 | [Observado] |
| 467 (Pattern+Spacing+Length) | **353 ProgramSplit** | 209, 244, 257, 1026, 1085, 1097 exactos | [Observado] |
| 468 (Fill Dir+Row+Column) | **442 SequinFill** | 1026, 1356, 1357, 1359 exactos | [Observado] |
| 469 (Coil simples) | **354 Coil ou 369 IslandCoil** | 201, 205, 209, 1026, 1097, 1106, 1107 (idêntico nas duas páginas) | [Desconhecido] qual das duas; ver §5.3 |
| 470 (Spacing+Length+Offset) | **352 Contour** | 201, 221, 222, 1026, 1059, 1097, 1098 exactos | [Observado] |
| 471 (Coil simples) | **354 Coil ou 369 IslandCoil** | idêntico a 469 | [Desconhecido] qual das duas; ver §5.3 |
| 472 (Length+Spacing+2nd Layer Angle) | **371 Perpendicular** | 201, 205, 207, 226, 1026, 1085, 1097 exactos | [Observado] |
| 473 (Spacing+Fwd/Back Length) | **391 Easy Looping** | 1026, 1058, 1060, 1064, 1065, 1112, 1196 exactos | [Observado] |
| 474 (Length+Spacing) | **355 Straight** | 201, 205, 1026, 1085, 1097; rótulos = 355 | [Inferência] (353/371 partilham os IDs; os rótulos desempatam) |
| 475 (Run Length) | **356 Run** | 201, 1026, 1108 exactos | [Observado] |
| 476 (Symbol Set+Motif Name) | **358 Motif Run** | 1211/1213/1182 + Type; rótulos = 358 | [Inferência forte] |
| 477 (Triple Run Length) | **357 Triple Run** | 201, 1026, 1111 exactos | [Observado] |
| 478 (Spacing+Drop Stitch Direction) | **2614 Sequin** | 1379, 1032, 204 + rótulo "Drop Stitch Direction" = rótulo de 2614 | [Inferência] (2614 não tem o combo 1026; o 205 da tira é combo, em 2614 é edit de Max Angle — IDs reutilizados) |
| 2616 (Spacing+Direction) | **2614 Sequin** | igual a 478, rótulo "Direction:" | [Inferência]; 2616 só existe no English.dll |
| 762 (Spacing+204+1379/1032) | **2614 Sequin** | 204, 1379, 1032 + Spacing | [Inferência]; 762 só existe no exe |
| 685 (Spacing, edit 201) | **352 Contour** | edit 201 é o edit de espaçamento só em 352 | [Inferência fraca] (updown 1112 ≠ 1059 de 352; 352 ficaria com duas tiras, 470 e 685) |
| 483 (Length+Type) | **241 AutoApplique** | 1026, 1031, 1097 (1031 = Stitch Length do Guide Run de 241) + DLGINIT de 483 `[None, Run, E Stitch, Zigzag]` (tipos de linha, adequados a um guide run) | [Inferência]; ver §5.4. Caveat: o DLGINIT da própria 241 é `[None, Satin, E Stitch, Zigzag]` (ENG) — as listas diferem no segundo item (Run vs Satin); o elo 483↔241 assenta no edit 1031 partilhado, não em listas idênticas. |

Todas as tiras têm estilo `WS_CHILD|WS_VISIBLE|DS_SETFONT|DS_FIXEDSYS`
(0x50000048) — são diálogos filhos embutidos — excepto 483 (ver §5.4) e 189
(ver §5.5).

### 5.3 Tiras 469/471 ↔ páginas 354/369

- 354 = Coil e 369 = IslandCoil estão **resolvidos** pelos atributos TPL (§5.1).
- As tiras 469 e 471 têm **exactamente o mesmo conjunto de controlos** (mesmos
  IDs 201/205/209/1026/1097/1106/1107, mesmos rótulos Length/Coil Spacing/Coil
  Width) — o subconjunto comum às duas páginas. Nenhum ID ou rótulo as
  distingue.
- Diferenças só de geometria e texto: ENG 469 é 399×18 com rótulos abreviados
  ("Sti. Length", "Sti. Type", sem dois-pontos) e combo Type de 61; ENG 471 é
  411×17 com rótulos completos ("Stitch Length:", "Stitch Type:") e combo de 72
  (igual às páginas). EXE 469 é 456×18; EXE 471 é 510×17. As páginas têm o
  mesmo tamanho nas duas (354: 362×252 exe / 293×177 eng; 369: igual), portanto
  a largura não desempatam.
- Emparelhamento por ordenação consistente em três listas independentes (TPL:
  Coil antes de IslandCoil; páginas: 354 antes de 369; tiras: 469 antes de 471):
  **469↔354 (Coil) e 471↔369 (IslandCoil) [Inferência]** — fraca-moderada; a
  confirmação exige o teste dinâmico (seleccionar um objecto Coil e um Island
  Coil e ver qual tira aparece). A hipótese alternativa (duas tiras para dois
  hosts diferentes, sem relação com as páginas) não pode ser excluída
  estaticamente.

### 5.4 Tira 483

- Rect 226×17 (exe) / 199×17 (eng), 6 controlos: Stitch Length (edit 1031 +
  updown 1097) + Stitch Type (combo 1026). Estilo 0x40080048
  (`WS_CHILD|WS_BORDER`) — com borda, ao contrário das outras tiras (0x50000048
  sem borda). DLGINIT só no English.dll: combo 1026 ←
  `[None, Run, E Stitch, Zigzag]`.
- O edit 1031 é o "Stitch Length" do Guide Run da página 241 (AutoApplique),
  que partilha 1026/1031/1097 com 483. A lista de 4 tipos de linha encaixa num
  guide run de aplique. **483↔241 [Inferência]**.
- Caveat: o DLGINIT da própria 241 é `[None, Satin, E Stitch, Zigzag]` (ENG) /
  `[无, 平针, E字形针, 锯齿形针]` (EXE) — difere do de 483 no segundo item (Run
  vs Satin; e o EXE da 241 diz 平针/Run onde o ENG diz "Satin"). O elo 483↔241
  assenta no edit 1031 partilhado e no carácter de linha da lista, não em
  listas idênticas. A divergência Satin-vs-平针 dentro do DLGINIT 241 é mais
  um dado de divergência entre builds (ver §5.7).
- Nota: 483 partilha o estilo com borda com o diálogo 189 (§5.5) — pista fraca
  de que possam pertencer à mesma janela-pai [Suposição]. 1031 aparece também
  em 358, 383, 384, 386, 394, 401, 454, 486, 2614 — o casamento por ID não é
  único; é o conjunto (IDs + lista de 4 tipos + Length) que aponta para 241.

### 5.5 Diálogos 189, 306, 30734

**189 — painel filho, função [Desconhecido].** Só no English.dll (ausente no
exe). Rect 187×362, estilo 0x40080048 (`WS_CHILD|WS_BORDER`), 2 controlos:
OK (id 1) em [130,0,50,14] e Cancel (id 2) em [75,0,50,14] — ambos no TOPO
(y=0). Sem DLGINIT, sem outros controlos. É um contentor: o conteúdo é criado
dinamicamente (o OK/Cancel no topo é invulgar — normalmente está em baixo).
187 de largura é demasiado estreito para alojar as páginas de pontos (293–362)
ou as tiras (199–576). Teste dinâmico: encontrar a janela que aloja este painel
de 187×362 com OK/Cancel no topo.

**306 — tira sem rótulos, função [Desconhecido].** Só no English.dll (ausente
no exe). Rect 436×23, estilo 0x40000048 (`WS_CHILD`), 8 controlos numa só fila:
combo 1352 (#atom133) em [14,5,125,75]; edits 1033+updown 1353, 1034+updown
1035, 1036+updown 1037 (três parâmetros numéricos de 40 de largura); ComboBoxEx32
1027 em [303,4,86,75]. **Nenhum rótulo** (nenhum static de texto). Sem DLGINIT.
O rótulo "import-options strip" da REA-09 não se confirma estaticamente: os IDs
colidem com outros controlos de classes diferentes (1352 é checkbox no diálogo
307 "DST、DSB File Open Options"; 1027 é combo de Baseline no diálogo 367
"Lettering" e no 408 "Layout"), portanto não há gémeo de página determinável
por IDs. A forma (combo + 3 números + ComboBoxEx com ícones) é compatível com
uma barra de opções de importação ou de lettering, mas sem rótulos não se
distingue. Teste dinâmico: percorrer os fluxos de importação (DST/DSB, imagem,
Auto Trace) e de lettering e ver quando aparece a tira de 436×23.

**30734 — template MFC vazio, identidade exacta [Desconhecido].** Presente
identicamente nos dois ficheiros. Rect [9,26,183,70], 0 controlos, estilo
0x80c800c8 (popup com caption+sysmenu), `ex: false` (DLGTEMPLATE antigo, não
EX). Vizinhos 30721 (New), 30722 (Print), 30723 (Print preview toolbar) são
diálogos-padrão MFC (gama AFX_IDD_*). Quase de certeza outro template-padrão
MFC (não específico da aplicação): está na gama 3072x, é vazio, e é idêntico nos
dois ficheiros. A identidade MFC exacta (qual AFX_IDD_*) não se determina a
partir dos recursos. Teste dinâmico: accionar os diálogos-padrão MFC (New,
Print, Print Preview, Insert Object, Customize Toolbar) e ver qual apresenta um
diálogo vazio de 183×70.

### 5.6 Função exacta de 350/351/352/355 e página Manual

Ver tabela §5.1. Em resumo: **350=Zigzag** (só Spacing; partilhada com E-Stitch
apenas no sentido em que o manual descreve as duas como "só Spacing" — mas o
TPL mostra que E-Stitch tem count_run, logo E-Stitch é 351, não 350);
**351=E-Stitch** (Spacing + Number of Runs = count_run); **352=Contour**
(Spacing+Length+Offset+Variable Length+Chord Gap+Random Factor+Backstitch);
**355=Straight** (Length+Spacing). A hipótese da REA-09 "350 vs 355 = Run vs
Manual" está refutada: **356 é Run** (manual §5.7 exacto + TPL OutlineRun) e
nenhuma destas quatro é Manual.

**Página Manual:** não há secção "Manual" nas `Property` do TPL, nem entrada
"Manual" na lista de tipos das strings (40027–40050: Satin, Tatami, Zigzag,
E Stitch, Contour, ProgramSplit, Coil, IslandCoil, Motif Fill, Straight,
Perpendicular, Easy Looping, Sequin, Run, Triple Run, Motif Run, Sequin Run
Auto/Manual). "Manual" aparece só como método de input ("Manual Triple Run"
32816, "Manual Satin" 32818, "Manual Sequin" 33091) — não é um tipo de ponto
do combo Type. As páginas só-Type (400/456/457) são para tipos sem parâmetros
(o mais plausível é "None", string 2516 'NONE'). Qual das três é a página
Manual/None fica **[Desconhecido]**: 400 usa o rótulo "Stitch Type:" (como a
família de pontos) e mede 327×210 (ENG) / 317×210 (exe); 457 mede 293×177 nos
dois ficheiros (igual ao tamanho da família de páginas 354/356/369 em ENG) mas
usa o rótulo curto "Type:"; 456 mede 310×278 (mais alta que todas as páginas de
pontos — provavelmente pertence a outra folha de propriedades). Teste dinâmico:
seleccionar o tipo None/Manual e ver qual das três páginas aparece.

### 5.7 Divergência EXE vs English.dll nas páginas 350/351/352/355 [Observado]

| Página | ENG (English.dll) | EXE (emCADPro.exe) |
|---|---|---|
| 350 | 8 controlos, 297×210: Type+Spacing | 16 controlos, 362×252: + Times (2191) + Forward/Return counts (1086/1091) + grupo Single stitch (2109) |
| 351 | 11 controlos, 318×230: Type+Spacing+Runs | 16 controlos, 362×252: + Forward/Return counts (1086/1091) + grupo 2109 |
| 352 | 35 controlos, 283×182 | 41 controlos, 362×252: + 1086/1091 + 2109 + Sharp corner (1032) + rótulos 1780/1781 |
| 355 | 12 controlos, 325×230: Type+Length+Spacing | 17 controlos, 362×252: + 1086/1091 + 2109 + rótulos 1780/1781 |
| 354/356/369 | contagens idênticas | contagens idênticas |

O exe acrescentou o grupo "Single stitch" (单一针步: forward count 1086 +
return count 1091, DLGINIT ímpares 1–15, manual §§5.6–5.7 triple) às quatro
páginas de linha (Zigzag, E-Stitch, Contour, Straight) — e 350 ganhou ainda o
"Times" (2191, 次数). O DLGINIT correspondente existe só no exe. Em sentido
inverso, o DLGINIT de 483 existe só no English.dll. Conclusão: builds
diferentes, não só traduções. Para o BordadoLab, os templates do exe são os
autoritativos.

## 6. Correcções a REAs anteriores

1. **REA-10 §3.2 (terminador `.pat`) — parcialmente errada.** "O último registo
   (P1==P2) é um terminador, não um ponto de costura": o P0 do terminador É um
   ponto do caminho (ver §2.3). Só P1/P2 são preenchimento.
2. **REA-09 §5 / REA-10 §8 (RT_STRING dos 35) — errada.** O cálculo de blocos
   estava desfasado de um; 10 dos 35 TÊM tooltip (ver §4.1). A afirmação sobre
   os vizinhos com tooltips também estava errada para 35433–35436, 35457–35465 e
   35000–35010 (ver §4.2). Os blocos correctos são 2053, 2067, 2214, 2215
   (presentes) e 2216, 2186, 2187 (ausentes).
3. **REA-09 "350 vs 355 = Run vs Manual" — refutada.** 356 é Run (manual §5.7
   + TPL OutlineRun); 350=Zigzag, 351=E-Stitch, 352=Contour, 355=Straight
   (ver §5.1). 352 não é Tatami — Tatami é 220.
4. **REA-09/10 "469/471↔354/369 [Desconhecido]" — parcialmente resolvido.**
   354=Coil e 369=IslandCoil estão provados pelos atributos TPL; só o
   emparelhamento tira↔página fica por confirmar (ordenação → 469↔354,
   471↔369, [Inferência]).
5. **REA-09/10 "tira 483 ambígua entre 355 e páginas Coil" — resolvida como
   [Inferência].** 483↔241 (AutoApplique), via IDs 1031/1097/1026 + DLGINIT
   `[None, Run, E Stitch, Zigzag]`.
6. **REA-10 §8 (`.mft` 1210/30/700 por explicar) — resolvido.** Via
   `FormatValue` do TPL: 1210=max stitch, 30=min stitch, 700=max jump
   (ver §3.3). O mesmo par 1210/700 explica o head `.mot` (§1.4).
7. **REA-09/10 (pressuposto implícito: ENG = tradução do exe) — errado.** Os
   dois ficheiros são builds diferentes (ver §5.7): grupo triple só no exe,
   diálogos 189/306/2613/2616 só no ENG, tiras 685/762 só no exe, DLGINITs
   assimétricos.
8. **Erros próprios desta ronda, corrigidos no decorrer:** (a) o meu primeiro
   script rotulou mal `i32[23]` (comparava entradas do cabeçalho) e a comparação
   `bbox==span` (a bbox é `[xmin, ymax, xmax, ymin]`) — a REA-09 estava certa
   nos dois pontos; (b) o cálculo de blocos RT_STRING do pass4 estava desfasado
   de um — corrigido no pass5a (ver §7).

## 7. Registo de erros e incidentes da ronda

- **Sandbox HOME:** dentro de `run-sandboxed`, HOME é `/run/sandbox-home`
  enquanto o cwd fica em `/home/hatch/workspace/emcadpro-rea`; os scripts têm
  de resolver BASE a partir de `__file__`
  (`os.path.dirname(os.path.dirname(os.path.abspath(__file__)))`), NÃO de
  `os.path.expanduser("~")`. O venv Python tem de ser declarado com
  `--input venv/` para ficar visível. (Já conhecido da sessão anterior;
  registado aqui para a próxima.)
- **Pass4 (RT_STRING): off-by-one no cálculo de blocos** (`id//16 + 1` em vez
  de `id//16`), que produziu a conclusão errada "nenhum dos 35 tem string".
  Detectado e corrigido no pass5a com dump integral dos blocos e verificação
  cruzada EN/ZH (ver §4.1 e correcção 2).
- **Pass4b:** hits u32 brutos inicialmente ambíguos; resolvidos com contexto de
  bytes + controlos negativos (35449) + caminhada da árvore de recursos
  (pass4c/4d/4e/4f) + censo de IDs (pass4g).
- **Pass4c/4f:** erros de API do pefile (`'Structure' object has no attribute
  'VirtualAddress'`; `'ResourceDirData' object has no attribute 'directory'`;
  `'ResourceDirEntryData' object has no attribute 'OffsetToData'`) — corrigidos
  com `lang.data.struct.OffsetToData`/`Size` e `entry.struct.OffsetToData`, e
  com a regra de que os offsets de directório são relativos ao início da secção
  `.rsrc`.
- **Pass2b:** crash em `first_seg_ang` a None para k=2 (objectos de 1 registo
  não têm ângulo de segmento) — corrigido no pass2c com tratamento do caso.
- **MEMORY.md alterado por fora durante a sessão** (actualizações ConcursoLab
  02/01) — sem impacto no âmbito REA-11.

## 8. Pendências finais — o que ficou [Desconhecido] e o teste que resolve

| # | Item | Estado | Teste dinâmico (Windows licenciado) |
|---|---|---|---|
| P-1 | Floats `.pat` `[32:68]` (vec1/vec2) | [Desconhecido] | Criar objectos `.pat` variando um parâmetro de cada vez (posição, ângulo, escala) e observar os 4 floats; comparar com os vectores de direcção do objecto. |
| P-2 | Flags `.pat` (a,b) | [Desconhecido] | Alternar direcção do ponto / opções de ponto e observar a/b por registo. |
| P-3 | `.mft` `[196]=4000.0f`, `[197]=800.0f`, `[200]=300.0f`, `[202]=500`, `[203]=4.0f` | [Desconhecido] | Variar área de bordado / velocidade / nº de cores no `.mft` e re-ler. |
| P-4 | `.mft` flags por índice (F-5) | [Desconhecido] (correlações em §3.5) | Ligar/desligar fita, sequin, agulhas, dispositivo de toalha (CX9) e re-ler os índices 224–266. |
| P-5 | Prefixo `.mft` 0x00980405 | [Desconhecido] | Comparar `.mft` gerados por versões diferentes / outras máquinas. |
| P-6 | `.mft` U+00AB (sentinela vs resíduo) | [Desconhecido] | Re-gravar 001.mft com texto de registo C mais comprido e ver se 0x00AB persiste. |
| P-7 | `.mot` campo C (001–004) e campo n | [Desconhecido] | Abrir os motifs 001–004 no emCADPro e inspeccionar as secções extra / contagens. |
| P-8 | `.mot` head interno (40/56/400/2) e flag do gap (byte 628) | [Desconhecido] | Variar espaçamento/comprimento do motif e observar o head; comparar gaps após secção 0 vs seguintes. |
| P-9 | 25 comandos sem tooltip (33074, 35438–35439, 35442, 35445–35447, 35453–35456, 34980–34986, 34990–34996) | [Desconhecido] | C-1 da REA-10: clicar em cada botão da toolbar em Windows licenciado e registar a acção. Confirmar também que os 10 com tooltip (§4.1) correspondem aos botões esperados. |
| P-10 | Tiras 469/471 ↔ 354/369 | [Inferência] (ordenação) | Seleccionar um objecto Coil e um Island Coil e ver qual tira (469 ou 471) aparece em cada caso. |
| P-11 | Tira 483 ↔ 241 | [Inferência] | Abrir o diálogo de aplique (AutoApplique) e ver se a tira 483 aparece. |
| P-12 | Diálogo 189 (painel 187×362, OK/Cancel no topo) | [Desconhecido] | Encontrar a janela que aloja este painel. |
| P-13 | Diálogo 306 (tira 436×23 sem rótulos) | [Desconhecido] | Percorrer importação (DST/DSB, imagem, Auto Trace) e lettering; ver quando aparece. |
| P-14 | Diálogo 30734 (template MFC vazio) | [Desconhecido] | Accionar os diálogos-padrão MFC (New, Print, Print Preview, Insert Object, Customize Toolbar); identificar o template vazio 183×70. |
| P-15 | Páginas 400/456/457 (só Type) — qual é Manual/None | [Desconhecido] | Seleccionar o tipo None/Manual e ver qual das três páginas aparece. |
| P-16 | 350=Zigzag / 351=E-Stitch (confirmação) | [Inferência forte] | Alternar o Type entre Zigzag e E-Stitch e confirmar que a página muda de 350 para 351. |
| P-17 | 371=Perpendicular | [Inferência] | Criar um ponto Perpendicular e confirmar que a página 371 aparece (Length+Spacing+Angle 90°). |
| P-18 | Tira 685 ↔ 352 | [Inferência fraca] | Encontrar o host que mostra a tira 685 (só no exe) e confirmar que é a tira de Contour. |
| P-19 | 478/2616/762 ↔ 2614 (Sequin) | [Inferência] | Abrir o diálogo Sequin e confirmar que as tiras correspondem. |
| P-20 | 466 ↔ 2617 / 476 ↔ 358 | [Observado]/[Inferência forte] | Confirmar em uso: Motif Fill (2617) mostra a tira 466; Motif Run (358) mostra a tira 476. |

## Fontes desta ronda (ficheiros gerados)

- `rea11/rea11_pass1.json`, `rea11_pass1b.json` — `.mot` (hash/biblioteca, i32[23], bbox, head, gaps).
- `rea11/rea11_pass2.json`, `rea11_pass2b.json`, `rea11_pass2c.json`, `rea11_pass2d.json` — `.pat` (censo, floats, fecho, hipóteses de cantos).
- `rea11/rea11_pass3.json` — `.mft` (índices variáveis, zona numérica, flags).
- `rea11/rea11_pass4.json`, `rea11_pass4b.json`, `rea11_pass4c.json`, `rea11_pass4d.json`, `rea11_pass4e.json`, `rea11_pass4f.json`, `rea11_pass4g.json` — varredura dos 35 (u16/u32, directório de recursos, censo de IDs).
- `rea11/rea11_pass5a.json` — dump integral RT_STRING dos dois ficheiros + procura de nomes de tipos.
- `rea11/rea11_pass5b.json` — casamento tira↔página por IDs de controlo.
- `rea11/rea11_pass5c.json` — secções `Property` do TPL.
- Scripts: `scripts/rea11_pass1.py`, `rea11_pass1b.py`, `rea11_pass2.py`,
  `rea11_pass2b.py`, `rea11_pass2c.py`, `rea11_pass2d.py`, `rea11_pass3.py`,
  `rea11_pass4.py`, `rea11_pass4b.py`, `rea11_pass4c.py`, `rea11_pass4d.py`,
  `rea11_pass4e.py`, `rea11_pass4f.py`, `rea11_pass4g.py`, `rea11_pass5a.py`,
  `rea11_pass5b.py`, `rea11_pass5c.py`.
