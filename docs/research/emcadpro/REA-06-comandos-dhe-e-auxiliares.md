# REA-06 — Comandos, .DHE e formatos auxiliares do emCADPro 2.10.0.7070

**Data:** 01/01/2027 · **Estado:** rascunho, não enviado ao Drive nem ao GitHub ·
**Base:** REA de 21/12/2026, REA-02, REA-03, REA-04 e REA-05 (`~/workspace/emcadpro-rea/`) ·
**Escopo:** apenas análise estática dos ficheiros já extraídos do instalador. Nenhum binário foi executado, nenhum driver/certificado/registo foi instalado, nada do licenciamento HASP/Sentinel foi tocado, analisado para execução ou neutralizado. Os ficheiros `2-Key.exe`, `dongleext.exe` e `1 Test Mode Enable UAC Disable.exe` não foram executados nem analisados para execução. Os manuais de cabeça única (Adobe.PubSec) continuam por ler — nenhuma proteção foi removida.

**Marcas de confiança:** [Observado] = lido diretamente do ficheiro/recurso; [Inferência] = deduzido da forma dos dados, sem prova de execução; [Desconhecido] = não determinável por via estática.

**Ferramentas:** pefile 2024.8.26 (`~/workspace/emcadpro-rea/venv/`), Python 3.12, ffmpeg (só para extrair um fotograma do vídeo já usado na REA-04). Análise em sandbox (`run-sandboxed`), sem rede e sem execução do alvo. Scripts: `scripts/rea06_analysis.py`, `scripts/rea06_bitmaps.py`, `scripts/rea06_anexos.py`.

## Resumo — o que esta sessão resolveu

| # | Achado |
|---|---|
| 1 | **Mapa de comandos completo:** 618 IDs de comando distintos cruzados entre menus (ENG + EXE), toolbars e aceleradores. 463 têm rótulo de menu, 55 têm acelerador, 89 dos 178 botões das toolbars da English.dll resolvem-se por menu (50%). |
| 2 | **Input A/B/C e Complex Fill com IDs de comando:** menu Insert > Embroidery Object — Input A `32784`, Input B `32782`, Input C `32792`, Complex Fill `32795`. Na toolbar 133/701, Complex Fill e Input C confirmam-se (`32795`, `32792`); as posições 0–1 (`32793`, `32805`) não têm rótulo em lado nenhum — a correspondência posicional com Input A/B é [Inferência], não prova. |
| 3 | **Divergência da REA-04 resolvida:** os 5 menus Drawing/Display/Transform/Travel/Other existem — no menu 129 **do exe, em chinês** (图形, 显示, 变换, 运行, 其他), mais o menu 常用 (Common). O menu 129 do exe tem 517 itens e 17 menus de topo; o da English.dll tem 230 itens e 12 menus. |
| 4 | **Os menus ENG e EXE atribuem IDs diferentes à mesma função** (ex.: Coil `33009` em inglês vs `35523` em chinês; Overview Window `33130` vs `32886`). São duas versões do menu, não duas traduções do mesmo. Isto invalida qualquer cruzamento que assuma "mesmo rótulo = mesmo ID". |
| 5 | **Ícones das toolbars: as tiras RT_BITMAP são marcadores em branco.** As tiras 24×24 da English.dll para as toolbars de input/ponto são prata/branco sólido, sem desenho; as do exe são células sólidas branco/prata. Os ícones coloridos que o vídeo mostra têm de vir de outro recurso em execução (candidato: os 140 ícones RT_ICON) — a correspondência ícone↔função continua por provar estaticamente. |
| 6 | **.DHE identificado como formato de lantejoulas:** só existe no diálogo 739 (conversão de lantejoulas, `DHE->DHA` / `DHA>DHE`) e como opção de conversão; não é formato de ficheiro de Abrir/Gravar (não está no diálogo 726 de saída USB nem em nenhum filtro). A estrutura de um ficheiro .DHE continua [Desconhecido] — não há amostra no instalador. |
| 7 | **Contentor comum de 160 bytes para .DHP/.SEQ/.BDR — e para .mot/.pat, que usam a magia `.DHP`.** Cabeçalho mapeado por offsets, com constantes `2012`, `0x0101`, `"ME"` e `tamanho−160` no offset 12. Isto é o contrato de ficheiro mais útil para o BordadoLab até agora. |
| 8 | **.mft:** 1.344 bytes, cabeçalho fixo de 23 u32 idêntico nos 7 ficheiros, 3 blocos de dados (offsets 40/91/141, com o bloco de 40 repetido no 91), floats limpos `4000.0 / 800.0 / 300.0 / 4.0` na zona 191–203. Hipótese [Inferência]: tabela de métricas das 7 fontes .dhf (7 ficheiros ↔ 7 fontes). |
| 9 | **Paletas classe A/B:** a classe é por ficheiro (48 ficheiros só A, 7 só B, 0 mistos), não por cor. Os 7 ficheiros B são os catálogos de linha grossa/lã/floss. Causa-raiz das 6 exceções encontrada nos bytes de origem: as 5 linhas `?A` têm um `?` literal no nome **e** o campo classe em falta (6 campos em vez de 7); a linha Madeira 1766 tem nome vazio e verde `"59  1"` corrupto na origem. |

## 1. Menus — parser corrigido e os dois menus 129

### 1.1 Correção do parser (erro meu, encontrado nesta sessão)

A primeira versão do parser de menus desta sessão lia **todos os títulos sem o 1.º carácter** (`File` → `ile`, `Paste Drawing` → `aste Drawing`). Causa: nos recursos `MENUITEMTEMPLATE`, os itens **popup não têm a palavra de ID** — a string segue diretamente as flags (`10 00` + `"File(&F)"`). Os itens normais têm flags + ID + string. O parser lia flags + ID em todos os itens e comia o 1.º carácter UTF-16 dos títulos dos submenus. Corrigido em `rea06_analysis.py`: popup → só flags, depois string. Verificação: `File(&F)`, `Edit(&E)`, `Insert > Embroidery Object > Input A` (`32784`) passam a ler-se completos, e os IDs dos itens normais não mudaram (ex.: New `57600`, Open `57601` — standard MFC, como na REA-05).

### 1.2 Os dois menus 129 [Observado]

| | English.dll (menu 129) | emCADPro.exe (menu 129) |
|---|---:|---:|
| Itens (incl. separadores) | 230 | 517 |
| Menus de topo | 12 | 17 |
| Parse | ok, 0 erros | ok, 0 erros |

Topo da English.dll: File, Edit, View, Insert, Stitch, Special, Arrange, Image, Machine, Language, Window, Help.

Topo do exe (chinês): 文件 (File), 编辑 (Edit), 查看 (View), 插入 (Insert), **图形 (Drawing), 显示 (Display), 变换 (Transform), 运行 (Travel/Run), 针迹 (Stitch), 其他 (Other)**, 排列 (Arrange), 图象 (Image), 机器 (Machine), 语言 (Language), 窗口 (Window), **常用 (Common)**, 帮助 (Help).

**Isto resolve a divergência registada na REA-04 §4:** os 5 menus `Drawing`, `Display`, `Transform`, `Travel` e `Other` não constam do menu 129 da English.dll porque **vivem no menu 129 do exe**. O vídeo da REA-04 mostrava 15 menus — compatível com os 17 do exe (o vídeo não mostrava todos os ramos). A hipótese da REA-04 ("construídos em execução") fica refutada para estes 5: estão no recurso do exe [Observado].

### 1.3 ENG e EXE não são a mesma versão do menu [Observado]

A mesma função tem IDs diferentes nos dois menus. Exemplos verificados:

| Função | English.dll | emCADPro.exe (chinês) |
|---|---|---:|---:|
| Coil (Stitch Type) | `33009` | `35523` 螺纹针迹 |
| Straight | `33010` | `35517` 直线针 |
| Perpendicular Fill | `33011` | `35522` 垂直填针 |
| Island Coil | `33012` | `35520` 周线螺纹针 |
| Overview Window | `33130` | `32886` 概况窗口 |
| Apply Style | `32997` (um item) | `35769`–`35798` (30 itens, 样式1–30) |

E o submenu Stitch Type do exe tem itens que o inglês não tem: 收缩补偿 `33103` (compensação de encolhimento), 下缝 `33100` (underlay — o mesmo ID do acelerador `U`, REA-05), 锯齿 `32850` (dentado), 锯齿边1/2/双边 `62274`–`62276`. Conclusão: **o menu do exe é uma versão diferente (mais recente ou divergente) do menu da English.dll**, não uma tradução 1:1. Qualquer cruzamento tem de indicar de que ficheiro vem cada ID — as tabelas deste documento fazem-no.

### 1.4 Menu Insert > Embroidery Object — os métodos de input [Observado]

English.dll, menu 129 (o chinês entre parênteses é o menu do exe, mesmo ramo):

| Rótulo | ID (ENG) | Chinês (exe) |
|---|---|---|
| Input A | `32784` | 输入方法A |
| Input B | `32782` | 输入方法B |
| Complex Fill | `32795` | 复合填针 |
| Auto Applique | `33105` | 自动镶绣 |
| Lettering... | `32796` | — |
| Input C | `32792` | 输入方法C |
| Run | `32797` | — |
| Triple Run | `32798` | — |
| Motif Run | `32799` | — |
| Manual | `32802` | — |
| Triple Manual | `32800` | — |
| Circle | `32803` | — |
| Ring | `32804` | — |
| Star | `32989` | — |
| Template Design | `33255` | — |
| Outline | `32806` | — |

Isto confirma com IDs o que a REA-04 só tinha como texto: **Complex Fill é um item de menu** (`Insert > Embroidery Object > Complex Fill`, `32795`), não um botão da barra lateral. E confirma que **Input A e Input B não têm botão de toolbar com o mesmo ID** (ver §2.2).

## 2. Mapa de comandos — menus × toolbars × aceleradores

### 2.1 Estatística do cruzamento [Observado]

Fontes cruzadas: 6 menus da English.dll + 7 menus do exe (tipo 4), 21 toolbars da English.dll + 31 do exe (tipo 241), 2 tabelas de aceleradores (66 entradas, REA-05).

| Conjunto | N.º |
|---|---:|
| IDs de comando distintos (união das 3 fontes) | **618** |
| Com rótulo de menu (ENG ou EXE) | 463 |
| Com acelerador | 55 |
| Em toolbars da English.dll (IDs distintos) | 178 |
| Só em menu | 289 |
| Só em toolbar | 150 |
| Só em acelerador | 5 (`33197`, `57643`, `58112`, `58114`, `58115` — os 3 últimos são da tabela 30997: Esc, `"`, `!`, REA-05) |
| Em menu + toolbar | 124 |
| Nas 3 fontes | 33 |
| Só no menu do exe (chinês, sem equivalente ENG) | 257 |

### 2.2 Toolbar 133/701 — a barra de input [Observado + Inferência]

Toolbar 133 da English.dll (24×24, 17 botões, 0 separadores), na ordem:

| Pos. | ID | Rótulo (menu) |
|---:|---:|---|
| 0 | `32793` | **[Desconhecido]** |
| 1 | `32805` | **[Desconhecido]** |
| 2 | `32795` | Complex Fill |
| 3 | `33105` | Auto Applique |
| 4 | `32796` | Lettering |
| 5 | `32792` | Input C |
| 6 | `32797` | Run |
| 7 | `32798` | Triple Run |
| 8 | `32799` | Motif Run |
| 9 | `32802` | Manual |
| 10 | `32800` | Triple Manual |
| 11 | `33250` | **[Desconhecido]** |
| 12 | `33248` | **[Desconhecido]** |
| 13 | `33249` | **[Desconhecido]** |
| 14 | `32803` | Circle |
| 15 | `32804` | Ring |
| 16 | `32806` | Outline |

A toolbar 701 (24×24, 18 botões) é idêntica, com `33253` inserido na posição 16 (antes de Outline). A toolbar 133 do **exe** (16×16, 23 itens, 7 separadores → 16 botões) tem a mesma sequência com separadores e dois IDs extra: `35740` (entre Motif Run e Manual) e `33253` (entre Circle e Ring).

**Leitura:** a ordem da toolbar segue a ordem do menu Insert > Embroidery Object quase exatamente — excepto nas posições 0–1 (onde o menu tem Input A `32784` / Input B `32782`) e 11–13 (onde o menu tem Circle/Ring/Star/Template Design, e a toolbar tem 3 IDs sem rótulo antes de Circle/Ring/Outline). Por correspondência posicional [Inferência]: `32793` ≈ Input A e `32805` ≈ Input B (ou vice-versa — a ordem sugere pos 0 = A, pos 1 = B, como no menu). Isto **não** está provado: os botões podem invocar comandos distintos dos do menu (modos de input diferentes que produzem o mesmo resultado), e os IDs são de facto diferentes (`32793`/`32805` ≠ `32784`/`32782`). Os IDs `33250`/`33248`/`33249` não têm rótulo em nenhum menu, acelerador ou diálogo — ficam [Desconhecido]. Candidatos por posição seriam Star/Template Design, mas o menu tem Star `32989` e Template Design `33255` com IDs próprios, por isso essa leitura é fraca [Suposição — não registar como provável].

### 2.3 Restantes toolbars — resolução por toolbar [Observado]

"Resolvido" = o ID aparece num menu (ENG ou EXE). Contagens por botões (excl. separadores):

| Toolbar | Tamanho | Botões | Resolvidos | Identidade provável |
|---:|---|---:|---:|---|
| 128 | 16×15 | 10 | 10/10 | Ficheiro (New/Open/Save/Cut/Copy/Paste/Print/About/Undo/Redo) |
| 133 | 24×24 | 17 | 12/17 | Input (ver §2.2) |
| 143 | 24×24 | 15 | 7/15 | Seleção/edição (Select `32807`, Polygon Select `32808`, Reshape `33065`, Sequin Edit `33195`) |
| 147 | 24×24 | 9 | 9/9 | Travel (Run to Start/End, Prev/Next Object/Section/Color/Function) |
| 150 | 24×24 | 9 | 8/9 | Drawing (Line `32828` … Rectangle `32832`, Decrease Color `32834`, Smooth `32835`, Smart Identify `32836`); por resolver: `32833` |
| 153 | 16×16 | 33 | 12/33 | Stitch Type (Satin `32837`, Tatami `32838`, Zigzag `32839`, E Stitch `32840`, Easy Loop `33066`, Program Split `32841`, Motif Fill `32842`, Contour `32843`, Jagged `32850`…) |
| 154 | 24×24 | 1 | 0/1 | Por resolver: `32858` |
| 190 | 16×16 | 14 | 13/14 | Display (3D `32877`, Stitches `32876`, Outline `32878`, Stitch Points `32879`, Connection `32880`, Function Code `32881`, Grid `32882`, Repeat `32883`, Graphics `32884`, Image `33132`, Ruler `32891`, Whole Design `32885`); por resolver: `35427` |
| 192 | 16×16 | 5 | 1/5 | Janelas de vista (Overview `32886` — ID do exe); por resolver: `32887`–`32890` |
| 195 | 16×16 | 6 | 4/6 | Lantejoulas (Manual Sequin `33075`, Auto Sequin Run `33076`, Auto Sequin Manual `33077` — só no menu chinês); por resolver: `33074`, `33080` |
| 239 | 24×24 | 1 | 0/1 | Por resolver: `33081` |
| 271–274 | 16×15 | 3–4 cada | 0 | Por resolver: `34980`–`34996` (bloco contíguo, sem rótulo em lado nenhum) |
| 275 | 16×16 | 4 | 1/4 | Generate Stitches `33106`; por resolver: `33107`, `33108`, `33112` |
| 605 | 16×15 | 22 | 0/22 | Por resolver: `35433`–`35456` (bloco 354xx, ver §2.4) |
| 700 | 16×16 | 28 | 12/28 | Variante da 153 (inclui Shrink Compensation `33103`, Underlay `33100`, Sequin Texture `32859`) |
| 701 | 24×24 | 18 | 13/18 | Variante grande da 133 |
| 702 | 16×16 | 2 | 2/2 | Merge `35424` / Patch `35421` (vetores) |
| 33251 | 16×16 | 23 | 10/23 | Miscelânea (Process `33244`, Object Properties `33062`, Mirror H/V `33261`/`33262`, Group `32866`, Ungroup `32867`, Offset Object `35458`, Stipple Object `35465`); anomalia: 8 itens finais com ID `1` (ver §2.5) |

