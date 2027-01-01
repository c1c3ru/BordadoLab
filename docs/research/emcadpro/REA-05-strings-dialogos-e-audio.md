# REA-05 — Strings, diálogos e áudio do emCADPro 2.10.0.7070

**Data:** 01/01/2027 · **Estado:** rascunho, não enviado ao Drive nem ao GitHub ·
**Base:** REA de 21/12/2026, REA-02, REA-03 e REA-04 (`~/workspace/emcadpro-rea/`) ·
**Escopo:** apenas análise estática dos ficheiros já extraídos do instalador. Nenhum binário foi executado, nenhum driver/certificado/registo foi instalado, nada do licenciamento HASP/Sentinel foi tocado, analisado para execução ou neutralizado. Os ficheiros `2-Key.exe`, `dongleext.exe` e `1 Test Mode Enable UAC Disable.exe` não foram executados nem analisados para execução. Os WAVs foram analisados apenas como ficheiros (formato, duração, amostras, espectro) — nenhum áudio foi reproduzido.

**Marcas de confiança:** [Observado] = lido diretamente do ficheiro/recurso; [Inferência] = deduzido da forma dos dados, sem prova de execução; [Desconhecido] = não determinável por via estática.

**Ferramentas:** pefile 2024.8.26 (`~/workspace/emcadpro-rea/venv/`), Python 3.12 + NumPy, `wave` (stdlib). Análise em sandbox (`run-sandboxed`), sem rede e sem execução do alvo. Scripts: `scripts/rea05_resources.py`, `rea05_pass2.py`, `rea05_pass3.py`, `rea05_pass4.py`, `rea05_pass5.py`.

## 1. Áudio — os 3 recursos WAVE da English.dll [Observado]

### 1.1 Identidade e formato

Os 3 recursos são do tipo de nome `WAVE` (não do tipo numérico 3 — esse é RT_ICON; ver §8). Todos são RIFF PCM sem compressão, só com os chunks `fmt ` e `data`, sem chunks extra.

| ID | Bytes | SHA-256 | Formato | Canais | Taxa | Duração | Amostras |
|---:|---:|---|---|---:|---:|---:|---:|
| 347 | 2.064 | `d2df342e642026f601f6fd637949e6d534fef33e0f12f6da6f883a92cd074505` | PCM 8-bit | 1 | 22.050 Hz | 0,0916 s | 2.020 |
| 348 | 1.944 | `a568c7fb5f51c3894f233288e98a62eca7ec0a095e1f8856008ea56560e839e8` | PCM 8-bit | 1 | 22.050 Hz | 0,0862 s | 1.900 |
| 352 | 18.060 | `3101645c0834fa00dec8f0299d3fc2d6873bfb643a029a623bc3a5bf2fe8d32b` | PCM 16-bit | 2 | 44.100 Hz | 0,1021 s | 4.504 |

Detalhe do chunk `fmt `: 347/348 — `audio_format 1, byte_rate 22050, block_align 1, bits 8`; 352 — `audio_format 1, byte_rate 176400, block_align 4, bits 16`.

### 1.2 Estatística das amostras (números, sem ouvir)

| ID | Pico | Pico (dBFS) | RMS | Cruzamentos de zero | Silêncio | Freq. dominante | Centroide espectral |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 347 | 64 / 128 | −6,0 | 15,8 | 96 | 61,9% das amostras a <2 do centro | 1.604,6 Hz | 1.425,4 Hz |
| 348 | 86 / 128 | −3,5 | 27,8 | 46 | 58,9% a <2 do centro | 696,3 Hz | 1.048,2 Hz |
| 352 (canal esq.) | 32.767 / 32.768 | 0,0 | 17.401,9 | 105 | 0,2% a <100 do zero | 1.703,7 Hz | 2.970,2 Hz |
| 352 (canal dir.) | 32.767 / 32.768 | 0,0 | 17.332,2 | — | — | 1.703,7 Hz | 2.960,2 Hz |

Notas: 347/348 são 8-bit sem sinal (centro 128) — o pico/RMS são desvios ao centro. O 352 tem os canais quase idênticos (correlação L/R 1,0; |L−R| máx. 199) mas **não** é mono duplicado. Os 3 duram ~0,09–0,10 s — todos têm comprimento de som de interface, nenhum é um som longo.

