# REA-03 — Manuais, templates e inventário completo do emCADPro 2.10.0.7070

**Data:** 01/01/2027 · **Estado:** rascunho, não enviado ao Drive nem ao GitHub ·
**Base:** REA de 21/12/2026 e REA-02 de 01/01/2027 (`~/workspace/emcadpro-rea/REA-02-continuacao-estatica.md`) ·
**Escopo:** apenas análise estática dos ficheiros já extraídos do instalador. Nenhum binário foi executado, nenhum driver/certificado/registo foi instalado, nada do licenciamento HASP/Sentinel foi tocado, analisado para execução ou neutralizado. Os ficheiros `2-Key.exe`, `dongleext.exe` e `1 Test Mode Enable UAC Disable.exe` não foram executados nem analisados para execução.

**Como citar páginas:** o manual impresso numera as páginas a partir da introdução; o PDF tem +6 páginas (capa, índice). Neste documento cito sempre **página do manual (página do PDF)**, ex. "manual p.36 (PDF p.42)".

## 1. Manuais — extração

### 1.1 Resultado por ficheiro

| Ficheiro | Bytes | SHA-256 | `pdfinfo` / páginas | `pdftotext -layout` | PyMuPDF 2.3 |
|---|---|---|---|---|---|
| `emCAD_User_Manual.pdf` | 2.889.127 | `4ef5902a052063272f13710c12de133d0f67d93caa23f65b801dc4a4eb08d498` | rc 0, **139 págs**, A4, PDF 1.5, não cifrado | rc 0, 174.035 car., 4.196 linhas | 139 págs, 149.169 car., sem erro |
| `emCAD_User_Manual_For_Single_Head_Machine.pdf` | 3.017.406 | `79625b64f675a31c73bcc1a6db3316d83053765a1ea0148a137f1625d9d30d3e` | **rc 1** | **rc 1, 0 car.** | **FileDataError: Failed to open file … as type pdf.** |
| `emCAD用户手册.pdf` | 4.014.293 | `2b1aafe9ee377c762e34e3e62a06081ff61c6c0efae824dc4c56513899bc7435` | rc 0, **152 págs**, A4, PDF 1.5, não cifrado | rc 0, 147.078 bytes, 4.214 linhas | 152 págs, 137.549 car., sem erro |
| `emCAD单头机用户手册.pdf` | 5.386.136 | `3b61cb5d104459a2830e408033899cdf8f0ea231ca4e8f690884112d78bc1358` | **rc 1** | **rc 1, 0 car.** | **FileDataError: Failed to open file … as type pdf.** |

Erro exato nos dois manuais de cabeça única (EN e ZH), em `pdfinfo` e em `pdftotext`:

```
Syntax Error: Couldn't find the 'Adobe.PubSec' security handler
```

Isto confirma e alarga a limitação herdada do REA anterior: não é só o manual EN de cabeça única — **o manual ZH de cabeça única falha exatamente da mesma forma**. Os dois ficheiros usam o gestor de segurança Adobe.PubSec (criptografia/DRM de PDF da Adobe), que nem o poppler nem o PyMuPDF 2.3 conseguem abrir. Não foi tentada nenhuma remoção da proteção: os dois manuais ficam por ler nesta sessão. Conteúdo legível dos manuais de cabeça única: zero.

Metadados dos dois manuais legíveis (iguais em estrutura): título `PDS用户手册`, autor `hanliangyu`, criador/produtor `Microsoft® Office Word 2007`, criação 14/08/2015 (EN) e 06/09/2015 (ZH), PDF 1.5, Tagged: yes, sem JavaScript, sem formulários.

### 1.2 Aviso de versão — ler antes de confiar no manual

O manual incluído no instalador 2.10.0.7070 é o **emCAD User's Manual, Version V03, de 2015**. O instalador é de 2023 (ficheiros de 19/07/2023). Ou seja, o manual tem ~8 anos a menos que o software instalado. Tudo o que a secção 2 transcreve é o que o manual **de 2015** diz; a interface 2.10.0.7070 pode ter mudado nomes, ícones ou posições. Nenhum passo abaixo foi validado na interface real — isso continua a exigir validação dinâmica em Windows licenciado (§7).

## 2. O que o manual diz — com citações

### 2.1 Dois conceitos diferentes: input method vs stitching method

Manual p.7 (PDF p.13), §1.1.6–1.1.7:

> "The tools for the input method of the embroidery object. The input method is the method for creating the particular stitch, like the satin input method that needs user to point the two borders of the retrieval stitches (like satin stitch), while the linear stitch only needs user to point one border."
>
> "The stitching method, comparing to the input method, is used to create the stitch with different direction, interval and division effect on the basis of the outline created from the input method."

E na introdução, manual p.1 (PDF p.7):

> "By using the technology in the field of graphic processing, the system can automatically create the needed stitch data according to the input figure and the selected stitching method".

**Isto responde à pergunta "o preenchimento é automático?":** sim, no sentido do manual — os pontos são gerados automaticamente a partir da figura de entrada + método de ponto escolhido. Não há um passo manual de "desenhar ponto a ponto" no preenchimento; o trabalho do utilizador é o contorno + a escolha do método.

A interface, manual p.5 (PDF p.11), §1.1, tem 4 áreas: 1. Main Tool Bar; 2. Tools for Editing and Generating Object (inclui o input method, stitch trace, object edition); 3. Design Area; 4. Parking Tools Bar (object list). As ferramentas de input do objeto de bordado ficam na área 2.

### 2.2 Input A, B e C — o que são, segundo o manual

Introdução, manual p.1 (PDF p.7):

> "In the field of the input method, it integrates the classic equal width satin (Input Method C), changeable width satin (Input Method A), radial satin (Input Method B), linear stitch, complex filling and character embroidery."

Capítulo 5, "Basic Input" — "The input method for the common objects like satin, complex filling and Run" (manual p.33, PDF p.39):

| Método | Nome no manual | Secção | Ideia |
|---|---|---|---|
| Input Method C | Equal Width Column / Equal Width Satin (Input Method Parallel) | §5.1, manual p.33 (PDF p.39) | Linha base é uma curva única, largura igual do início ao fim. Após Enter no fim da curva, pede-se a largura (segmento entre as duas setas). |
| Input Method A | Changeable Width Satin (Input Method Symmetry) | §5.2, manual p.34 (PDF p.40) | Dois contornos básicos, pontos de controlo em pares e em cores diferentes (azul e vermelho); introduz-se alternadamente. |
| Input Method B | Radial Satin | §5.3, manual p.35 (PDF p.41) | Satin de largura variável especial; julga automaticamente a direção do ponto entre os dois contornos, efeito em radiação. Introduzem-se os contornos um a um. |

§5.1, manual p.33 (PDF p.39), sobre o modo multi-passo, válido para todos os métodos de input de ponto:

> "Because the stitch object contains many elements, user needs to input other information such as column width, start/end point, stitch direction and so on, besides the outline. Therefore, after user presses Enter to finish the curve input, the system will ask user to input the next element instead of generating the object. At this moment, user can press Enter to use the default values."