Resoluções notáveis por cruzamento com o menu chinês (sem ele, ficariam por resolver): Display `32885` = 整个花样 (Whole Design), Zoom `33163` = 放大镜, Process `33244` = 处理, Offset Object `35458` = 偏移对象, Stipple Object `35465` = 点刻对象, Sequin Texture `32859` = 金片纹理 (em 针迹 > 珠片调整), Overview `32886` = 概况窗口.

### 2.4 O bloco 354xx [Observado + Inferência]

Os IDs `35421`–`35465` formam um bloco de comandos mais recentes, parcialmente com rótulo: `35421` Patch Convert Drawing Vectors (常用 > 矢量图批量转换), `35424` Merge Overlapped Points (常用 > 矢量图形合并), `35427` [Desconhecido], `35428` Resize Objects with no Regenerating Stitches (Stitch), `35432` Make Sequin Pattern (Special). A toolbar 605 (22 botões, todos `35433`–`35456`) e os `35460`–`35463` da toolbar 153 não têm rótulo em nenhum menu — provavelmente ferramentas de conversão/vetores de uma caixa de diálogo ou modo sem entrada de menu [Inferência fraca]. Ficam [Desconhecido].

### 2.5 Anomalias registadas [Observado]

- **Toolbar 33251: 8 itens finais com ID `1`.** A lista é `[33091, 33238, 33167, 33166, 33261, 33262, 33244, 32866, 32867, 33241, 35458, 35465, 35428, 33062, 0, 1, 1, 1, 1, 1, 1, 1, 1]`. O ID `1` é o IDOK dos diálogos, não um comando de toolbar. Ou o recurso tem uma cauda de enchimento, ou não é uma toolbar vulgar. Não se afirma que existam 8 botões com comando 1.
- **Toolbar 153 (ENG): 36 itens / 33 botões, mas a tira de bitmap tem 29 células** (ver §3). Toolbar 701 (ENG): 18 botões, tira com 28 células — a tira 701 é byte-idêntica à 700 (mesmo SHA-256), ou seja, a tira da 701 é uma cópia da tira da 700, com 10 células a mais do que os botões. Contagens de células vs botões divergem em 4 toolbars (153 −4, 701 +10, 239 +1, exe 133 −1); nas restantes, coincidem exatamente.
- **Aceleradores sem menu nem toolbar:** `33197`, `57643` (Undo, standard MFC), `58112`, `58114`, `58115` (tabela 30997).

## 3. Ícones das toolbars — as tiras são marcadores em branco

### 3.1 O que foi feito

Os 443 recursos RT_BITMAP (160 da English.dll + 283 do exe) foram convertidos para PNG (script `rea06_bitmaps.py`, só stdlib: parse do `BITMAPINFOHEADER` + escrita PNG com zlib) e contados por cor. As tiras das toolbars principais foram inspeccionadas célula a célula nos bytes brutos (não só na conversão), para excluir erro do conversor.

### 3.2 Resultado [Observado]

| Tira | Dimensões | Células | Conteúdo |
|---|---|---|---|
| ENG bmp 128 (ficheiro) | 160×15 | 10 | **Ícones reais** (7 cores, 31 valores de byte distintos) |
| ENG bmp 133 (input) | 408×24 | 17 | **Tudo prata** (`0x77` em 4.896 bytes) — sem desenho |
| ENG bmp 143 (seleção) | 360×24 | 15 | 14 células prata + 1 branca — sem desenho |
| ENG bmp 153 | 464×16 | 29 | Tudo branco — sem desenho |
| ENG bmp 190 | 224×16 | 14 | 13 prata + 1 branca — sem desenho |
| ENG bmp 605/700/701/702 | — | 22/28/28/2 | Tudo branco — sem desenho |
| EXE bmp 133 | 240×16 | 15 | 14 brancas + 1 prata (célula 9) — sem desenho |
| EXE bmp 143 | 288×16 | 18 | 13 prata + 5 brancas (células 11–15) — sem desenho |
| EXE bmp 33251 | 304×16 | 19 | 7 cores — ícones reais |
| EXE bmp 624 / 705 | 208×15 / 320×16 | 13 / 20 | 9 cores — ícones reais |

Verificação independente: os bytes de píxeis da tira ENG 133 são literalmente 4.896 bytes `0x77` (índice 7 da paleta = prata `#C0C0C0`); a do EXE 133 é `0xFF` (branco) com 128 bytes `0x77`. Não é artefacto do conversor — **os recursos contêm tiras sólidas**.

### 3.3 O que isto significa [Inferência]

Os ícones coloridos que o vídeo da REA-04 mostra (barra lateral com ~40 ícones, t=215 s) **não vêm destas tiras RT_BITMAP**. Em execução, a aplicação tem de carregar as imagens de outro lado. Candidatos por via estática: os **140 recursos RT_ICON** (IDs 1–60+…) e os 105 RT_GROUP_ICON da English.dll — mas os IDs dos ícones **não intersectam** os IDs de comando (só o `1` coincide, que é o IDOK), por isso não há ligação ID→ícone determinável por recurso. Outra hipótese é a aplicação construir a lista de imagens em execução a partir dos ícones por ordem — também não verificável estaticamente.

Consequência para o objetivo desta sessão: **a correspondência ícone↔função continua por provar**. O que a sessão entrega é o mapa comando→rótulo (§2) e a prova de que as tiras não contêm os ícones — o que fecha a via "ler a tira" e deixa como próximo passo estático a extração dos RT_ICON (REA-07) e, em definitivo, a observação dinâmica.

Nota de confirmação pelo vídeo: o fotograma t=215 s (UI em inglês) mostra as 3 linhas de ferramentas e a barra lateral com ícones coloridos; a 2.ª linha tem os tipos de ponto e o seletor `SequinA` com botões A–H ×2, e a barra lateral tem 4 colunas de ícones (formas, input, ponto, lantejoulas). A contagem de ícones no fotograma não distingue 16 botões (exe 133) de 17 (ENG 133) — a resolução do vídeo não permite.

## 4. Formato .DHE — formato de lantejoulas, não de ficheiro

### 4.1 Onde aparece [Observado]