**Correção à REA-04:** a REA-04 registou para o 352 uma dominante de 851,8 Hz e RMS 17.367,1 — esses valores tratavam o estéreo entrelaçado como se fosse um só canal mono e estão errados. Os valores corretos, por canal, são 1.703,7 Hz e RMS 17.401,9 (esq.) / 17.332,2 (dir.).

### 1.3 Comparação entre os 3 — qual é o clique? [Desconhecido]

- 347 e 348 são sons diferentes entre si [Observado]: frequências dominantes distintas (1.604,6 Hz vs 696,3 Hz), picos e RMS distintos, durações distintas.
- 347/348 são baixos e maioritariamente próximos do silêncio (59–62% das amostras quase no centro) — perfil compatível com um clique curto de interface [Inferência].
- 352 é alto e contínuo (pico à escala total, 0,2% de silêncio, estéreo 44,1 kHz) — perfil mais de alerta/sinal do que de clique [Inferência].
- **Nenhuma ligação textual existe:** nas strings do exe não há nenhuma referência a `347`, `348`, `352` nem a nomes `.wav`; o único elo é o import `PlaySoundW` (WINMM) no exe (REA-02 §2.2) e a presença dos recursos. Os IDs são constantes numéricas no código, não strings — por via estática não se determina qual dos 3 é o som de clique nem quando cada um toca [Desconhecido].

### 1.4 O exe tem os mesmos 3 WAVs [Observado]

O `emCADPro.exe` também contém 3 recursos WAVE com os **mesmos IDs e os mesmos SHA-256** (347 `d2df342e…`, 348 `a568c7fb…`, 352 `3101645c…`, mesmos tamanhos e formatos). Os sons estão embutidos nos dois binários. O exe tem ainda o seu próprio conjunto de recursos (225 diálogos, 32× tipo 240, 31× tipo 241, 7 menus, 283 bitmaps) — 83 IDs de diálogo do exe não existem na English.dll. A English.dll é a camada de recursos em inglês, não a totalidade da interface.

### 1.5 Como se desliga o som do clique — encontrado [Observado]

A resposta está no **diálogo 376, `General`**, controlo **1038, checkbox `#atom128` (BUTTON), texto `Sound when Input Desgin` [sic], em [17, 121, 120, 10]** (ver §3.2). É uma opção da página General das opções do programa. Desmarcá-la deve silenciar o som ao introduzir pontos — mas isto é [Inferência]: o comportamento em execução não foi observado, e o caminho de menu que abre este diálogo é [Desconhecido] por via estática (não há nenhuma string de menu que o identifique; o mais provável é ser a página General do diálogo de opções, mas não está provado).

Corroboração [Inferência]: os dois ficheiros `.TPL` trazem `playSound="1"` em `/Template/Default/Options/SysProperty` (REA-03 §2.8) — o valor persistido dessa opção. `Normal.TPL` e `Factory.TPL` têm ambos `playSound="1"`.

## 2. Strings do emCADPro.exe [Observado]

Extração: ASCII (`[ -~]{4,}`) e UTF-16LE, ficheiro de 14.782.464 bytes. Totais brutos: **178.443 ocorrências ASCII, 1.716 UTF-16LE** — a maioria é ruído do `.text`/`.rdata` ofuscado/empacotado (fragmentos, nomes decorados, lixo binário legível). Os agrupamentos abaixo contam ocorrências únicas nas duas codificações juntas; as amostras mostram que quase tudo o que é legível são nomes de API e literais de formato.

| Tema | Únicos | Amostra legível |
|---|---|---:|
| DHP | 5 | `.DHP` (o resto é ruído) |
| DST | 3 | `.DST` |
| DSB | 4 | `.DSB`, `DSBN:` |
| DHA | 5 | `DHA>DHE`, `DHE->DHA` |
| Input A / B / C | 0 / 0 / 0 | — |
| Complex Fill(ing) | 0 | — |
| Tatami / Satin / Sequin / Star | 0 / 0 / 0 / 0 | — |
| WAV / som | 3 | `PlaySoundW`, `WAVE`, `WAVEfmt ` |
| Erro / mensagem | 4 | `!This program cannot be run in DOS mode.`, `%An invalid parameter was encountered.`, `GetLastError`, `SetErrorMode` |
| Ficheiro | 28 | `Save changes to %1?`, `Image File(*.bmp;*.jpg;*.jpeg;*.png;*.wmf;*.emf)|*.bmp;*.jpg;*.jpeg;*.png;*.wmf;*.emf||`, nomes de API (`CreateFileA`, `ReadFile`, `GetFileTitleW`, …) |
| Licenciamento (só presença de texto) | 1 | `hasp_windows_107479.dll` (nome de import, não texto de interface) |