### 2.3 Complex filling — a secção que responde à estrela

§5.4, manual p.36 (PDF p.42), transcrito na íntegra (o manual não tem um botão "Compound Fill" — ver §3):

> "The complex filling is the special input method for inputting the closed area of filling. It also contains many input steps. The complex filling supports the input operation of several outlines, but the filling area is determined by the first outline, the next inputted outlines can be removed on the basis of the first outline. Besides the outline, user also needs input the start point, end point and the stitch direction. After inputting the basic outline, user can press Enter to skip the input steps left, and then the system will initialize the object according to the default settings."

> "Input outline: After pressing Enter to finish the input of the first outline, user can press Enter to start the input operation of start/end point, or click the mouse to start the input of the second outline."

> "Input the start point of object, which is displayed as the diamond figure." (manual p.36, PDF p.42)
>
> "Input the end point of object, which is displayed as the cross figure." (manual p.37, PDF p.43)
>
> "Input the stitch direction. It is represented by the segment between the arrows." (manual p.37, PDF p.43)
>
> "Final Effect: Several stitching method can be used in complex filling. For the usage of stitching method, please refer to the following chapter." (manual p.37, PDF p.43)

Furo / área em branco — §2.4.3, manual p.17 (PDF p.23):

> "The input method of complex filling supports the continuous input of several close curves, among which the first one is the main outline, others are the assistant outlines. The assistant outlines repel the main outline."
>
> "The complex filling can be used to draw the outline containing the blank area."

Ou seja, o "furo" não é uma ferramenta separada: desenham-se várias curvas fechadas seguidas; a primeira é o contorno principal e as seguintes são contornos assistentes que "repelem" (subtraem) o principal.

Desenho do contorno — §2.4, manual p.15 (PDF p.21): o desenho é por curva de ajuste Bézier; **botão esquerdo = ponto linear, botão direito = ponto curvo**; dois pontos lineares ligam-se por reta, dois curvos por curva suave. Backspace apaga o ponto anterior, Esc cancela a entrada. O exemplo dado nesta secção é precisamente o complex filling.

Operação geral — §1.3, manual p.8 (PDF p.14): as operações dividem-se em ordens de menu e ordens de ícone; o botão esquerdo é o input principal; o direito também pode ser usado "in some occasional circumstances, like inputting different filling method at star input method". Para métodos com vários passos, como o complex filling, **Enter salta passos** (manual p.9, PDF p.15). Ctrl ao mesmo tempo restringe as linhas a incrementos de 15°.

### 2.4 Que ponto usar no preenchimento — Tatami vs Satin

§2.3.3, manual p.14 (PDF p.20), regra de seleção por largura:

> "The three most commonly used stitching methods are Run, Satin and Tatami… Generally, user can use the size of the pattern to select the stitching method. The largest stitch length for the embroidery machine running in the high speed is usually at 8mm, while for tatami stitch, the stitch length is at 4mm as default. The satin stitch below 2mm is quite difficult and easy to have the thread broken, so it is not recommended except for the special requirements. According to the conditions at above, for the width above 4mm, the Tatami stitch can be selected; for the width between 2mm-8mm, the satin stitch can be used; for the width below 2mm, the Run is recommended."

§6.1 Satin, manual p.49 (PDF p.55): "It is applicable for the satin input (three kinds of satin) and complex filling." Stitch Spacing por omissão 0.4 mm; Satin Count repete o ponto para efeito de fio grosso.

§6.3 Tatami, manual p.52 (PDF p.58): "The name 'Tatami' comes from the effect of its stitches look like the knitting effect on tatami. It is caused by the stitches generated by the alternative stitch point. The tatami stitches are usually used for filling the stitches."

§9.5 Underlay, manual p.91 (PDF p.97): "Tatami is suitable for the objects with large width and filling stitches at large area." Para complex filling, o utilizador pode selecionar três métodos de underlay em vez dos dois métodos run.

§10.1.5, manual p.105 (PDF p.111): "The outline of the tatami object is the close curve, which only have one stitch angle line. Except that, other operation for reshaping is same as that of the satin object." (O manual refere aqui o objeto de complex filling.)

Valores por omissão no template (§4.3) confirmam o manual: Satin `Stitch_Spacing 0.4`, `Length 7.0`; Tatami `stitch_length 400` (= 4,00 mm), `space 40` (= 0,40 mm), `angle 90`.

### 2.5 "Star" — o que o manual realmente diz sobre estrela

Isto é o ponto que mais importa corrigir. **"Star" no manual não é uma forma de estrela de 5 pontas.** É o §5.9, "Circle and Ring", manual p.45 (PDF p.51–52):

> "Circle: the input method is same as the circle input in graph object. After the circle input method is selected, there are two kinds of the stitch for the inputted object: the one is to fill the radial stitch with the circle centre as the radial center; the other is to fill the satin stitch in the in direction of the first input axis. The selection of these two stitch types is determined by the mouse keys used at inputting the first axis."
>
> "Left Key: satin stitch" / "Right key: radial stitch" (manual p.46, PDF p.52)

O manual chinês diz o mesmo com o termo explícito, manual p.42 (PDF p.48): "另一种是以圆心进行辐射状的星形填针" — "a outra é o preenchimento em forma de estrela radial a partir do centro do círculo"; "输入第一轴时以鼠标左键输入，是圆形填针；如果是鼠标右键输入，是星形填针" — botão esquerdo no primeiro eixo = preenchimento circular em cetim; botão direito = preenchimento radial em estrela.

Portanto: **o "star fill" do manual é o ponto radial de um círculo** (os pontos irradiam do centro como uma estrela), escolhido clicando o primeiro eixo com o **botão direito** no método de input Circle. Não é o preenchimento de um desenho em forma de estrela. Para um desenho em forma de estrela (contorno fechado de 5 pontas), o método do manual é o **Complex filling (§5.4)**, não o Circle.

### 2.6 Atalhos — Apêndice 1, Hotkey List (manual pp.131–133, PDF pp.137–139)

Os atalhos que respondem à pergunta original "há um atalho para preencher?":

| Operação | Atalho | Nota |
|---|---|---|
| Apply Satin stitch | **Shift + I** | Aplica o método Satin ao objeto |
| Apply Tatami stitch | **Shift + M** | Aplica o método Tatami ao objeto |
| Apply Run stitch | **Shift + N** | Aplica o método Run ao objeto |
| Toggle Auto Underlay on/off | U | |
| Activate Reshape tool | H | |
| Activate Stitch Edit tool | E | |
| Select object tool | O | |
| Show/hide stitches | S | |
| Show/hide outlines | L | |
| Toggle TrueView on/off | T | |
| Slow Redraw (simulação) | Shift + R | Também Main Menu → Check → Slow Redraw |
| Redraw screen | R ou F4 | |
| Zoom in / out | Z ou F9 / Shift + Z ou F10 | |
| Snap cursor at grid on/off | G | "Set whether to let icon catch grid at inputting the object" |