A busca de `DHE`/`DHA` em todo o `extract/` (19 ocorrências de `DHE`, 7 de `DHA`) é quase só ruído: nomes de cifras TLS (`TLS-DHE-RSA-...`) nos instaladores HASP, sequências `7H7H8H9H...` no ImageProcessLib.dll (tabela de carateres), bytes aleatórios em fluxos comprimidos dos PDFs. As ocorrências com significado estão todas no `emCADPro.exe`, num bloco de strings UTF-16LE junto a recursos de diálogo:

- `DST`, `DSB`, `TBF`, `DHA` — lista de formatos (diálogo 726, ver abaixo);
- `DHE->DHA`, `DHA>DHE` — diálogo 739;
- vizinhança imediata: `当前金片` (lantejoula atual), `目标金片` (lantejoula destino), `8金片转换1/2`, `AB珠CD片`, `多色珠子`, `4色珠子2色片`, `缺省设置`.

Nos textos extraídos dos manuais (REA-03), `DHE` ocorre **0 vezes**; `DHA` ocorre 1 vez em cada manual (§13.1 EN / §16.1 ZH). Nos filtros de ficheiro (strings da English.dll e do exe), não há `*.dha` nem `*.dhe`.

### 4.2 Diálogo 739 — a conversão de lantejoulas [Observado]

Diálogo 739 do exe (só existe no exe; título `Dialog`, 260×262, 29 controlos, parse 225/225 com o parser corrigido — ver §9):

| Grupo / controlo | Texto |
|---|---|
| Grupo `转换方式` (Conversion method) | rádio `2206` `DHE->DHA`, rádio `2209` `DHA>DHE` |
| Grupo `转换规则` (Conversion rules) | `2191` `8金片转换1`, `2192` `8金片转换2`, `2200` `AB珠CD片`, `2210` `多色珠子`, `2242` `4色珠子2色片` |
| `2202` | `缺省设置` (Default settings) |
| Combos `1458`–`1474` / `2221`–`2227` | `当前金片` / `目标金片` (7 entradas de cada lado) |
| `1450` | `交换` (Swap); OK / Cancel |

O diálogo 459 `对象的金片转换` / `Sequin Conversion` (8 controlos no exe, 7 na English.dll) é a versão simples do mesmo: lantejoula origem/destino + `Change Stitch Length` + Swap. O menu de contexto 196 tem `Object Sequin Converting...` (`33222`) — a entrada provável para estes diálogos [Inferência].