**Conclusões:**

- **Todo o texto de interface vive na English.dll, não no exe** [Inferência com evidência forte]: Input A/B/C, Complex Fill, Tatami, Satin, Sequin e Star têm **0 ocorrências** nas strings do exe — e todos existem como menus/diálogos/strings na English.dll (REA-04 §4). O exe só guarda literais de formato (`.DHP`, `.DST`, `.DSB`, `DHA>DHE`, `DHE->DHA`) e mensagens genéricas.
- `DHA>DHE` / `DHE->DHA` [Observado]: o exe contém os dois sentidos de uma conversão DHA↔DHE. O formato `.DHE` não aparece no manual extraído nem nos recursos da English.dll — é um formato (ou passo intermédio) por identificar [Desconhecido].
- Licenciamento: a única ocorrência é o nome da DLL de import; **não há nenhum texto de interface sobre licença, ativação, registo ou dongle nas strings do exe** [Observado]. Nada mais foi procurado sobre licenciamento — fora do escopo, como nas sessões anteriores.
- Não há referências `IDR_*` nas strings do exe [Observado].

## 3. Diálogos da English.dll — 200/200 com parse completo [Observado]

Todos os 200 diálogos são **DLGTEMPLATEEX** (196) exceto 4 standard (IDs 30721–30734, um deles com título chinês `新建` = "Novo"). Totais: **4.160 controlos**; 93 diálogos sem título (páginas filhas / sem título próprio).

Classes de controlo (átomos Win32: 128=BUTTON, 129=EDIT, 130=STATIC, 131=LISTBOX, 132=SCROLLBAR, 133=COMBOBOX):

| Classe | N.º |
|---|---:|
| `#atom130` (STATIC) | 1.869 |
| `#atom128` (BUTTON) | 889 |
| `#atom129` (EDIT) | 874 |
| `msctls_updown32` (spin) | 362 |
| `#atom133` (COMBOBOX) | 123 |
| `SysListView32` | 25 |
| `#atom131` (LISTBOX) | 10 |
| `ComboBoxEx32` | 5 |
| `msctls_trackbar32` | 2 |
| `SysTabControl32` | 1 |

Fontes: 188 diálogos `8pt MS Shell Dlg`, 4 `8pt MS Shell Dlg` (sem peso), 3 `9pt MS Shell Dlg`, 3 `9pt 宋体` (SimSun — chinês), 1 `9pt w400 cs134 MS Shell Dlg`, 1 `8pt w0 MS Shell Dlg`. Maiores diálogos: 2614 `Sequin Fill` (101 controlos), 379 `Jagged Edge` (90), 444 `Start/End Setting` (88), 410 `Process` (81), 241 `Auto Applique` (75). Quatro diálogos têm 0 controlos (243, 460, 485, 30734).

### 3.1 Diálogos focados — controlos transcritos

**140 `Complex Fill`** — 311×188, fonte 9pt, 11 controlos [Observado]:

| ID | Classe | Rótulo | Retângulo |
|---:|---|---|---|
| 1017 | EDIT | — | 90, 52, 34×14 |
| 1020 | spin | `Spin1` | 121, 52, 10×14 |
| 1015 | EDIT | — | 90, 74, 34×14 |
| 1019 | spin | `Spin1` | 121, 74, 10×14 |
| — | GROUP `Fill Stitch` | `Fill Stitch` | 17, 22, 291×103 |
| — | STATIC | `Overlapping Rows` | 35, 53, 51×18 |
| — | STATIC | `Angle` | 35, 77, 37×13 |
| 1016 | EDIT | — | 90, 95, 34×14 |
| 1720 | spin | — | 121, 95, 10×14 |
| — | STATIC | `Offset` | 35, 98, 37×13 |
| — | STATIC | `mm` | 127, 96, 14×13 |