**Não existe na lista nenhum atalho para "Complex filling" nem para "preencher".** O preenchimento faz-se em dois gestos: escolher a ferramenta de input Complex filling na barra de ferramentas de input do objeto (§1.1.6) e desenhar o contorno; depois aplicar o método de ponto ao objeto (Shift+M para Tatami, Shift+I para Satin). Enter serve para terminar/saltar passos do input.

### 2.7 Formatos de saída — §13.1, manual p.126 (PDF p.132)

> "The pattern files of emCAD will be saved in the format of *.DHP (DaHao Pattern). The patterns saved as DHP will contain the entire design information."
>
> "Besides that, the system supports the output of patterns in DST and DSB format. The patterns in these two formats can be inputted to the computerized embroidery machine directly. When user saves the pattern in the machine format, only the stitches in relative coordinates can be inputted. Other design information of the objects, such as outline, input method and properties of stitching method will not be saved."
>
> "The above files can also be inputted to emCAD, where the further designing is available."
>
> "Dahao pattern files as format of *.DHA, can also be saved. It has stitches, color line, needle color. It can be input into Dahao Computer Control System."

Transferência por rede: Main Menu → Machine → Network Transfer (§13.2).

### 2.8 Som do clique — nada no manual

Busca de texto integral no manual EN: `sound` ocorre 1 vez, como advérbio ("soundly handle…", manual p.130, PDF p.136); `beep` 0; `playSound` 0. **O manual não documenta nenhuma definição de som.** A única pista no pacote é o atributo `playSound="1"` em `/Template/Default/Options/SysProperty` nos dois ficheiros .TPL (§4) — presente em Normal e Factory, sem que o manual explique onde se desliga. É uma pista, não um procedimento: mudar esse atributo sem validação dinâmica é especulação.

### 2.9 Manual chinês — confirmação cruzada

O manual ZH (`emCAD用户手册.pdf`, 152 págs) tem a mesma estrutura de capítulos (§5.4 复合填充 no índice, manual p.33; §5.9 no manual p.42; §10.1.5 no PDF p.114). Ocorrências: 填充 (preenchimento) 95, 输入法 (método de input) 80, 复合 (composto/complexo) 20, 榻榻米 (tatami) 23, 星形 (forma de estrela) 3. O texto de §5.4 (PDF pp.39–41) e §5.9 (PDF p.48) corresponde ao EN. Isto confirma que "Compound/Complex filling" traduz o mesmo termo chinês **复合填充**.

## 3. Correção explícita: não existe um botão "Compound Fill"

A orientação dada a 30/12/2026 estava errada na forma, e o manual agora permite corrigir com evidência:

1. **A palavra "Compound" não ocorre nenhuma vez no manual inglês** (0 ocorrências em 139 páginas; "Composite" também 0). O termo do manual é **"Complex filling"** (§5.4). "Compound Filling" é a expressão do marketing do fornecedor (páginas de produto Dahao/ISEW) para o mesmo conceito chinês 复合填充. Procurar um botão com o rótulo "Compound Fill" na interface é procurar uma coisa que o manual não nomeia assim.
2. **O preenchimento não é um botão único, são dois passos separados no manual:** (a) o **input method** Complex filling — ferramenta da barra "Tools for Inputting Embroidery Object" (§1.1.6, §5.4); (b) o **stitching method** aplicado ao objeto — Tatami (Shift+M) ou Satin (Shift+I), Apêndice 1. O ponto é gerado automaticamente a partir do contorno + método escolhido (§2.1).
3. **"Star fill" não é preencher uma estrela.** É o ponto radial do input Circle (§5.9): botão direito no primeiro eixo. Uma estrela desenhada como contorno fechado preenche-se com Complex filling + Tatami/Satin.
4. **Procedimento para uma estrela fechada, apenas segundo o manual (não validado na interface 2.10):** (i) selecionar a ferramenta Complex filling na barra de input do objeto de bordado; (ii) desenhar o contorno fechado da estrela — botão esquerdo para pontos lineares, direito para pontos curvos (§2.4); (iii) Enter para terminar o contorno; Enter outra vez para saltar os passos de start/end/direction e usar os omissos (§5.4); (iv) aplicar Tatami com Shift+M se a largura for superior a 4 mm, ou Satin com Shift+I entre 2–8 mm (§2.3.3); (v) se a estrela tiver um furo/área em branco, continuar a introduzir curvas fechadas assistentes antes de terminar — a primeira é o contorno principal, as seguintes repelem-no (§2.4.3). Cada passo tem a citação acima; a correspondência com os ícones reais da 2.10.0.7070 não foi verificada — os ícones no manual são imagens e o `pdftotext` não extrai o nome deles.

## 4. Diff Normal.TPL vs Factory.TPL — estrutural

Base: REA-02 (§5) já tinha assinalado que os ficheiros diferem a partir do byte 611. O diff estrutural desta sessão confirma e detalha.

- Ambos: XML válido, raiz `Template`, **310 elementos, 81 tipos de caminho**, mesmas contagens por tipo. Primeira diferença de caráter na posição 304 do texto descodificado (UTF-16), correspondente ao byte ~611.
- **As 12 diferenças são todas em `/Template/Default`. A cópia `/Template/Styles/Style` é idêntica entre os dois ficheiros** (nenhuma diferença posicional fora de Default).
- Diferença interna a cada ficheiro (não entre ficheiros): dentro do mesmo .TPL, o ramo `Styles/Style` **não tem** `BackStitch`, `MultiSewing`, nem `Effect/SequinTextureApplied` e `Effect/Wave`, que existem em `Default`. Ou seja, o Style é um subconjunto do Default.

### 4.1 As 12 diferenças, elemento a elemento