Outros pontos onde DHA aparece [Observado]:
- **Diálogo 726 `U盘输出` (USB output):** rádios `DST` `2182`, `DSB` `2183`, `TBF` `2184`, `DHA` `2185` + `不提示消息` (Don't show message). **DHE não está aqui** — DHE não é um formato de saída para o disco USB.
- **Diálogo 383 (sem título):** checkbox `2113` `忽略DHA换色` (Ignore DHA color change), junto a `输出剪线码`, `输出停止码`, `同色输出`, `机器种类:` — DHA transporta informação de troca de cor.
- **Manual ZH §16.1:** `*.DHA (DaHao Assistant)` — "ficheiro que pode entrar no sistema de controlo da Dahao, com pontos, ordem de troca de cor e cor da linha por agulha". O manual EN diz o mesmo sem a expansão do acrónimo.

### 4.3 Conclusão sobre o .DHE [Inferência / Desconhecido]

DHE é um **formato (ou variante) de dados de lantejoulas da Dahao**, usado só como um dos dois lados de uma conversão DHA↔DHE no diálogo de conversão de lantejoulas. Não é um formato de Abrir/Gravar (não está nos filtros nem na saída USB), e a sua expansão não está em nenhuma string nem no manual — `DHA = DaHao Assistant` é o único acrónimo expandido. A estrutura de bytes de um ficheiro .DHE, a sua relação exata com o DHA (intermédio? variante de controlador? codificação alternativa das lantejoulas?) e o que a conversão faz aos dados continuam [Desconhecido]: **não há nenhuma amostra .dhe no instalador** nem em `extract/`, e a validação exige observar a conversão em execução com licença.

## 5. Formatos auxiliares — o contentor comum de 160 bytes

### 5.1 .mot / .pat / .seq / .bdr partilham o mesmo contentor [Observado]

Os ficheiros `.mot` (16, em `motif/a/`), `.pat` (20, em `pattern/`), `.seq` (29, em `sequin/`) e `.bdr` (3, em `border/`) têm a **mesma estrutura de cabeçalho de 160 bytes**. Os `.mot` e `.pat` usam a magia `.DHP` — são ficheiros DHP (o formato de desenho do manual, §13.1: "guarda toda a informação de desenho"); `.seq` usa `.SEQ` e `.bdr` usa `.BDR`. Verificado em 4 ficheiros, byte a byte:

| Offset | Campo | 01.pat | 001.mot | 01.seq | Circle.bdr |
|---:|---|---|---|---|---|
| 0–3 | Magia ASCII | `.DHP` | `.DHP` | `.SEQ` | `.BDR` |
| 4–5 | u16 | `0xD1EF` | `0x092A` | `0x957A` | `0xD404` |
| 6–7 | u16 | 0 | 1 | 0 | 0 |
| 8–9 | u16 | 1548 | 2072 | 1547 | 2586 |
| 10–11 | u16 | **2012** | **2012** | **2012** | **2012** |
| 12–15 | u32 | 356 | 14704 | 164 | 452 |
| 16–17 | u16 | `0x0101` | `0x0101` | `0x0101` | `0x0101` |
| 18–19 | ASCII | `"ME"` | `"ME"` | `"ME"` | `"ME"` |
| 20–21 | u16 | 1302 | 1823 | 1329 | 2080 |
| 22–23 | u16 | 0 | 0 | 0 | 0 |
| 24–27 | 4 bytes | `EF ED 84 C0` | `8A 3A 2D 01` | `74 32 F6 FE` | `D2 8F 73 FC` |
| 28 | byte | `0xA0` | `0xA0` | `0xA0` | `0xA0` |
| 29–~155 | — | zeros | zeros | zeros | zeros |
| 156–159 | u32 | 2 | — | 2 | 2 |

E o campo do offset 12 é **`tamanho do ficheiro − 160`** nos 4 casos (516−160=356; 14864−160=14704; 324−160=164; 612−160=452) — verificado também em todos os `.mot`/`.pat` da REA-06 (`mot_pat_all`: o u32 do offset 12 é sempre `tamanho−160`, e é sempre múltiplo de 4). O payload começa no offset 160 com registos u32 (ex. 01.pat: `02 00 00 00 | 64 01 00 00 (=356, o mesmo comprimento) | 01 00 00 00 | 38 00 00 00 (=56) | 09 00 00 00 | ...`).

Leitura dos campos [Inferência]: offset 10 (`2012`) é constante em todos — provavelmente versão/ano do formato; offset 12 é o comprimento do payload; offsets 4–5 e 20–21 variam por ficheiro (o de 4–5 nos `.mot` incrementa `0x092A`/`0x092B`/`0x092C`/`0x092D` por grupo de ficheiros — parece um identificador ou checksum, não um contador simples; o de 20–21 é `1302`–`2080`). O conteúdo do payload (pontos? coordenadas?) não foi descodificado — os valores a partir de 160 incluem inteiros com sinal (`0xFFFFB60C`, `0xFFFFBDDC` no 001.mot) compatíveis com coordenadas, mas sem uma amostra DHP de referência nem a especificação, a interpretação é [Desconhecido].

**Contrato para o BordadoLab (proposto, a validar):** o leitor de `.DHP`/`.mot`/`.pat`/`.seq`/`.bdr` deve validar magia (4 bytes) + `2012` no offset 10 + `"ME"` no offset 18 + `tamanho−160` no offset 12, e ler o payload a partir do offset 160. Isto é o primeiro contrato de formato com verificação por 4 ficheiros de 4 extensões diferentes.

### 5.2 .dhf — contentor diferente (fontes) [Observado]

Os 7 `.dhf` em `Font/` (Arial, Batang, Caiyun, Hupo, Lishu, Xingkai, Xinwei) **não** usam o contentor acima: começam com `"D\0F\0"` (UTF-16LE `DF`) + o nome da fonte em UTF-16LE (`Arial`, `Batang`, `华文彩云`, …), seguido de zeros até ~offset 192. São as fontes de Lettering — contentor próprio, por mapear.

### 5.3 .mft — tabela de 1.344 bytes [Observado]

Os 7 `.mft` em `MFT/` têm todos 1.344 bytes = 336 u32. Estrutura lida como u32 little-endian:

- **Cabeçalho fixo, offsets 0–22 (23 u32), idêntico nos 7 ficheiros:** `100, 160, 200, 164, 200, 364, 200, 564, 100, 12, 764, 100, 0, 776, 100, 120, 776, 100, 140, 896, 100, 308, 1036`.
- **Blocos de dados em offsets 40, 91 e 141:** os valores grandes aí (ex. 001.mft: `9962501`, `2355779879`, `5767256`, `1993867318`, `1731878438` no bloco 40) **repetem-se no bloco 91 dentro do mesmo ficheiro** (bloco 40 == bloco 91, verificado em 002–007) e variam de ficheiro para ficheiro; o bloco 141 tem valores do mesmo género. Como ASCII são lixo e como float32 são denormais — são dados empacotados/comprimidos ou hashes, não texto nem coordenadas [Inferência — natureza por determinar].
- **Zona 191–203, mista int/float:** `1210, 30, 700, 0, 0, 4000.0, 800.0, 250, 12, 300.0, 850, 500, 4.0` (os 4 floats são limpos: `0x457A0000`, `0x44480000`, `0x43960000`, `0x40800000`). `4000.0 × 800.0` pode ser uma área (400×80 mm em unidades de 0,1 mm?) — [Suposição, não afirmar].
- **Flags esparsas a partir do offset 224:** valores pequenos (`6`, `2`, `1`) em posições que variam por ficheiro (ex. 001.mft: `224:6, 248:1, 260:1`; 007.mft: `224:6, 225:2, 194:1, ...`). O resto é zero.
- A densidade cresce de 001 para 007 (u16 não-zero: 63, 66, 69, 71, 90, 80, 104).

**Hipótese [Inferência]:** tabela de métricas das fontes — há exatamente **7 ficheiros .mft e 7 ficheiros .dhf** (fontes), e as strings do exe contêm fragmentos `Mft`/`MFTR` (fracos, provavelmente de código ofuscado). A correspondência 001–007 ↔ Arial/Batang/Caiyun/Hupo/Lishu/Xingkai/Xinwei (por ordem alfabética ou outra) é [Desconhecido]. O formato continua por identificar além da estrutura acima.

## 6. Paletas classe A/B — é por ficheiro, não por cor

### 6.1 O que os dados mostram [Observado]

`paletas.csv`: 17.189 linhas, 60 ficheiros. Classe: **A = 16.692 (97,1%), B = 492 (2,9%), vazia = 5** (as 5 exceções `?A`, ver §6.3). **48 ficheiros são só A, 7 são só B, 0 são mistos** — a classe é um atributo do catálogo (ficheiro), não da cor individual.

Os 7 ficheiros só B (492 cores):

| Ficheiro | Cores | Catálogo |
|---|---:|---|
| AURIfil Filato Lana 12.tch | 97 | Filato Lana 12 |
| Ackerman Isacord 30.tch | 28 | Isacord 30 |
| Filato Lana - T 12.tch | 133 | Filato Lana - T 12 |
| Madeira Burmilana.tch | 121 | Madeira Burmilana |
| R-A Card 304-4.tch | 35 | R-A #7 Floss |
| R-A Card 40e.tch | 34 | R-A 600D Rayon |
| R-A Card 70c.tch | 44 | R-A SL Cotton |

Os ficheiros `.tch` são UTF-16LE com BOM (`FF FE`), linhas CRLF, formato `codigo,catalogo,nome,classe,r,g,b` — a classe é o 4.º campo da linha de origem (verificado nos bytes: `...Bianco,B,255,255,255` vs `...white,A,255,255,255`).

### 6.2 O que distingue A de B [Inferência]

Os catálogos B são, pelo nome, **linhas grossas/especiais**: lã (`Filato Lana 12`, `Burmilana`), Isacord 30 (contra Isacord 40 = A — mesma marca e fibra, peso diferente: 30 é mais grosso que 40), floss (`R-A #7 Floss`), 600D Rayon (600 denier = grosso), algodão (`R-A SL Cotton`). Os catálogos A incluem os 40-weight standard (Isacord 40, Madeira Classic 40, PolyNeon 40), rayon/poliéster normais e até metálicos (Isamet, Embro Wire — A). A hipótese mais consistente é **classe = tipo/espessura de linha**, e o programa tem de facto "Thread Type A/B/C/D" com offsets de espaçamento separados no diálogo 389 `Auto Spacing` (`Thread Type A:` … `Thread Type D:`, cada um com um campo em mm) — a classe do catálogo provavelmente seleciona o comportamento de espaçamento. A regra exata (limiar de peso? fibra?) é [Desconhecido] sem documentação do fornecedor ou observação dinâmica. O `Default.tch` (20 cores) é classe A.

### 6.3 As 6 exceções — causa-raiz nos bytes de origem [Observado]

**5× `?A` (ambiguo):** o `?` é **literal no ficheiro** — os bytes UTF-16LE são `C a f ? A` (`43 00 61 00 66 00 3F 00 41 00`), não um erro de descodificação. E a linha tem **6 campos em vez de 7**: `3237,Angelking,Caf?A,240,235,230` — falta o campo classe entre o nome e o R. As 5 linhas (Angelking 3237, Coats Sylko Y7074, Fufu Rayon 733 `Macram?A`, Pearl Yacht 1159 ×2 ficheiros) têm o mesmo padrão: nome com `?` (provavelmente um `é` perdido na exportação do fornecedor — "Café") **e** classe em falta. A reação do programa a uma linha de 6 campos é [Desconhecido] por via estática (ignora a cor? assume A?).

**Madeira PolyNeon 40, linha 136 (`rgb_invalido`):** a linha de origem é `1766,Madeira PolyNeon 40,,A,53,59  1,26` — nome vazio **e** verde `"59  1"` (com dois espaços) no ficheiro. As vizinhas (1765: `237,112,31`; 1767: `38,61,118`) são normais. É corrupção nos dados do fornecedor, não erro do nosso parser. A reação do programa é [Desconhecido].

## 7. O que continua incompleto

- **Significado dos comandos próprios sem rótulo** (lista completa no §2.3 e no JSON): `32793`/`32805` (Input A/B?), `33250`/`33248`/`33249`, `32811`/`32812`/`32814`/`32815`/`32818`, `33245`–`33247`, `33256`/`33200`/`33131`/`33233`/`33230`/`33225`, `32844`/`32845`/`32847`/`33079`, `32851`–`32857`, `35460`–`35463`, `32858`, `33081`, `32887`–`32890`, `33074`/`33080`, `33107`/`33108`/`33112`, `32833`, `35427`, `33091`/`33166`/`33167`/`33241`, `34980`–`34996`, `35433`–`35456`, e os 8 itens `1` da toolbar 33251.
- **Ícone↔função:** as tiras RT_BITMAP são marcadores em branco; falta extrair e inspeccionar os 140 RT_ICON (próximo passo estático) e, em definitivo, a observação dinâmica.
- **.DHE:** sem amostra de ficheiro, sem estrutura de bytes, sem expansão do acrónimo.
- **Payload DHP (offset 160+):** registos u32 por descodificar; sem amostra DHP de referência.
- **.mft:** natureza dos blocos 40/91/141 e correspondência com as fontes .dhf.
- **Paletas:** regra exata A/B e reação do programa às 6 linhas corruptas.
- **93 diálogos sem título** (REA-05) e manuais de cabeça única (Adobe.PubSec) — em aberto desde REA-02/03.
- **Sem validação dinâmica:** nenhum fluxo foi observado em execução.

## 8. Próximo passo — P0/P1 (precisa de Windows licenciado e isolado)

| Prioridade | Tarefa | Critério de aceite |
|---|---|---|
| P0 | Inventário de formatos públicos DST/DSB e amostras DHP/DHA criadas com licença autorizada | Hashes e casos de teste sintéticos; nenhum dado de licença capturado |
| P1 | Validar em execução: desmarcar `Sound when Input Desgin` (diálogo 376) e confirmar o silêncio; identificar qual WAV toca ao introduzir pontos | Registo do antes/depois; sem modificação de controlos de licença |
| P1 | Confirmar as ligações funcionais e os comandos próprios por observação dinâmica (incl. `32793`/`32805` = Input A/B? e `33250`/`33248`/`33249`) | Arestas e comandos confirmados ou refutados por execução |
| P1 | Observar uma conversão DHA↔DHE e capturar um .DHE de amostra (com licença) | Amostra com hash; estrutura descrita |
| P2 | Extrair e inspeccionar os 140 RT_ICON como via estática para os ícones das toolbars | Ícones descritos por ID; ligação a botões registada ou refutada |
| P2 | Revisão independente das hipóteses de ligação e formatos | Separação de observações, inferências e desconhecidos; registar divergências |

**Bloqueio explícito:** P0/P1 não avançam sem um ambiente Windows com licença legítima do emCADPro (a pergunta foi feita ao utilizador em 01/01 e continua sem resposta). Sem isso, o REA fica no estado estático documentado aqui.

## 9. Notas de método (erros meus, corrigidos nesta sessão)

- **Parser de menus:** lia os títulos dos submenus sem o 1.º carácter porque assumia palavra de ID nos itens popup — corrigido (§1.1); os IDs dos itens normais não mudaram, o que valida a correção.
- **Parser de diálogos do exe (primeira versão):** copiei o teste de assinatura da `rea05_resources.py` (`sig == 0xFFFF and ver == 0x0001`) em vez do corrigido da `rea05_pass4.py` (`v0 == 0x0001 and v1 == 0xFFFF`). Resultado: 223/225 "ok" falsos (diálogos lidos como standard, com 0 controlos) e 2 falhas. Corrigido com o parser do pass4: **225/225 ok, 221 EX + 4 standard, 0 divergências de tamanho consumido.** Os diálogos 658 (`设置图层`) e 687 (`提前出珠`) foram os que denunciaram o erro.
- **Conversor de bitmaps:** verificado contra os bytes brutos — as tiras em branco são mesmo em branco no recurso (ex.: 4.896 bytes `0x77` na tira 133), não artefacto da conversão. A contagem de cores foi feita também no PNG gerado e nos bytes de píxeis, com o mesmo resultado.
- **Primeira versão do Anexo A** foi gerada com um comando de shell que comeu os IDs (interpolação de backticks) — regenerada com script Python (`rea06_anexos.py`) e verificada por leitura (`New — 57600`).

## 10. Ficheiros desta continuação (locais, não enviados)

- `~/workspace/emcadpro-rea/REA-06-comandos-dhe-e-auxiliares.md` — este documento
- `~/workspace/emcadpro-rea/rea06/rea06_analysis.json` — menus, toolbars, cruzamento de comandos (618), hits DHE, inventário aux, detalhe .mft/.mot/.pat, paletas
- `~/workspace/emcadpro-rea/rea06/exe_dialogs.json` — 225 diálogos do exe com parse corrigido (221 EX + 4 standard)
- `~/workspace/emcadpro-rea/rea06/exe_strings_rt.json` — 788 strings RT_STRING do exe
- `~/workspace/emcadpro-rea/rea06/bitmaps.json` + `rea06/bitmaps/*.png` — 443 bitmaps RT_BITMAP convertidos para PNG (160 English.dll + 283 exe)
- `~/workspace/emcadpro-rea/rea06/anexo_a_menu129_eng.md`, `rea06/anexo_b_menus_exe.md` — transcrições com IDs (também incluídas abaixo)
- `~/workspace/emcadpro-rea/scripts/rea06_analysis.py`, `rea06_bitmaps.py`, `rea06_anexos.py` — scripts desta sessão
## Anexo A — Menu 129 da English.dll com IDs de comando [Observado]

230 itens (inclui separadores com título vazio e 12 menus de topo). Gerado a partir do parse do recurso RT_MENU 129.

- **File(&F)** (submenu)
  - File(&F) > New(&N)	Ctrl+N — `57600`
  - File(&F) > Open(&O)...	Ctrl+O — `57601`
  - File(&F) > Close(&C) — `57602`
  - File(&F) > Save(&S)	Ctrl+S — `57603`
  - File(&F) > Save As(&A)... — `57604`
  - — (separador)
  - File(&F) > Design Properties... — `33141`
  - File(&F) > Print(&P)...	Ctrl+P — `57607`
  - File(&F) > Print Preview(&V) — `57609`
  - File(&F) > Print Setup(&R)... — `57606`
  - File(&F) > Capture Design Bitmap... — `33209`
  - File(&F) > Input Image By Camera  — `33231`
  - — (separador)
  - File(&F) > Recent Files — `57616`
  - — (separador)
  - File(&F) > Exit(&X) — `57665`
- **Edit(&E)** (submenu)
  - Edit(&E) > Undo	Ctrl+Z — `33067`
  - Edit(&E) > Redo	Ctrl+Y — `33068`
  - — (separador)
  - Edit(&E) > Cut	Ctrl+X — `57635`
  - Edit(&E) > Copy	Ctrl+C — `57634`
  - Edit(&E) > Paste	Ctrl+V — `57637`
  - **Edit(&E) > Paste Drawing** (submenu)
    - Edit(&E) > Paste Drawing > As Vector — `32939`
    - Edit(&E) > Paste Drawing > As Bitmap — `32940`
  - — (separador)
  - Edit(&E) > Duplicate	Ctrl+D — `33145`
  - Edit(&E) > Delete	Del — `33104`
  - — (separador)
  - **Edit(&E) > Resequence** (submenu)
    - Edit(&E) > Resequence > By Selects — `32947`
    - Edit(&E) > Resequence > By Color... — `32948`
  - Edit(&E) > Branching	I — `32944`
  - — (separador)
  - Edit(&E) > Select All	Ctrl+A — `33143`
  - Edit(&E) > Deselect All	X — `33144`
  - **Edit(&E) > Select By** (submenu)
    - Edit(&E) > Select By > Color — `32951`
    - Edit(&E) > Select By > Stitch Type... — `33176`
  - Edit(&E) > Selects On — `33174`
  - — (separador)
  - Edit(&E) > Process — `33244`
  - Edit(&E) > Colorways... — `33069`
  - — (separador)
  - Edit(&E) > Object Split — `33228`
  - Edit(&E) > Object Cut — `35457`
  - — (separador)
  - Edit(&E) > Mirror — `33234`
  - Edit(&E) > Mirror&Copy — `33235`
- **View(&V)** (submenu)
  - View(&V) > Measure	M — `33154`
  - — (separador)
  - **View(&V) > Show All** (submenu)
    - View(&V) > Show All > Design	O — `32899`
    - View(&V) > Show All > Selected Objects	Shift+O — `33171`
  - View(&V) > Previous View	V — `33172`
  - View(&V) > Pan	P — `33173`
  - View(&V) > Center Current Stitch	C — `33138`
  - View(&V) > Redraw	R — `33136`
  - View(&V) > Slow Redraw...	Shift+R — `33133`
  - — (separador)
  - View(&V) > Zoom Box	B — `32892`
  - View(&V) > Zoom — `33163`
  - View(&V) > Zoom 1:1	1 — `32893`
  - View(&V) > Zoom Factor...	F — `32897`
  - View(&V) > Zoom In 2X	Z — `32787`
  - View(&V) > Zoom Out 2X	Shift + Z — `32788`
  - — (separador)
  - View(&V) > Grid... — `32962`
  - View(&V) > Aim Grid	G — `33175`
  - — (separador)
  - View(&V) > View by Color... — `33178`
  - **View(&V) > View by Machine Function** (submenu)
    - View(&V) > View by Machine Function > Chain/Moss — `32966`
    - View(&V) > View by Machine Function > Stepp/Blatt — `32967`
    - View(&V) > View by Machine Function > Schiffli Needles In/Out — `32968`
  - — (separador)
  - View(&V) > Overview Window	Shift+V — `33130`
  - View(&V) > Stitch List	Shift + J — `32864`
  - View(&V) > Color/Object List	Shift + L — `32865`
  - View(&V) > Team List — `32970`
  - View(&V) > Letter Box — `32971`
  - View(&V) > Point and Stitch(TM)	Ctrl+I — `32972`
  - — (separador)
  - View(&V) > Toolbars(&T) — `32900`
  - View(&V) > Design Options... — `33061`
- **Insert** (submenu)
  - **Insert > Embroidery Object** (submenu)
    - Insert > Embroidery Object > Input A — `32784`
    - Insert > Embroidery Object > Input B — `32782`
    - Insert > Embroidery Object > Complex Fill — `32795`
    - Insert > Embroidery Object > Auto Applique — `33105`
    - Insert > Embroidery Object > Lettering...	A — `32796`
    - Insert > Embroidery Object > Input C — `32792`
    - Insert > Embroidery Object > Run — `32797`
    - Insert > Embroidery Object > Triple Run — `32798`
    - Insert > Embroidery Object > Motif Run — `32799`
    - Insert > Embroidery Object > Manual — `32802`
    - Insert > Embroidery Object > Triple Manual — `32800`
    - Insert > Embroidery Object > Circle — `32803`
    - Insert > Embroidery Object > Ring — `32804`
    - Insert > Embroidery Object > Star — `32989`
    - Insert > Embroidery Object > Template Design — `33255`
    - Insert > Embroidery Object > Outline — `32806`
  - — (separador)
  - **Insert > Embroidery File** (submenu)
    - Insert > Embroidery File > DOS Disk — `32990`
    - Insert > Embroidery File > Embroidery Disk — `32991`
  - Insert > Border... — `33207`
- **Stitch** (submenu)
  - Stitch > Generate Stitches	G — `33106`
  - **Stitch > Stitch Type** (submenu)
    - Stitch > Stitch Type > Satin — `32837`
    - Stitch > Stitch Type > Tatami — `32838`
    - Stitch > Stitch Type > Zigzag — `32839`
    - Stitch > Stitch Type > E Stitch — `32840`
    - Stitch > Stitch Type > Easy Loop — `33066`
    - Stitch > Stitch Type > Contour — `32843`
    - Stitch > Stitch Type > Program Split — `32841`
    - Stitch > Stitch Type > Motif Fill — `32842`
    - Stitch > Stitch Type > Coil — `33009`
    - Stitch > Stitch Type > Straight — `33010`
    - Stitch > Stitch Type > Perpendicular Fill — `33011`
    - Stitch > Stitch Type > Island Coil — `33012`
  - Stitch > Stitch Effects... — `33151`
  - — (separador)
  - Stitch > Define Style... — `33073`
  - Stitch > Apply Style... — `32997`
  - Stitch > Object Properties... — `32998`
  - Stitch > Apply Current Properties — `32999`
  - — (separador)
  - Stitch > Auto Start and End — `33071`
  - Stitch > Small Stitches... — `33070`
  - — (separador)
  - Stitch > Sequin Hit Detection — `33224`
  - Stitch > Adjust Sequin Fixd Thread... — `33232`
  - — (separador)
  - Stitch > Switch Object Start and End — `33238`
  - Stitch > Control Point to Line Point — `33236`
  - Stitch > Control Point to Curve Point — `33237`
  - — (separador)
  - Stitch > Photo to Stitches — `33260`
  - Stitch > Merge Overlapped Points of Drawing Vectors — `35424`
  - Stitch > Patch Convert Drawing Vectors — `35421`
  - Stitch > Resize Objects with no Regenerating Stitches — `35428`
- **Special** (submenu)
  - **Special > Motif** (submenu)
    - Special > Motif > Make... — `32906`
    - Special > Motif > Select... — `32907`
    - Special > Motif > Use — `32908`
  - Special > Make Program Split... — `32863`
  - Special > Make Sequin Fix Lines... — `33177`
  - **Special > Make Lines for** (submenu)
    - Special > Make Lines for > User Defined Split — `32862`
    - Special > Make Lines for > Sequin Texture — `33221`
  - Special > Make Border... — `33205`
  - Special > Make Sequin Pattern... — `35432`
  - — (separador)
  - Special > Alphabet — `33014`
  - — (separador)
  - Special > Stitch Angles — `33015`
  - — (separador)
  - Special > Design Repeat...	Shift+W — `33016`
  - — (separador)
  - Special > Options... — `33061`
- **Arrange** (submenu)
  - Arrange > Group	Ctrl+G — `32866`
  - Arrange > Ungroup	Ctrl+U — `32867`
  - — (separador)
  - Arrange > Lock	K — `32869`
  - Arrange > Unlock	Shift+K — `32870`
  - — (separador)
  - **Arrange > Align** (submenu)
    - Arrange > Align > Left — `33191`
    - Arrange > Align > Right — `33192`
    - Arrange > Align > Top — `33179`
    - Arrange > Align > Bottom — `33180`
    - Arrange > Align > Horizontal Center — `33181`
    - Arrange > Align > Vertical Center — `33183`
    - Arrange > Align > Center — `33184`
  - **Arrange > Make Same Size** (submenu)
    - Arrange > Make Same Size > Width — `33185`
    - Arrange > Make Same Size > Height — `33186`
    - Arrange > Make Same Size > Both — `33187`
  - **Arrange > Space Evenly** (submenu)
    - Arrange > Space Evenly > Across — `33189`
    - Arrange > Space Evenly > Down — `33190`
  - — (separador)
  - **Arrange > Shaping** (submenu)
    - Arrange > Shaping > Weld — `33040`
    - Arrange > Shaping > Intersect — `33041`
    - Arrange > Shaping > Exclude — `33042`
    - Arrange > Shaping > Front-Back — `33043`
    - Arrange > Shaping > Back-Front — `33044`
    - Arrange > Shaping > Flattern — `33045`
    - Arrange > Shaping > Divide — `33046`
    - Arrange > Shaping > Combine — `33047`
- **Image** (submenu)
  - Image > Insert Drawing File... — `33064`
- **Machine** (submenu)
  - Machine > Penetrations — `33051`
  - Machine > Borers — `33052`
  - Machine > Sequin Mode — `33053`
  - — (separador)
  - Machine > Set Color — `33054`
  - — (separador)
  - Machine > Stop — `33055`
  - Machine > Inset Function — `33072`
  - Machine > Clear Function — `33057`
  - Machine > Edit Function — `33058`
  - — (separador)
  - Machine > Select Mahine Format... — `33153`
  - Machine > Machien Fomrat Values... — `33063`
  - — (separador)
  - Machine > BIN Design Manage — `35412`
  - Machine > Send Design by Network — `33168`
- **Language** (submenu)
  - Language > Chinese — `33400`
  - Language > English — `33401`
- **Window(&W)** (submenu)
  - Window(&W) > New Window(&N) — `57648`
  - Window(&W) > Cascade(&C) — `57650`
  - Window(&W) > Tile Horizontally(&T) — `57651`
  - Window(&W) > Arrange Icons(&A) — `57649`
- **Help(&H)** (submenu)
  - Help(&H) > Online User Manual — `32961`
  - Help(&H) > Softwaer Update... — `33193`
  - Help(&H) > About emCAD(&A)... — `57664`
## Anexo B — Menus extra do menu 129 do emCADPro.exe (chinês) [Observado]

O menu 129 do exe tem 517 itens e 17 menus de topo. Os 5 menus que a REA-04 não encontrou no menu 129 da English.dll existem aqui, mais o menu 常用 (Common). Transcrição dos 6 ramos:

### 图形

- **图形** (submenu)
  - 图形 > 直线 — `32828`
  - 图形 > 自由线 — `32829`
  - 图形 > 闭合自由线 — `32830`
  - 图形 > 椭圆 — `32831`
  - 图形 > 矩形 — `32832`
  - 图形 > 多边形 — `35516`
  - 图形 > 螺旋 — `35495`
  - — (separador)
  - 图形 > 减色 — `32834`
  - 图形 > 平滑 — `32835`
  - 图形 > 智能识别 — `32836`
  - — (separador)
  - 图形 > 过滤曲线 — `62259`

### 显示

- **显示** (submenu)
  - 显示 > 3D显示 — `32877`
  - 显示 > 针迹 — `32876`
  - 显示 > 轮廓线 — `32878`
  - 显示 > 针迹点 — `32879`
  - — (separador)
  - 显示 > 连接线 — `32880`
  - 显示 > 功能码 — `32881`
  - — (separador)
  - 显示 > 网格线 — `32882`
  - 显示 > 重复显示 — `32883`
  - 显示 > 图形 — `32884`
  - 显示 > 图像 — `33132`
  - 显示 > 刻度尺 — `32891`
  - 显示 > 整个花样 — `32885`
  - — (separador)
  - 显示 > 序号 — `35693`
  - 显示 > 端点 — `35694`
  - — (separador)
  - 显示 > 反面颜色 — `35643`

### 变换

- **变换** (submenu)
  - 变换 > 水平镜像 — `33261`
  - 变换 > 垂直镜像 — `33262`
  - — (separador)
  - 变换 > 旋转180° — `35553`
  - 变换 > 逆时针旋转90° — `35552`
  - 变换 > 顺时针旋转90° — `35551`
  - 变换 > 逆时针旋转 — `62232`
  - 变换 > 顺时针旋转 — `62233`
  - 变换 > 逆时针旋转45° — `35556`
  - 变换 > 顺时针旋转45 — `35555`
  - — (separador)
  - 变换 > 移动... — `35644`
  - — (separador)
  - 变换 > 自动纠偏... — `35677`

### 运行

- **运行** (submenu)
  - 运行 > 运行到花样开始 — `32819`
  - 运行 > 运行到花样结束 — `33263`
  - 运行 > 前一对象 — `32820`
  - 运行 > 后一对象 — `33264`
  - 运行 > 前一段 — `32821`
  - 运行 > 后一段 — `33265`
  - 运行 > 前一颜色 — `32822`
  - 运行 > 后一颜色 — `33266`
  - 运行 > 前一功能码 — `32823`
  - 运行 > 后一功能码 — `33267`
  - 运行 > 前一剪线 — `32860`
  - 运行 > 后一剪线 — `33272`
  - 运行 > 前一金片开关 — `32861`
  - 运行 > 后一金片开关 — `33273`
  - 运行 > 前一个异常金片/珠子 — `34997`
  - 运行 > 下一个异常金片/珠子 — `34998`
  - — (separador)
  - 运行 > 前1000针 — `32824`
  - 运行 > 后1000针 — `33268`
  - 运行 > 前100针 — `32825`
  - 运行 > 后100针 — `33269`
  - 运行 > 前10针 — `32826`
  - 运行 > 后10针 — `33270`
  - 运行 > 前1针 — `32827`
  - 运行 > 后1针 — `33271`
  - — (separador)
  - 运行 > 运行到 — `35494`

### 其他

- **其他** (submenu)
  - **其他 > 主题花纹** (submenu)
    - 其他 > 主题花纹 > 制作... — `32906`
    - 其他 > 主题花纹 > 选择... — `32907`
    - 其他 > 主题花纹 > 使用... — `32908`
  - 其他 > 制作图案连续反复分割... — `32863`
  - 其他 > 制作金片固定线... — `33177`
  - **其他 > 制作线段** (submenu)
    - 其他 > 制作线段 > 用户定义分割线 — `32862`
    - 其他 > 制作线段 > 金片纹理 — `33221`
    - 其他 > 制作线段 > 取消分割标志 — `35668`
  - 其他 > 制作金片图案... — `35432`
  - 其他 > 制作光标图案... — `35521`
  - — (separador)
  - 其他 > 花样设计重复...	Shift+W — `33016`
  - — (separador)
  - 其他 > 选项... — `33061`
  - 其他 > 硬件设定... — `35732`
  - 其他 > 文件关联 — `35755`
  - 其他 > U盘输出 — `62240`
  - 其他 > 缩略图 — `35002`
  - — (separador)
  - 其他 > 修改管理员密码 — `62281`
  - 其他 > 修改厂家密码 — `62282`
  - 其他 > 修改管理密码 — `62333`
  - 其他 > 制作密码狗 — `62296`
  - 其他 > 板号授权管理 — `62312`
  - 其他 > 密码管理 — `62316`
  - 其他 > 板号输出 — `62313`
  - 其他 > 板号导入 — `62314`

### 常用

- **常用** (submenu)
  - 常用 > 矢量图形合并 — `35424`
  - 常用 > 矢量图批量转换 — `35421`
  - — (separador)
  - 常用 > 自动纠偏... — `35677`
  - 常用 > 延长 — `35663`
  - 常用 > 针迹方向 — `35669`
  - 常用 > 对象首尾交换 — `33238`
  - — (separador)
  - 常用 > 慢速重新显示 — `33133`
  - — (separador)
  - 常用 > 针迹清单 — `32864`
  - 常用 > 颜色/对象清单 — `32865`
  - — (separador)
  - 常用 > 测量 — `33154`
  - — (separador)
  - 常用 > 序号 — `35693`
  - 常用 > 端点 — `35694`
  - — (separador)
  - 常用 > 起始/停止位置设置 — `33071`
  - — (separador)
  - 常用 > 重叠缝 — `35709`
  - 常用 > 多重缝 — `35699`
  - — (separador)
  - 常用 > 按选择 — `32947`
  - 常用 > 按位置... — `35659`