Lê-se: 3 campos numéricos com spin (1017/1015/1016) sob os rótulos Overlapping Rows, Angle e Offset — o diálogo de propriedades do preenchimento complexo, não um seletor de método. O método em si escolhe-se no menu `Insert > Complex Fill`.

**139 `Input C Property`** — 311×188, 33 controlos [Observado]: campos `Column Width:`, `Cornet Fraction:` (sic), `Round Sharp Corners`, `Direction:`, `Input Side` (Center / Offset), `Side1`, `Side2`, e 4 botões de direção sem rótulo (IDs 1518–1521). Os controlos 1013–1024 são pares EDIT+spin; dois STATIC contêm `#atom140` / `#atom141` (ícones, não texto).

**307 `DST、DSB File Open Options`** — 242×170, 12 controlos [Observado]: campo numérico 1351 + rótulo `Jump Stitches To Trim`, checkboxes `Trim Stitch As New Object` (1352), `Trim Stitch Or The Distance As New Object` (1353), `Identify Contour` (1354), `Identify Manual Stitch` (1355), `Sequin Switch As New Object` (1702), botões OK (1) / Cancel (2). É o diálogo de importação DST/DSB — prova de que a abertura DST/DSB identifica contornos e pontos manuais [Inferência a partir dos rótulos].

**320 `Fill Stitch`** — 308×241, **1 único controlo** [Observado]: um STATIC (ID 1383) a cobrir todo o diálogo (7, 7, 294×227), sem texto. Provavelmente uma área de desenho próprio ou um contentor — [Desconhecido].

**241 `Auto Applique`** — 329×217, 75 controlos [Observado]: três grupos — `Guide Run`, `Track`, `Cover` — cada um com Stitch Length, Offset, X/Y, Frame Out (With Stop / With Color Change / None), Spacing, Count e `Stitch Type:` com combo 1026 (ver §4 — é a combo inicializada pelo tipo 240 com `None`, `Satin`, …).

### 3.2 Diálogo 376 `General` — onde se desliga o som [Observado]

45 controlos, 315×254. Secções: `Save Options` (Auto Save Design Every + minutos, Save Picture Of Design), `Show Values` (Relative / Absolute, Accumulative Stitch Count, Run Small Stitch Filter On, Cross Cursor, Always Check Design Integrity, Show Design Source, **`Sound when Input Desgin` (controlo 1038, checkbox)**, Change Stitch When Squin Change [sic], Reserve Sequin Changed, Shape Closed Process), `Paste` (Object Property Position, Shift Pasted Object, Center/Start at Current Stitch, Append to Tail of Copied Objects, Offset X/Y), `Input Style` (Normal / Continuous Replace / Continuous Add), `Toolbar Icon (Must Restart App)` (Small / Large Icon), `Horizontal/Vertical Copy`, `Right Mouse Drag Copy`. É a página General das opções — ver §1.5.

### 3.3 Diálogo 458 `Wave` — não é áudio [Observado]

7 controlos, título `Wave`, com as opções `Florentine`, `Liquid`, `Normal`, `Max` (duas vezes). É o padrão de preenchimento "onda" (efeito Wave do manual) — **não tem relação com os recursos WAVE de áudio**. A coincidência de nomes é armadilha: quem procurar o som por "Wave" encontra este diálogo de ponto.

## 4. Tipos de recurso 240 e 241 — identificados [Observado]

### 4.1 Tipo 240 = DLGINIT (dados de inicialização de diálogo, MFC)

**29 recursos, 3.077 bytes, 206 registos, todos com parse completo.** Estrutura empírica, verificada em 29/29 recursos com 0 bytes por consumir (terminador `WORD 0x0000`):

```
repetir: u16 A, u16 1027, u16 len, u16 0, dados[len]   (sem alinhamento)
terminar: u16 0x0000
```

- **A = ID do controlo** [Inferência com verificação cruzada]: o recurso 241 tem A=1026 em todos os registos, e o diálogo 241 tem uma combo box com ID 1026 (`Stitch Type:`); o recurso 374 tem A ∈ {205, 1132, 1133}, exatamente as 3 combo boxes do diálogo 374 (`Grid`); o recurso 200 tem A=1086, a combo `Stitch Type:` do diálogo 200. O ID do recurso é o ID do diálogo.
- **2.ª palavra sempre 1027, 4.ª palavra sempre 0** — semântica [Desconhecido]. A estrutura é compatível com DLGINIT do MFC (tipo 240), mas a ordem dos campos não coincide com a tripla documentada (id, mensagem, comprimento) — por isso regista-se a estrutura observada e não se afirma o mapeamento dos campos.
- **Conteúdo dos registos:** 184 com texto ASCII, 22 com texto GBK (chinês, 2–4 carateres). São os itens das combo boxes.