| # | Elemento (`/Template/Default/...`) | Normal.TPL | Factory.TPL | Leitura (só do diff) |
|---|---|---|---|---|
| 1 | `Options/OptionsAutoScroll` — `AutoScrollResponse` | 6 | 3 | Resposta do auto-scroll mais rápida na Factory (valor mais baixo). |
| 2 | `Options/SysProperty` | Tem `RMouseCopy=1`, `ShapeClosedProc=1`, `reserveSequinModify=1`; `autoSaveInterval=0`, `corssCursor=0`, `pasteHorizontal/Vertical=10.0` | Sem esses 3 atributos; `autoSaveInterval=1`, `corssCursor=1`, `pasteHorizontal/Vertical=7.0` | Factory liga auto-save por intervalo e cursor em cruz, e cola com espaçamento 7 em vez de 10. `playSound=1` nos dois. |
| 3 | `Property/Satin` — `Auto_Split`, `Both_Side` | `Auto_Split=1`, `Both_Side=1` | `Auto_Split=0`, sem `Both_Side` | Factory desliga a divisão automática do cetim e o atributo de dois lados. |
| 4 | `Property/MotifSatin` | `reserve_first=1`, `reserve_last=1`, `sharp=1` | Acrescenta `extent_x=2000`, `extent_y=1598`, `pgroup=a`, `pname=001`, `space=2000`; `sharp=0` | Factory traz um motivo concreto pré-selecionado (grupo `a`, motivo `001`, 2000×1598) e desliga `sharp`. |
| 5 | `Property/OutlineRun` — `Min_Length`, `Run_Length` | 220 / 300 | 80 / 250 | Corridas de contorno mais curtas na Factory. |
| 6 | `Property/OutlineSequinRun` | Tem `RepeatStitch=0`, `ReserveOrign=0` | Sem esses 2 atributos | Dois parâmetros de lantejoula em falta na Factory. |
| 7 | `Property/OutlineSequinDrop` | Tem `Dither=0`, `OffsetZhuzi=0` | Tem `StitchCountDrop=0`, `reverse_origin=0` em vez deles | Parâmetros de queda de lantejoula diferentes (não equivalentes). |
| 8 | `Property/SequinSetting/Motors/Motor` (1.º) | `color=16711680` (vermelho), `size=500`, `size_hole=150` | `color=3404031`, `size=300`, `size_hole=110` | Motor de lantejoula mais pequeno e de outra cor na Factory. |
| 9 | `Property/Connector/After` — `TieOffAlwaysLastObject` | 1 | 0 | Remate final nem sempre no último objeto na Factory. |
| 10 | `Property/Complex` | `Angle=0`, `Offset=0`, `OverlapLine=0` | Sem `Offset` | O Complex (filling) perde o atributo Offset na Factory. |
| 11 | `Property/Drawing` | `fill_style=0`, `line_color=8388863`, `line_width=0` | `fill_style=-842150451`, `line_color=0`, `line_width=-842150451` | Ver nota abaixo. |
| 12 | `Effect/Shortening` — `Shortening` | 0 | 1 | Encurtamento ligado na Factory; restantes 18 percentagens iguais. |

Nota sobre a diferença 11: `-842150451` é `0xCDCDCDCD` em complemento para dois — o marcador de memória não inicializada do heap de debug do MSVC. Isto é uma **inferência** a partir do valor, não uma prova: sugere que o `Factory.TPL` foi gravado a partir de valores por omissão não inicializados nesse elemento, enquanto o `Normal.TPL` traz valores explícitos. Não se pode concluir mais do que isto a partir do ficheiro.

Interpretação global, limitada ao diff: os dois ficheiros têm a mesma estrutura e os mesmos 310 elementos; o Factory é uma variante de valores por omissão — mais virada para lantejoulas (motivo pré-selecionado, motor mais pequeno), com auto-save ligado e corridas mais curtas — e não um template diferente. Nenhuma diferença muda a estrutura de input methods ou de stitch methods.

### 4.2 Valores por omissão úteis (Normal.TPL, `/Template/Default/Property/`)

- `Satin`: `Stitch_Spacing 0.4`, `Length 7.0`, `Min_Stitch 0.4`, `Satin_Count 1`, `Auto_Split 1`, `Adjust 100`, `Both_Side 1`.
- `Tatami`: `stitch_length 400`, `space 40`, `stitch_min 40`, `angle 90`, `offset_a/b 0.25`, `sequence0 48`, `sequence1 49`, `size_sequence 2`.
- `InputC`: `width 300`, `percent 0.5`, `turning 0.5`, `align 0`.
- `Complex`: `Angle 0`, `Offset 0`, `OverlapLine 0`.
- `ZigZag`: `Stitch_Space 100`. `Contour`: `space 40`, `length 360`, `offset 25`.
- Observação: o template tem elemento `Property/InputC`, mas **não há elementos `InputA` nem `InputB`** — a distinção A/B vive nos métodos de input de cetim (§2.2), não como secções próprias do template.

## 5. Inventário completo dos auxiliares — 82 ficheiros

Total inventariado nesta sessão: **82 ficheiros** (7+7+3+16+20+29), cada um com tamanho, SHA-256, entropia de Shannon e primeiros 32 bytes. A tabela completa está no Anexo A. Resumo por diretório:

| Diretório | Ficheiros | Tamanhos (bytes) | Entropia | Prefixo comum (primeiros bytes) |
|---|---|---|---|---|
| `Font/` (.dhf) | 7 | 25.576–100.152 | 6,12–6,73 | `44 00 46 00` = "D.F." em UTF-16LE, seguido do nome da fonte em UTF-16LE (`Arial`, `Batang`, e nomes em chinês) |
| `MFT/` (.mft) | 7 | **1.344 em todos** | 0,74–1,19 | `64 00 00 00 a0 00 00 00 c8 00 00 00` = inteiros little-endian 100, 160, 200; resto quase todo zeros |
| `border/` (.bdr) | 3 | 612, 484, 612 | 3,14–3,32 | `2e 42 44 52` = ASCII ".BDR" |
| `motif/a/` (.mot) | 16 | 2.896–14.864 | 1,65–1,93 | `2e 44 48 50` = ASCII ".DHP" |
| `pattern/` (.pat) | 20 | 356–1.212 | 2,85–3,99 | `2e 44 48 50` = ASCII ".DHP" |
| `sequin/` (.seq) | 29 | 324–516 | 1,79–2,99 | `2e 53 45 51` = ASCII ".SEQ" |

Padrões registados (observação, não identificação de formato):

- **`.mot` e `.pat` partilham o prefixo ASCII ".DHP"** — o mesmo que a extensão do formato de projeto DaHao Pattern (§2.7). Não prova que sejam ficheiros DHP, mas o prefixo é consistente com dados de padrão embutidos. Após o prefixo, `.mot` traz `2a/2b/2c… 09 01 00 18 08 dc 07` e `.pat` traz um byte de sequência crescente (`ef`, `6f`, `96`, `84`…) seguido de `d1/d2/d3/d4/d5… 00 00 0c 06 dc 07`.
- **`.seq` tem tamanhos em degraus de 64:** só 324, 388, 452 e 516 bytes (4 + 64×5, 6, 7, 8). 12 ficheiros têm 452 bytes, 10 têm 388, 4 têm 324, 3 têm 516.
- **`.pat` repete tamanhos:** 516 (6×), 540 (4×), 388 (10×), 452 (12× — contando `.seq` e `.pat` juntos, os valores repetem-se entre tipos), 1052 (3×).
- **`.mft` é o tipo mais "vazio":** 7 ficheiros com exatamente 1.344 bytes e entropia < 1,2 — estrutura esparsa, quase só zeros fora do cabeçalho.
- **`.dhf` é o tipo mais denso:** entropia 6,1–6,7, o único acima de 6; os nomes das fontes legíveis no prefixo UTF-16LE são Arial, Batang, Caiyun, Hupo, Lishu, Xingkai, Xinwei.
- **`.bdr`:** Circle e Rectangle têm ambos 612 bytes; Heart tem 484. Os três partilham o segundo grupo de bytes `1a 0a dc 07` após o prefixo.
- Comparação com a amostra do REA-02: os 8 ficheiros-amostra conferem (Arial.dhf 51.360, 001.mft 1.344, Circle.bdr 612, 001.mot 14.864, 01.pat 516, 01.seq 324) — nenhum hash divergiu. Os restantes 74 ficheiros são inventariados aqui pela primeira vez.