Textos ASCII únicos (113, lista completa em `rea05/rea05_analysis.json` + pass3): valores numéricos e de opção — `None`, `Satin`, `Run`, `Zigzag`, `E Stitch`, `Circle`, `Rect`, `Center`, `Left`, `Right`, `Top Left/Middle/Right`, `Down Left/Middle/Right`, `Middle Left/Right`, `Clockwise Arc/Circle`, `Unti-Clockwise Arc/Circle` [sic], `Bmp Files(*.bmp)`, `Jpeg Files(*.jpg)`, `2-Holes` … `5-Holes`, `Always Tie In/Off`, `Tie In/Off If`, `From Up To Down`, `From Down To Up`, `Fixed/Free Baseline`, `Fixed/Free Vertical Baseline`, `Connector After/Inside Object`, `Inner`, `Outter` [sic], `Any Shape`, `Beside Start`, `CX8`, `XX6`, `XX9`, `A`–`E`, `0`, `1`, `2`, … `315`, `0.17`–`25.00`, `10-10` … `25-25`, `180`, `270`, `90`, `45`, `135`, `225`.

Textos GBK (22 registos, descodificados com o codec GBK; Big5 dá lixo, o que confirma GBK/GB2312) — itens de combo em chinês:

| Recurso | A | Textos |
|---|---|---|
| 360, 365 | 1054 | 代码 (código), 商标 (marca), 说明 (descrição), 粗细 (espessura), 图表 (gráfico/tabela) |
| 374 | 205 | 沿X和Y (ao longo de X e Y), 沿X方向 (direção X), 沿Y方向 (direção Y) |
| 375 | 1143 | 中心 (centro), 中间 (meio), 拐角 (canto) |
| 445 | 1363 | 从外向里 (de fora para dentro), 从里向外 (de dentro para fora) |
| 447 | 1392 | 细 (fino), 正常的 (normal), 粗 (grosso) |
| 447 | 204 | 拐角 (canto), 上方 (acima) |

Isto prova que as opções de várias combo boxes só existem em chinês nos recursos — a camada inglesa não as traduziu [Inferência]. Para o BordadoLab, estes são os domínios de valores dos controlos correspondentes (direção, espessura, posição, sentido do preenchimento).

### 4.2 Tipo 241 = TOOLBAR (barras de ferramentas, MFC)

**21 recursos, 646 bytes, 239 itens, 8 separadores (ID 0), todos com parse completo.** Formato: `u16 versão=1, u16 largura, u16 altura, u16 n_itens, n_itens × u16 id_comando`. Larguras/alturas: 16×15, 16×16, 24×24. IDs dos recursos: 128, 133, 143, 147, 150, 153, 154, 190, 192, 195, 239, 271–275, 605, 700–702, 33251.

IDs de comando: mistura de IDs standard MFC (0xE100+) e IDs próprios (32787–33250). Mapeados com confiança (standard MFC + cruzamento com a tabela de aceleradores, §5): 57600 New, 57601 Open, 57603 Save, 57607 Print, 57634 Copy, 57635 Cut, 57637 Paste, 57664 About; 33067 Undo, 33068 Redo (via aceleradores Ctrl+Z / Ctrl+Y). Os restantes IDs (ex. 32807–32838, 33100–33250) são comandos próprios — o seu significado só se confirma por execução ou por cruzamento com os menus [Desconhecido].

## 5. Aceleradores (tipo 9) — 2 tabelas [Observado]

Tabela **128: 63 entradas**; tabela **30997: 3 entradas** (teclas `"` / `!` / Esc, comandos 58114/58115/58112). Formato ACCEL de 8 bytes: `fVirt, key, cmd`. Flags: `0x01` VIRTKEY, `0x02` NOINVERT, `0x04` SHIFT, `0x08` CONTROL, `0x10` ALT, `0x80` último.

Cruzamentos verificados:

| Tecla | Comando | Confirmação |
|---|---|---|
| Ctrl+Z / Ctrl+Y | 33067 / 33068 | Undo / Redo [Inferência — standard] |
| Ctrl+N / O / S / P | 57600 / 57601 / 57603 / 57607 | New / Open / Save / Print (MFC standard) [Observado] |
| Ctrl+C / X / V | 57634 / 57635 / 57637 | Copy / Cut / Paste (MFC standard) [Observado] |
| Shift+M / Shift+I / Shift+N | 32838 / 32837 / 32797 | **Consistente com o manual (Apêndice 1: Tatami / Satin / Run)** [Inferência] — a tabela tem as 3 combinações, mas a ligação comando→função não está provada estaticamente |
| U (sem modificador) | 33100 | Consistente com o manual (Auto Underlay) [Inferência] |
| Ctrl+U | 32867 | Comando distinto do U simples [Observado] |

Os IDs de comando dos aceleradores (32787–33250) sobrepõem-se aos das toolbars (§4.2) — as duas tabelas referem-se aos mesmos comandos [Observado]. A tabela de aceleradores **não** contém atalho para "preencher" nem para Complex Fill [Observado] — coerente com o manual (REA-03 §2.5).

## 6. O que mudou face às sessões anteriores

| # | Mudança |
|---|---|
| 1 | **Som do clique resolvido ao nível da interface:** checkbox `Sound when Input Desgin`, diálogo 376 `General`, controlo 1038 — era a pergunta em aberto desde 30/12. O caminho de menu continua [Desconhecido]; o comportamento em execução também. |
| 2 | **WAVs caracterizados como ficheiros:** 347/348 cliques curtos 8-bit 22 kHz (~0,09 s, maioritariamente silêncio); 352 som alto estéreo 44,1 kHz 16-bit (~0,10 s, pico à escala total). Qual toca quando é [Desconhecido]. |
| 3 | **WAVs duplicados no exe:** os mesmos 3 sons, mesmos IDs e SHA-256, estão embutidos no `emCADPro.exe` e na `English.dll`. |
| 4 | **Tipo 240 identificado como DLGINIT** (estrutura empírica 29/29, A = ID da combo, itens ASCII + GBK). Tipo 241 identificado como TOOLBAR (21/21, 239 itens). |
| 5 | **Diálogos com parse completo:** 200/200 (196 DLGTEMPLATEEX + 4 standard), 4.160 controlos; inventário dos diálogos 139/140/307/320/241/376/458. |
| 6 | **Aceleradores extraídos:** 63 + 3 entradas; Shift+M/I/N e U existem na tabela, consistentes com o manual. |
| 7 | **Correção à REA-04:** a dominante do WAV 352 é 1.703,7 Hz por canal (não 851,8 Hz — artefacto de tratar o estéreo como mono). |
| 8 | **Diálogo 458 `Wave` não é áudio:** é o padrão de preenchimento onda (Florentine/Liquid). |
| 9 | **Nada contradiz as sessões anteriores.** Nenhum hash, contagem ou estado verificado divergiu; as strings do exe confirmam que o texto de interface vive na English.dll. |

## 7. O que continua incompleto

- **Qual WAV é o clique** e quando toca cada um (347/348/352); o caminho de menu até ao diálogo 376; se desmarcar `Sound when Input Desgin` silencia o som na 2.10.0.7070.
- **Semântica das palavras 2 e 4 do tipo 240** (1027 constante, 0 constante) e a mensagem exata usada para carregar as combos.
- **Significado dos comandos próprios** (32787–33250) das toolbars e aceleradores — só por execução ou por cruzamento fino com os menus.
- **Formato `.DHE`** (strings `DHA>DHE`, `DHE->DHA` no exe) — não documentado no manual nem nos recursos.
- **93 diálogos sem título** — a que janelas/páginas pertencem [Desconhecido].
- **Formatos auxiliares, classe A/B das paletas, manuais de cabeça única** — em aberto desde REA-02/03.
- **Sem validação dinâmica:** nenhum fluxo foi observado em execução.

## 8. Próximo passo — P0/P1 (precisa de Windows licenciado e isolado)

| Prioridade | Tarefa | Critério de aceite |
|---|---|---|
| P0 | Inventário de formatos públicos DST/DSB e amostras DHP/DHA criadas com licença autorizada | Hashes e casos de teste sintéticos; nenhum dado de licença capturado |
| P1 | Validar em execução: desmarcar `Sound when Input Desgin` (diálogo 376) e confirmar o silêncio; identificar qual WAV toca ao introduzir pontos | Registo do antes/depois; sem modificação de controlos de licença |
| P1 | Confirmar as ligações funcionais e os comandos próprios por observação dinâmica | Arestas e comandos confirmados ou refutados por execução |
| P2 | Revisão independente das hipóteses de ligação e formatos | Separação de observações, inferências e desconhecidos; registar divergências |

**Bloqueio explícito:** P0/P1 não avançam sem um ambiente Windows com licença legítima do emCADPro (a pergunta foi feita ao utilizador em 01/01 e continua sem resposta). Sem isso, o REA fica no estado estático documentado aqui.

## 9. Notas de método (erros meus, corrigidos nesta sessão)

- O script da REA-04 classificou bitmaps como "wave" porque o tipo 3 é RT_ICON, não WAVE. Só os 3 recursos de tipo `WAVE` com cabeçalho RIFF são áudio — verificado aqui por tipo e por SHA.
- A primeira versão do parser de imports/strings desta sessão não tratou WAVs 8-bit (só 16-bit) — corrigido no passo 2, com estatística para os dois formatos.
- O parser do tipo 240 falhou primeiro por assumir alinhamento WORD entre registos (os registos são contíguos) e por ler o 3.º campo como mensagem em vez de comprimento — corrigido no passo 3: 29/29 com 0 bytes por consumir.
- O parser de diálogos do passo 3 tinha `off += 18` num struct de controlo EX de 12 bytes (6 bytes a mais por controlo) e lia `sig/ver` pela ordem trocada — corrigido no passo 4: 200/200, 196 EX + 4 standard.
- O parser de aceleradores usou primeiro o formato `<HHHI` (10 bytes) em vez do ACCEL de 8 bytes (`<BBHHH`) — corrigido no passo 5.

## 10. Ficheiros desta continuação (locais, não enviados)

- `~/workspace/emcadpro-rea/REA-05-strings-dialogos-e-audio.md` — este documento
- `~/workspace/emcadpro-rea/rea05/wav_347.wav`, `wav_348.wav`, `wav_352.wav` — WAVs extraídos da English.dll (byte-idênticos aos do exe)
- `~/workspace/emcadpro-rea/rea05/rea05_analysis.json` — inventário de recursos, WAVs, tipo 240/241, diálogos, grupos de strings do exe
- `~/workspace/emcadpro-rea/rea05/rea05_dialogs.json` — 200 diálogos com controlos + IDs de diálogo do exe
- `~/workspace/emcadpro-rea/rea05/rea05_pass2.json`, `rea05_pass3.json`, `rea05_pass5.json` — WAVs detalhados, tipo 240 corrigido, aceleradores
- `~/workspace/emcadpro-rea/rea05/exe_ascii_strings.txt`, `exe_utf16_strings.txt` — strings extraídas do exe
- `~/workspace/emcadpro-rea/scripts/rea05_resources.py`, `rea05_pass2.py`, `rea05_pass3.py`, `rea05_pass4.py`, `rea05_pass5.py` — scripts desta sessão

## Anexo A — Diálogos com título (107 de 200, verificados pelo parse do template)

ID — título — nº de controlos. Os restantes 93 não têm título no template: 189, 200, 203, 218, 220, 305, 306, 350, 351, 352, 353, 354, 355, 356, 357, 358, 369, 370, 371, 391, 400, 442, 454, 455, 456, 457, 460, 461, 462, 463, 464, 465, 466, 467, 468, 469, 470, 471, 472, 473, 474, 475, 476, 477, 478, 479, 480, 481, 482, 483, 484, 485, 487, 488, 489, 490, 491, 493, 494, 495, 496, 497, 498, 499, 500, 501, 502, 503, 504, 505, 506, 507, 508, 509, 510, 511, 512, 513, 514, 516, 517, 518, 519, 555, 556, 557, 558, 559, 575, 2616, 30722, 30723, 30734.