**Nenhum destes formatos foi identificado além do prefixo, tamanho, hash e entropia.** Não há no pacote nenhuma especificação destes formatos, e o manual não os documenta.

## 6. `lng/chinese.xml` — o mesmo defeito do `english.xml`

Validação com parser XML estrito (descodificação UTF-16LE com BOM, igual ao REA-02):

| Ficheiro | Bytes | SHA-256 | Válido? | Erro |
|---|---|---|---|---|
| `lng/english.xml` | 37.736 | `8d083b7699d6a5aea113fe30d02448ed74842054e6f152ef5d207ff309b99cce` | Não | `not well-formed (invalid token): line 164, column 274` |
| `lng/chinese.xml` | 27.008 | `5af319d4b7289c317e5694e499a7ba062bf2d2098d7250becd3673d52d07fcfe` | Não | `not well-formed (invalid token): line 164, column 112` |

**É o mesmo defeito nos dois ficheiros, na mesma linha 164, no mesmo elemento `IDS_RESTORE_EXPLANATION`.** A coluna difere (274 vs 112) só porque o texto chinês antes do defeito é mais curto. Linha 164 do `chinese.xml`:

```
<IDS_RESTORE_EXPLANATION>你将恢复以前版本的%s。如果当前升级含有问题，或者开发者要求你这样做，你才可以恢复以前的版本。\n\n你不能中止或撤消这个恢复过程。 %s将恢复到以前的版本%s。</<input type="password" ><input type="password" >IDS_RESTORE_EXPLANATION>
```

O fecho da etiqueta está corrompido da mesma forma que no inglês (REA-02 §5.1): `</<input type="password" ><input type="password" >IDS_RESTORE_EXPLANATION>` em vez de `</IDS_RESTORE_EXPLANATION>`. A causa é do conteúdo, não da codificação — ambos têm BOM UTF-16LE, 185 linhas, e descodificam corretamente. Nenhum reparo foi feito em nenhum dos dois ficheiros.

## 7. O que continua por identificar / só se resolve com validação dinâmica

- **Ícones da barra de input na 2.10.0.7070:** o manual descreve as ferramentas (§1.1.6) mas os ícones são imagens; o texto extraído não traz os nomes dos ícones. A correspondência entre a ferramenta "Complex filling" do manual V03 e o ícone real na 2.10 não foi verificada.
- **Formatos auxiliares:** `.dhf`, `.mft`, `.bdr`, `.mot`, `.pat`, `.seq` continuam sem identificação de formato; só existem prefixos, tamanhos, hashes e entropias (82 ficheiros). O prefixo ".DHP" em `.mot`/`.pat` é uma pista, não uma identificação.
- **Classe A/B das paletas, rótulos de coluna e reação do programa às 6 exceções .tch** — em aberto desde o REA anterior.
- **Som do clique:** sem procedimento no manual; só o atributo `playSound=1` nos .TPL.
- **Manuais de cabeça única (EN e ZH):** por ler — proteção Adobe.PubSec, sem tentativa de remoção.
- **Fluxos:** nenhum fluxo (preenchimento de estrela, furo, Tatami/Satin, exportação DHP/DST/DHA) foi observado em execução. O procedimento do §3 é o do manual, não uma execução.
- **Imports reais e ligações funcionais** — em aberto desde o REA-02 (§7).

## 8. Próximo passo — P0/P1 (precisa de Windows licenciado e isolado)

| Prioridade | Tarefa | Critério de aceite |
|---|---|---|
| P0 | Confirmar na interface 2.10.0.7070 a ferramenta Complex filling e os atalhos Shift+M / Shift+I, com captura da barra de input | Nome/posição do ícone registados; atalhos confirmados ou refutados |
| P0 | Amostras DHP/DHA criadas com licença autorizada + inventário DST/DSB | Hashes e casos de teste sintéticos; nenhum dado de licença capturado |
| P1 | Validar o procedimento da estrela (§3) em execução: contorno fechado, Enter para omissos, Tatami, furo por contorno assistente | Passos confirmados ou corrigidos; efeitos registados |
| P1 | Confirmar as ligações funcionais por observação dinâmica | Arestas `emCADPro.exe → ImageProcessLib.dll / English.dll / zlib1.dll / updater.exe` confirmadas ou refutadas |
| P2 | Ler os manuais de cabeça única num leitor com suporte a Adobe.PubSec | Texto extraído ou motivo documentado |
| P2 | Revisão independente das hipóteses de ligação e formatos | Separação de observações, inferências e desconhecidos |

**Bloqueio explícito:** P0/P1 não avançam sem um ambiente Windows com licença legítima do emCADPro (a pergunta foi feita ao utilizador em 01/01 e continua sem resposta). Sem isso, o REA fica no estado estático documentado aqui.

## 9. Ficheiros desta continuação (locais, não enviados)

- `~/workspace/emcadpro-rea/REA-03-manuais-e-templates.md` — este documento
- `~/workspace/emcadpro-rea/rea03/pdf_report.json` — extração dos 4 PDFs (ferramentas, rc, erros exatos, hashes)
- `~/workspace/emcadpro-rea/rea03/emCAD_User_Manual.pdftotext.txt` (174.035 car.) e `emCAD_User_Manual.pymupdf.txt` — texto extraído do manual EN
- `~/workspace/emcadpro-rea/rea03/emCAD用户手册.pdftotext.txt` e `.pymupdf.txt` — texto extraído do manual ZH
- `~/workspace/emcadpro-rea/rea03/manual_keyword_hits.json` — 788 ocorrências pesquisadas no manual EN
- `~/workspace/emcadpro-rea/rea03/manual_key_pages.txt`, `manual_key_pages2.txt` — páginas-chave transcritas
- `~/workspace/emcadpro-rea/rea03/tpl_diff.json` — diff estrutural Normal vs Factory (12 diferenças)
- `~/workspace/emcadpro-rea/rea03/aux_inventory.json` — inventário completo dos 82 auxiliares
- `~/workspace/emcadpro-rea/rea03/aux_patterns.json` — padrões de tamanhos/prefixos
- `~/workspace/emcadpro-rea/rea03/lng_check.json` — validação XML dos dois `lng/*.xml`
- `~/workspace/emcadpro-rea/scripts/rea03_extract.py` — script desta sessão (extração + diff + inventário + validação XML)

## Anexo A — Inventário completo dos auxiliares (82 ficheiros)

Colunas: ficheiro | bytes | SHA-256 | entropia de Shannon | primeiros 32 bytes (hex).

| Ficheiro | Bytes | SHA-256 | Entropia | Primeiros 32 bytes (hex) |
|---|---|---|---|---|
| `Font/Arial.dhf` | 51360 | `afac319cdf384fe474bb754578ecb8abf8c8e7c8dc29631162afb09fb59f08c9` | 6.29 | `4400460041007200690061006c00000000000000000000000000000000000000` |
| `Font/Batang.dhf` | 100152 | `d71e817dcb06c97bf807ea23e4f9dae3066a35bafe59b313fa1eb0de936b5b52` | 6.508 | `4400460042006100740061006e00670000000000000000000000000000000000` |
| `Font/Caiyun.dhf` | 51308 | `9ebe350b63ce5f64708993f27c3686526c45d1929acce4ca5ad62f98fe27aa75` | 6.732 | `440046004e538765695f914e0000000000000000000000000000000000000000` |
| `Font/Hupo.dhf` | 25576 | `9b688fb35305f831177ad66bc18e6d748291374b06276940c1c554d7c84742dc` | 6.119 | `440046004e5387652574c0730000000000000000000000000000000000000000` |
| `Font/Lishu.dhf` | 46096 | `32bb283170d08e520d048d0e55f61ae3ed54803050ead71f6910acfaf00c18d7` | 6.552 | `440046004e538765b696664e0000000000000000000000000000000000000000` |
| `Font/Xingkai.dhf` | 52528 | `2235d2f9b6a5f6dac5b495c0c7d4f75bbb443b0920f634ae224a84eefbb33216` | 6.729 | `440046004e5387654c8877690000000000000000000000000000000000000000` |
| `Font/Xinwei.dhf` | 36384 | `b9b6c3b85fde1c14b9aa55fb538c6490c4707b8a708489f08344bbb0a1eca5ce` | 6.464 | `440046004e538765b0654f9b0000000000000000000000000000000000000000` |
| `MFT/001.mft` | 1344 | `30f36c66e41719687e71f03e59e205d4cf9fd3284b2c7769a6e8a1b160bc9cf9` | 0.741 | `64000000a0000000c8000000a4000000c80000006c010000c800000034020000` |
| `MFT/002.mft` | 1344 | `c79b1b379afb54b9ca5132ad2c1a79e8e42faeca87f4179619eb3a52dbb85e76` | 0.772 | `64000000a0000000c8000000a4000000c80000006c010000c800000034020000` |
| `MFT/003.mft` | 1344 | `7d1435b5babd999e8c2767684d29d9e14218b19234c813253f7487eb676fd89f` | 0.818 | `64000000a0000000c8000000a4000000c80000006c010000c800000034020000` |
| `MFT/004.mft` | 1344 | `a5922162595aca3cd6de064f9bfb905fce1660f02db80014fa7134fc2f0086a4` | 0.828 | `64000000a0000000c8000000a4000000c80000006c010000c800000034020000` |
| `MFT/005.mft` | 1344 | `abff1125e03d711a05f377424ea2dfb4274da798734809b6caa9f6bbfccd157e` | 1.056 | `64000000a0000000c8000000a4000000c80000006c010000c800000034020000` |
| `MFT/006.mft` | 1344 | `4e509ab60376c45a106978ef74440c07fa7f083ffe868f4fb8129b7ef1f5f308` | 0.931 | `64000000a0000000c8000000a4000000c80000006c010000c800000034020000` |
| `MFT/007.mft` | 1344 | `678e7e39c8ea3f8ff0af32775fc08f0af76055ec08175846d4e920c615590b12` | 1.19 | `64000000a0000000c8000000a4000000c80000006c010000c800000034020000` |
| `border/Circle.bdr` | 612 | `f4b2f0ea2c1c1b6b8a18e56477f85b6defccc25c529a94d915e3be689f2138cc` | 3.324 | `2e42445204d400001a0adc07c401000001014d4520080000d28f73fca0000000` |
| `border/Heart.bdr` | 484 | `b8abf8ecb96bc5aff3600463ddea765efb895c4808a4701d843cb5affa062800` | 3.145 | `2e42445210d400001a0adc074401000001014d452008000040b1e470a0000000` |
| `border/Rectangle.bdr` | 612 | `18a5a4307dedacd6cf674122841077274a4075bf0f996fd063612967e2ea1f51` | 3.138 | `2e424452f6d300001a0adc07c401000001014d45200800003c35d84ca0000000` |
| `motif/a/001.mot` | 14864 | `9ffa8b09eec497d7c2f2f91c3803f15c8c643408461778a6d40730b828beed7a` | 1.931 | `2e4448502a0901001808dc077039000001014d451f0700008a3a2d01a0000000` |
| `motif/a/002.mot` | 14480 | `832af39f1b9e0ff15de04e8493a6dc04e635c06d3ac3c8e10870eac630e8fd00` | 1.85 | `2e4448502a0901001808dc07f037000001014d451f07000029e72b01a0000000` |
| `motif/a/003.mot` | 14544 | `6d14f6893f1dc4badef524d5ef630ffc350d8748b99b86be63b31d2b8593acb2` | 1.844 | `2e4448502b0901001808dc073038000001014d451f0700003652d6fea0000000` |
| `motif/a/004.mot` | 14576 | `c5843c05fe926e9c2d869776da2efb9ec9814508a1146a87244a3878f88404c3` | 1.851 | `2e4448502b0901001808dc075038000001014d451f070000d0fa2901a0000000` |
| `motif/a/005.mot` | 3088 | `c13f252d79ad4e6635db19441092f45a0c0ac3a93caf506c7d0d39201860e97a` | 1.923 | `2e4448502c0901001808dc07700b000001014d451f070000487f1b33a0000000` |
| `motif/a/006.mot` | 2896 | `74f4d29e45b9d54101c8de66fa927912f2fe4195b6592ae53b0706f0b4891a85` | 1.723 | `2e4448502c0901001808dc07b00a000001014d451f070000aa501b33a0000000` |
| `motif/a/007.mot` | 2960 | `18e13e6d912966474f2eb5d249a951298d9d96bc64dfefaf59df26b46e057b4b` | 1.818 | `2e4448502d0901001808dc07f00a000001014d451f0700003ed11b33a0000000` |
| `motif/a/008.mot` | 11480 | `c5c528f5e341c2fa7f8f3e398a4da9058495350385a0cbe9f56e158a38df809c` | 1.747 | `2e4448502d0901001808dc07382c000001014d451f07000086f30000a0000000` |
| `motif/a/009.mot` | 5800 | `07643f14c7fd5366b41e4856e8036fa6e0ee6dbf2f73b834bd470cbe2cc6da8a` | 1.728 | `2e4448502d0901001808dc070816000001014d451f070000a45bffffa0000000` |
| `motif/a/010.mot` | 8608 | `ff941c460ae1956046e7210d2e8dd54ad1fc58df7b41d58d1d21f583d1c59a16` | 1.722 | `2e4448502e0901001808dc070021000001014d451f070000b2751a33a0000000` |
| `motif/a/011.mot` | 8736 | `f7e1d1e3561ab0a74060cbe18fe302fda171b3fc0ca03cfc06b56c8c1dc7eb28` | 1.793 | `2e4448502e0901001808dc078021000001014d451f070000c1b21b33a0000000` |
| `motif/a/012.mot` | 5736 | `2d00d3c6bbf87ff21e05c018756baac11b04a0e4c3d1ad7c0bac4deede0fabc1` | 1.714 | `2e4448502f0901001808dc07c815000001014d451f07000045423332a0000000` |
| `motif/a/013.mot` | 8480 | `f3edde0ece1f5c8549b0d9a2e2bf02f7ef1376af14d774e97cf4754afc9a346d` | 1.651 | `2e4448502f0901001808dc078020000001014d451f0700000af52901a0000000` |
| `motif/a/014.mot` | 8608 | `73d04706be444b37cfd9f16e7c5d2c28acdfa7c338adad20fd1f2c6d801cb9a0` | 1.705 | `2e4448502f0901001808dc070021000001014d451f070000f5772901a0000000` |
| `motif/a/015.mot` | 8800 | `45e292ecf912e0ad00f9fc62eeca3a1f96246e8a6a29fa2a7ffa5931793af45f` | 1.771 | `2e444850300901001808dc07c021000001014d451f07000095072901a0000000` |
| `motif/a/016.mot` | 8736 | `bd70b1c7e887f008bac15ac6af34f6926b51fd6473913e5115fd28310f7e81e4` | 1.758 | `2e444850310901001808dc078021000001014d451f070000d8612901a0000000` |
| `pattern/01.pat` | 516 | `8786ee3bd96f6c960f382dcecd40d9f194481e201eb8a46ac81dfb8f10c0ea48` | 2.947 | `2e444850efd100000c06dc076401000001014d4516050000efed84c0a0000000` |
| `pattern/02.pat` | 540 | `d32ff259f4f5ec554778c4105589eabc296e93fda5b8b272392ccbc2164a27c8` | 3.576 | `2e4448506fd100000c06dc077c01000001014d451605000098357c29a0000000` |
| `pattern/03.pat` | 388 | `a6c5c47898648e3b0dce771edc420207dc4cfd71fef1cc397f54920c40b4e87e` | 3.276 | `2e44485096d100000c06dc07e400000001014d4516050000feb093f1a0000000` |
| `pattern/04.pat` | 420 | `24362c9009884e793811f329cfd135f2e391fd0944397366c98c387bf60b3d28` | 2.852 | `2e44485084d200000c06dc070401000001014d4516050000d00a0f00a0000000` |
| `pattern/05.pat` | 1052 | `e9a5cdc310df9ca3a13a6db3abe691272ca0a9fba32db4e7295ca5ce7d04c78a` | 3.986 | `2e444850e9d400000c06dc077c03000001014d451605000040f20d00a0000000` |
| `pattern/06.pat` | 1212 | `af91376438cac48bed04797546f37a9a34d87d21993ed907231288edc9914b1e` | 3.655 | `2e444850b0d400000c06dc071c04000001014d4516050000f990212da0000000` |
| `pattern/07.pat` | 772 | `81a513ecc3911ae5b9a0aa7d6e225f644ba58f91aafcfb908f4733116e371204` | 2.961 | `2e444850cdd300000c06dc076402000001014d45160500004900204aa0000000` |
| `pattern/08.pat` | 612 | `55b67219b95b3cab51095aec9044d34afd2f4e55aec880065ca9c04a6f73903c` | 3.488 | `2e44485008c900000c06dc07c401000001014d451605000010505143a0000000` |
| `pattern/09.pat` | 732 | `c7976e14682db2e7b2ce9b0cc5d12a0d8013bbc614880b12e93c950433ccc1c5` | 3.472 | `2e44485027c900000c06dc073c02000001014d4516050000055f6540a0000000` |
| `pattern/10.pat` | 972 | `38a5795ed3be27885dc05bb1d2956f2150355ba36471499f5ab37c9e9b6464d0` | 3.639 | `2e444850c4d500000c06dc072c03000001014d4516050000829dce9da0000000` |
| `pattern/11.pat` | 484 | `cbbfb5a3838d2216f6dae54df63fc1e9669b2be7d465d548a84a4f1ec750e0d6` | 2.923 | `2e444850d9c900000c06dc074401000001014d45160500001b134080a0000000` |
| `pattern/12.pat` | 484 | `2daf1db0a58163be82de7a91397fc7f0be1b9a1ad8990bace0e5ea22189fc3ac` | 3.152 | `2e444850ffc900000c06dc074401000001014d4516050000c5725fcfa0000000` |
| `pattern/13.pat` | 796 | `f9aa604396d023b5da4ada83769fa0c39a6c55b533bbc2774d3c2d4fcdfc5074` | 3.645 | `2e44485053ca00000c06dc077c02000001014d4516050000970870ada0000000` |
| `pattern/14.pat` | 1052 | `2f05d1d8174a24d0428a7c8b0a0c449de77343256c3a029032e7348ab3335101` | 3.651 | `2e444850e8ca00000c06dc077c03000001014d4516050000a7e646b0a0000000` |
| `pattern/15.pat` | 356 | `b94788987fa19dfa48d6a31761367b5a1e214179dc09c8506fbf632842ab67d0` | 3.029 | `2e4448507ecb00000c06dc07c400000001014d4516050000844c4cc0a0000000` |
| `pattern/16.pat` | 540 | `190739127b0f76a6caecea6a2f0f4a46606024d593e7ac2ec94e2363fb5e6d63` | 3.723 | `2e444850bccb00000c06dc077c01000001014d4516050000b7e78e49a0000000` |
| `pattern/17.pat` | 540 | `ee51dec602deaf8727110aa33ee8d1adf3471571bfb103ad7bf7ac80507abedc` | 3.284 | `2e44485091cc00000c06dc077c01000001014d45160500007c4a8b63a0000000` |
| `pattern/18.pat` | 540 | `0e076938a078c4d74b62e1280ea638114b61c69d324db5ba1c96d54d3fac7033` | 3.798 | `2e444850c2cc00000c06dc077c01000001014d45160500009752a56fa0000000` |
| `pattern/19.pat` | 388 | `d59b1872e354dee98e07b5f8453c4fe96677b5a19946d91db664ee0fe061d240` | 3.312 | `2e444850edcc00000c06dc07e400000001014d451605000093b10eb5a0000000` |
| `pattern/20.pat` | 1052 | `1c455818e7b1fa720549d3aedb2e2f518334b4f84bfda79c8e8adb135c3c9d58` | 3.891 | `2e444850adce00000c06dc077c03000001014d4516050000b0637737a0000000` |
| `sequin/01.seq` | 324 | `4b9262a24449cc9453501ae7c3731c1c8e9ab4e08b1689fb5c56b9826a9f5bf4` | 2.213 | `2e5345517a9500000b06dc07a400000001014d45310500007432f6fea0000000` |
| `sequin/02.seq` | 324 | `178ad4c3afc380e8001cd292bf2c008b1d0966df7cad4a75301f4413cb1c1215` | 2.074 | `2e534551ea8c00001c07de07a400000003014d45180c000088372333a0000000` |
| `sequin/03.seq` | 388 | `d46be01fdbc76ed5ec15c846ffbdd943f545a494b735b9c2f80d1dc1311156ea` | 1.884 | `2e53455193a400001d06dc07e400000001014d45aa050000b43e460ca0000000` |
| `sequin/04.seq` | 452 | `cc3c4928eaaabb9c151f4e7ce453dad46fd7451e27681e2c68822b7775b9fd63` | 2.367 | `2e53455136a500001d06dc072401000001014d45aa0500002876f6b3a0000000` |
| `sequin/05.seq` | 516 | `1df39e9cfd0adfe470fe85bbfdbb2bc7f439352ebbdf4b6eb25d074e8e4b75f6` | 2.46 | `2e534551a3a500001d06dc076401000001014d45aa050000370a1d4ca0000000` |
| `sequin/06.seq` | 516 | `fb316654cf6104b7515d765269ecea7bb5d152438fbdd3db32d955aca6316fcf` | 2.283 | `2e53455127a600001d06dc076401000001014d45aa050000370a1d4ca0000000` |
| `sequin/07.seq` | 452 | `a2b502b2bbbdeab23eb3abd059b5d37a3bd9660542a973b6c53d9ad1d59e0652` | 2.254 | `2e5345519da600001d06dc072401000001014d45aa050000e5e20a4ca0000000` |
| `sequin/08.seq` | 516 | `0d23387d871c99766c86cd5fcc840a85cd3f6974761e94ab81a7c2eb296abebf` | 1.979 | `2e534551e4a600001d06dc076401000001014d45aa050000488a530ca0000000` |
| `sequin/09.seq` | 452 | `bcd816e9e1f86df43eba01400b1b215c7c26053b12b417cc6c3bb7b510bd6f19` | 1.791 | `2e53455141a700001d06dc072401000001014d45aa0500001e76acf3a0000000` |
| `sequin/10.seq` | 388 | `978ed797258be25fda385d4baa510e509d06b1234005e80b98d8506934bd4c85` | 2.056 | `2e534551a2a700001d06dc07e400000001014d45aa050000cc5720b3a0000000` |
| `sequin/11.seq` | 452 | `7954b65c5c222ca8c6c149038ec844304d73577f0fd599d7da494b83c72793a7` | 2.095 | `2e534551f4a700001d06dc072401000001014d45aa050000eec9dc4ca0000000` |
| `sequin/12.seq` | 324 | `c9026c6cb5b851a80cb4d867d5e5c79103c7addd21b9e377fd451e1797ffcfcb` | 2.113 | `2e53455104a700000207dc07a400000001014d45bd05000060e32f33a0000000` |
| `sequin/13.seq` | 388 | `1b3b80d8b79d238a55d9e0aecad387ee5b6f4d7b1bac3f26343c64da4a0cac7e` | 2.303 | `2e534551b3a700000207dc07e400000001014d45bd05000076230333a0000000` |
| `sequin/14.seq` | 516 | `8248779cb26df1c8f775f962613d6d57fb0648700fbb6c78fa6f721dd399adf8` | 2.675 | `2e53455138a800000207dc076401000001014d45bd05000092e26133a0000000` |
| `sequin/15.seq` | 516 | `fbdfcf547a6f0d9a9cf5eaa6e6eb397a7ef073c2df222f698f1e40bfd9f41923` | 2.684 | `2e5345517ba800000207dc076401000001014d45bd050000c2ea6133a0000000` |
| `sequin/16.seq` | 452 | `d518035e683bbb005a6a1d0176c87812397be6e979812f18a7a608ad3097c674` | 2.559 | `2e534551b6a800000207dc072401000001014d45bd0500008cda5933a0000000` |
| `sequin/17.seq` | 452 | `0486c479172dcdd2a2d31daee5d10d0a624e85b812bebb033c2b23f5897cca85` | 2.121 | `2e53455104c200000207dc072401000001014d45bd050000542139b3a0000000` |
| `sequin/18.seq` | 452 | `62d82f7b6938c2747b14f5442e90dd232146dcf80d1c14dc5bd81fcaa51d7e0e` | 2.661 | `2e534551a3a900000207dc072401000001014d45bd050000b54c7833a0000000` |
| `sequin/19.seq` | 452 | `487691c19745ce0e45a4c721ff88749ad0c004a509ccab2398cf3af201067925` | 2.536 | `2e534551dca900000207dc072401000001014d45bd050000cc3a1933a0000000` |
| `sequin/20.seq` | 452 | `f042d79e9c65af17baac1e65ac58fb413e970903b330cbbfb343642fa7d57b4f` | 2.554 | `2e53455108aa00000207dc072401000001014d45bd050000fcca6533a0000000` |
| `sequin/21.seq` | 388 | `e54b379b9096a5806b76b956817a670f74dde1ab13b08bd69d91a2b16af0c7ad` | 2.19 | `2e534551e5b600001d06dc07e400000001014d45aa05000014cccccca0000000` |
| `sequin/22.seq` | 452 | `fdf62a61bcff8a6d6091bb5312abea1b1aafe6b24967e5e95f60112ba545b4b9` | 2.273 | `2e53455124b700001d06dc072401000001014d45aa0500008a452d33a0000000` |
| `sequin/23.seq` | 388 | `8cdc2c68232298e0e6e356eef2d5239fecdca8a510bd039eb56ef8b651799238` | 1.867 | `2e5345514bb700001d06dc07e400000001014d45aa050000e473bcf3a0000000` |
| `sequin/24.seq` | 388 | `096bdfc789ff84d5b369457581b4aa6c7f1e774c845cece4954baf6625ab90fb` | 2.006 | `2e5345517bb700001d06dc07e400000001014d45aa05000016cccccca0000000` |
| `sequin/25.seq` | 452 | `4c627546167e80d9d7d0440f315a29c7dd02321196a6c0f0095d4ba8b92663f6` | 2.985 | `2e5345516daa00000e06dc072401000001014d454a050000be5afccca0000000` |
| `sequin/26.seq` | 324 | `1111253c58883ed5c30c7a46de595e70be0a586c94498035b4d2f183419554e3` | 2.384 | `2e5345518caa00000e06dc07a400000001014d454a050000123dc4cca0000000` |
| `sequin/27.seq` | 388 | `e09e05d660334addec84d645c225acf9cef5a69ff74c7ce7baf2a647c788563e` | 2.708 | `2e534551bbaa00000e06dc07e400000001014d454a050000e9d0fccca0000000` |
| `sequin/28.seq` | 388 | `5ff3791bfcd01e6ce0fbcd2b258a58839356bfe70436896f24b8e4988ede2bac` | 2.668 | `2e534551e5aa00000e06dc07e400000001014d454a050000f7ccfccca0000000` |
| `sequin/29.seq` | 452 | `7ea01ec2b16daae5a34460f5e3a387d239303e5a05559db4c222e390085cc4fe` | 2.193 | `2e5345512ab800001d06dc072401000001014d45aa050000ce313333a0000000` |