| ID | Título | N.º | ID | Título | N.º | ID | Título | N.º |
|---:|---|---:|---:|---|---:|---:|---|---:|
| 100 | About emCAD | 6 | 139 | Input C Property | 33 | 140 | Complex Fill | 11 |
| 174 | Make Pattern | 4 | 182 | Stitch List | 3 | 201 | Make Motif | 8 |
| 202 | New Motif Set | 4 | 217 | Display Function | 4 | 219 | Select Color | 8 |
| 224 | Toolbars | 27 | 241 | Auto Applique | 75 | 243 | OverView Window | 0 |
| 244 | Slow Redraw | 8 | 251 | Show Stitches | 20 | 270 | Align and Arrange | 7 |
| 271 | Select Machine Format | 25 | 304 | Print Options | 33 | 307 | DST、DSB File Open Options | 12 |
| 308 | Send File | 5 | 319 | Move Stitch | 9 | 320 | Fill Stitch | 1 |
| 331 | Save Border | 4 | 334 | Select Border | 29 | 335 | New Thread Table | 4 |
| 336 | Capture design bitmap | 10 | 346 | Select by Stitch | 3 | 359 | Information | 48 |
| 360 | Colorways | 23 | 361 | Stop Sequence | 5 | 362 | Summary | 12 |
| 363 | Edit Thread | 14 | 364 | New Colorway | 6 | 365 | Modify Thread Chart | 18 |
| 366 | Connectors | 41 | 367 | Lettering | 26 | 368 | Embroidery | 5 |
| 372 | View Design | 20 | 373 | View Drawing | 6 | 374 | Grid | 14 |
| 375 | Auto Scroll | 8 | 376 | General | 45 | 377 | Repeat | 20 |
| 378 | Auto Underlay | 34 | 379 | Jagged Edge | 90 | 380 | Accordion | 19 |
| 381 | Auto Jump | 14 | 382 | General | 34 | 383 | Standard | 21 |
| 384 | Advanced | 22 | 385 | Others | 11 | 386 | Flexible Split | 39 |
| 387 | Smart Corners | 23 | 388 | Shortening | 56 | 389 | Auto Spacing | 66 |
| 390 | Select Motif | 8 | 392 | Image | 4 | 393 | Small Stitches | 8 |
| 394 | Auto Start and End | 21 | 395 | Insert Function | 14 | 396 | Organize Styles | 10 |
| 397 | New Object Style | 7 | 398 | Organize Favorites | 8 | 399 | Use Object Style | 4 |
| 401 | Sequin Config | 16 | 402 | MultiSequin Rule | 3 | 403 | Move Objects | 8 |
| 404 | Frame、Head、Speed | 27 | 405 | Needle | 6 | 406 | Needle of Looping Head | 4 |
| 407 | Sequence | 18 | 408 | Layout | 56 | 409 | Decrease Color | 13 |
| 410 | Process | 81 | 437 | Select Pattern | 3 | 441 | Zoom Fracor | 5 |
| 444 | Start/End Setting | 88 | 445 | Input Outline | 14 | 446 | Offset List | 44 |
| 447 | TrueView Options | 8 | 448 | Select By Color | 3 | 449 | Outline Stitch | 1 |
| 450 | Copy | 10 | 451 | Drawing Object | 20 | 452 | Rename Thread Table | 6 |
| 453 | Rename ColorWay | 6 | 458 | Wave | 7 | 459 | Sequin Conversion | 7 |
| 486 | Machine Type Detail | 27 | 520 | Preview | 3 | 570 | Show pattern | 1 |
| 576 | Insert Function | 10 | 577 | Edit Stitch Flag | 4 | 578 | Edit Stitch Speed | 5 |
| 579 | Back Tack | 38 | 580 | Multi/Offset Sewing | 25 | 587 | Convert Drawings | 17 |
| 608 | Insert Offset Object | 37 | 619 | Stippling | 10 | 622 | Photo Stitch | 6 |
| 1658 | Information | 48 | 1660 | Toolbar | 27 | 2612 | Setting of Print Parameters  | 10 |
| 2613 | Resize Objects | 26 | 2614 | Sequin Fill | 101 | 2617 | Motif | 31 |

Nota: a lista completa, com todos os controlos de cada diálogo, está em `rea05/rea05_dialogs.json`. Os títulos acima são os títulos do template (não as primeiras strings do recurso — por isso o 218, por exemplo, figura como sem título, embora contenha a string `Stitch Length:`).
