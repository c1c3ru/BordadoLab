# REA-08 — .mft, DLGINIT e paletas A/B do emCADPro 2.10.0.7070

**Data:** 01/01/2027 · **Estado:** rascunho, não enviado ao Drive nem ao GitHub ·
**Base:** REA de 21/12/2026, REA-02, REA-03, REA-04, REA-05 e REA-06 (`~/workspace/emcadpro-rea/`) ·
**Escopo:** apenas análise estática dos ficheiros já extraídos do instalador. Nenhum binário foi executado, nenhum driver/certificado/registo foi instalado, nada do licenciamento HASP/Sentinel foi tocado, analisado para execução ou neutralizado. Os ficheiros `2-Key.exe`, `dongleext.exe` e `1 Test Mode Enable UAC Disable.exe` não foram executados nem analisados para execução. Os manuais de cabeça única (Adobe.PubSec) continuam por ler — nenhuma proteção foi removida. Não se tocou nos temas da REA-07 (ícones, payload DHP, diálogos sem título).

**Marcas de confiança:** [Observado] = lido diretamente do ficheiro/recurso; [Inferência] = deduzido da forma dos dados, sem prova de execução; [Desconhecido] = não determinável por via estática.

**Ferramentas:** pefile 2024.8.26 (`~/workspace/emcadpro-rea/venv/`), Python 3.12. Análise em sandbox (`run-sandboxed`), sem rede e sem execução do alvo. Scripts: `scripts/rea08_analysis.py`, `scripts/rea08_pass2.py`.

## Resumo — o que esta sessão resolveu

| # | Achado |
|---|---|
| 1 | **.mft NÃO é tabela de métricas de fontes — é ficheiro de configuração de máquina.** Os 3 "blocos" são texto UTF-16LE legível em chinês: os 7 ficheiros descrevem 7 modelos de máquina Dahao (XX6 e CX9). A hipótese da REA-06 (7 .mft ↔ 7 .dhf) fica **refutada**: os .mft falam de máquinas, os .dhf são fontes; o 7↔7 é coincidência. |
| 2 | **DLGINIT resolvido por completo:** a palavra 2 (`1027` = `0x0403`) é `WIN16_CB_ADDSTRING` e as palavras 3–4 são o DWORD do comprimento (baixo = `len`, alto = `0`). Confirmado pela Technical Note 24 do MFC e pelo código `ExecuteDlgInit` (MFC/ATL). Todos os 483 registos dos dois binários usam `0x0403`; nenhum usa `0x0401` (listbox) ou `0x1234` (ComboBoxEx). |
| 3 | **Cruzamento DLGINIT × combos:** English.dll 22/29 recursos com A exatamente igual às combos do diálogo; exe 15/32. As divergências seguem sempre o mesmo padrão — o diálogo tem uma combo extra sem itens DLGINIT (no exe, em 10 dos 17 casos é a `1026` `Stitch Type:`), ou seja, preenchida em execução. 55 diálogos ENG e 61 EXE têm combos sem qualquer recurso DLGINIT. |
| 4 | **Regra A/B das paletas, formulada:** classe = tipo de linha pela **espessura**. A = linha standard 40wt (e mais finas/especiais); B = linha substancialmente mais grossa que 40wt. 6 dos 7 catálogos B confirmados como grossos por fontes externas (12wt lã ×3, 30wt, floss, 600D rayon); o 7.º (R-A 70c SL Cotton) não foi confirmado. O limiar exato e o significado de C/D continuam [Desconhecido]. |
| 5 | **Valores por omissão do Auto Spacing não estão em nenhum ficheiro estático:** `settings.ini`, `settings_S.ini`, `SewConfig.ini` (vazio) e os dois `.TPL` não contêm `spacing`, `thread` nem `deviation`. Os desvios em mm dos Thread Types A–D só existem como valores por omissão do código — [Desconhecido] por via estática. |

## 1. .mft em profundidade — ficheiros de máquina, não de fontes

### 1.1 A armadilha da vista u32 — e como se desfez [Observado]

A REA-06 leu os .mft como u32 little-endian e encontrou "dados empacotados/comprimidos ou hashes" nos blocos 40/91/141, com fragmentos ASCII (`XX6`, `CX9`, `Gr`, `NTN`) que pareciam lixo. A leitura correta é **UTF-16LE**: os bytes `58 00 58 00 36 00` são `X`, `X`, `6` em UTF-16LE, e os bytes vizinhos `27 59 6a 8c` são dois carateres CJK (`大` U+5927, `豪` U+8C6A). Lidos como UTF-16LE, os 3 blocos são texto chinês perfeitamente legível — e o teste XOR de 1 byte sobre a região não produz texto legível, o que exclui ofuscação simples. A lição de método fica no §5.

### 1.2 Os 7 ficheiros — 7 modelos de máquina [Observado]

Cada .mft tem 3 campos de texto UTF-16LE (ver §1.3) mais uma zona numérica e flags. Traduções minhas; os carateres chineses são os do ficheiro.

| Ficheiro | Registo A/B (modelo) | Registo C (especificação) | Glosa |
|---|---|---|---|
| 001.mft | 大豪XX6平绣机 | 6针12头850转 | Dahao XX6, máquina de bordado plano; 6 agulhas, 12 cabeças, 850 rpm |
| 002.mft | 大豪XX6盘带机 | 6针12头850转盘带机 | Dahao XX6, máquina de fita (盘带 = fita/bobina) |
| 003.mft | 大豪XX6单金片机 | 6针12头850转右金片机 | Dahao XX6, máquina de lantejoula simples (单金片 = 1 lantejoula); registo C diz 右金片 ("lantejoula da direita") |
| 004.mft | 大豪XX6双金片机 | 6针12头850转双金片机 | Dahao XX6, máquina de lantejoula dupla |
| 005.mft | 大豪XX6平绣、金片、盘带三合一机 | 6针12头850转三合一机 | Dahao XX6, três-em-um: plano + lantejoula + fita |
| 006.mft | 大豪XX6平绣机500次换色 | 6针12头850转500次换色 | Dahao XX6, plano, 500 trocas de cor (次换色 = trocas de cor) |
| 007.mft | 大豪CX9平绣、金片、盘带、毛巾四合一机 | 6针12头850转四合一机 | Dahao **CX9** (único que não é XX6), quatro-em-um: plano + lantejoula + fita + toalha (毛巾 = toalha) |

Detalhes de leitura [Observado]:
- O registo A e o registo B contêm **o mesmo texto** em cada ficheiro (A tem um prefixo de 4 bytes, ver §1.4).
- `大豪` = Dahao (o fabricante); `平绣` = bordado plano; `金片` = lantejoula; `盘带` = fita; `毛巾` = toalha; `三合一` / `四合一` = três/quatro-em-um.
- `6针12头850转` lê-se "6 agulhas, 12 cabeças, 850 rotações [por minuto]" — `针` = agulha, `头` = cabeça, `转` = rotação.
- O registo C do 001.mft termina com um `U+00AB` (`«`) isolado a seguir ao NUL de fim de string; os outros 6 ficheiros não o têm. Significado [Desconhecido] — pode ser um marcador ou resto de uma string mais longa.
- `XX6` e `CX9` são os modelos de máquina — e explicam os itens de combo `XX6`, `XX9`, `CX8` da REA-05 §4.1: são códigos de modelo/categoria do programa, não texto arbitrário [Inferência].

**Consequência:** a hipótese da REA-06 §5.3 ("tabela de métricas das fontes", 7 .mft ↔ 7 .dhf) está **refutada**. Os .mft descrevem máquinas; os .dhf são as 7 fontes de Lettering (Arial, Batang, Caiyun, Hupo, Lishu, Xingkai, Xinwei). Não há nenhum campo nos .mft que refira uma fonte, e nenhum tamanho de .dhf (51.360, 100.152, 51.308, 25.576, 46.096, 52.528, 36.384 bytes) ocorre nos .mft como u32 nem como u16 [Observado]. A instalação também os separa: `Font/*.dhf` (entradas 7–13 do NSIS) e `MFT/*.mft` (entradas 15–21). A coincidência do 7↔7 não é evidência de ligação. O nome `MFT` fica por expandir — candidato óbvio: *Machine File Table* [Suposição — não afirmar].

### 1.3 Mapa de bytes do .mft [Observado]

1.344 bytes = 336 u32. 298 dos 336 u32 são **idênticos nos 7 ficheiros**; só 38 variam — e quase todos são bytes dos 3 textos.

| Bytes (u32) | Conteúdo |
|---|---|
| 0–91 (u32 0–22) | Cabeçalho fixo, idêntico nos 7: `100, 160, 200, 164, 200, 364, 200, 564, 100, 12, 764, 100, 0, 776, 100, 120, 776, 100, 140, 896, 100, 308, 1036` (ver §1.5) |
| 92–159 (u32 23–39) | Zeros |
| 160–359 (u32 40–89) | Registo A: prefixo u32 `0x00980405` + texto UTF-16LE (campo de 200 bytes = 100 unidades) |
| 360–363 (u32 90) | Zero (separador) |
| 364–563 (u32 91–140) | Registo B: mesmo texto do registo A, sem prefixo (campo de 200 bytes) |
| 564–763 (u32 141–190) | Registo C: texto UTF-16LE "6针12头850转…" (campo de 200 bytes) |
| 764–775 (u32 191–193) | `1210, 30, 700` |
| 776–895 (u32 194–223) | Zona mista int/float: `0, 0, 4000.0, 800.0, 250, 12, 300.0, 850, 500, 4.0`, resto zeros — ver §1.6 |
| 896–1035 (u32 224–258) | Flags esparsas (0/1/2/6), resto zeros — ver §1.7 |
| 1036–1343 (u32 259–335) | Cauda: zeros, exceto no 007.mft (`259:1, 260:6, 261–266:3`) — ver §1.7 |

Verificação da repetição [Observado]: os bytes 160–763 são 96–99% iguais entre ficheiros (592–601 de 604 bytes iguais entre pares); as diferenças são só os textos. O registo A e o registo B são byte-idênticos dentro de cada ficheiro a menos do prefixo de 4 bytes do A.

### 1.4 O prefixo do registo A [Observado, significado Desconhecido]

O registo A começa com o u32 `0x00980405` (bytes `05 04 98 00`), **constante nos 7 ficheiros**. Não é checksum do texto (o texto varia, o prefixo não) nem comprimento (a string tem 8–17 unidades; `0x0405` = 1029, `0x0098` = 152 não correspondem a nenhum comprimento do campo). Candidato: marcador de tipo de registo [Suposição — não afirmar]. O registo B não tem prefixo, e o registo C também não.

### 1.5 O cabeçalho — contém as secções, mas o layout exato é ambíguo [Observado + Desconhecido]

Os 23 u32 do cabeçalho contêm, como valores, **todos** os inícios de secção e **todos** os comprimentos de secção:

- Inícios (bytes): 160, 164, 364, 564, 764, 776, 896, 1036.
- Comprimentos (bytes): 4, 200, 200, 200, 12, 0, 120, 140, 308.

E as secções ladrilham o ficheiro exatamente [Observado]:

| Secção | Início | Fim | Tamanho | Conteúdo |
|---|---:|---:|---:|---|
| S1 | 160 | 164 | 4 | Prefixo do registo A |
| S2 | 164 | 364 | 200 | Texto A (100 unidades UTF-16LE) |
| S3 | 364 | 564 | 200 | Texto B |
| S4 | 564 | 764 | 200 | Texto C |
| S5 | 764 | 776 | 12 | `1210, 30, 700` |
| S6 | 776 | 776 | 0 | Secção vazia |
| S7 | 776 | 896 | 120 | Zona int/float |
| S8 | 896 | 1036 | 140 | Flags |
| S9 | 1036 | 1344 | 308 | Cauda |

O que **não** se consegue determinar é o layout dos campos do cabeçalho: lido como pares (tamanho, offset), 5 somas dão exatamente o início da secção seguinte (`164+200=364`, `364+200=564`, `764+12=776`, `776+120=896`, `1036+308=1344`) e 6 não dão (`160+200=360`, `564+100=664`, `776+100=876`, `896+100=996`, `100+0=100`, `100+140=240`). Com 11 pares e ~10 fronteiras num ficheiro de 1.344 bytes, 5 acertos podem ser coincidência. **Não se afirma nenhum layout de campos.** O que fica registado é o ladrilhamento verificado e os valores do cabeçalho — o resto é [Desconhecido].

### 1.6 Zona numérica — 3 campos confirmados pelo texto, o resto por explicar [Observado]

u32[191:204] (iguais em todos os ficheiros, salvo indicação):

| Índice | Valor | Leitura |
|---:|---|---|
| 191 | 1210 | [Desconhecido] |
| 192 | 30 | [Desconhecido] |
| 193 | 700 | [Desconhecido] |
| 194 | 0 (1 só no 007) | [Desconhecido] — único campo que distingue o CX9 dos XX6 |
| 195 | 0 | — |
| 196 | 4000.0 (float) | [Desconhecido] |
| 197 | 800.0 (float) | [Desconhecido] |
| 198 | 250 (500 só no 006) | **Confirmado: contagem de trocas de cor** — o 006.mft diz `500次换色` no texto e é o único com 500 aqui; os outros dizem 250 por omissão |
| 199 | 12 | **Confirmado: número de cabeças** — igual ao `12头` do texto |
| 200 | 300.0 (float) | [Desconhecido] |
| 201 | 850 | **Confirmado: velocidade em rpm** — igual ao `850转` do texto |
| 202 | 500 | [Desconhecido] — atenção: é 500 em **todos** os ficheiros, incluindo o 006; não é o mesmo campo que o 198 |
| 203 | 4.0 (float) | [Desconhecido] |

Notas:
- `4000.0 × 800.0` como dimensões em 0,1 mm dariam 400×80 mm — hipótese fraca [Suposição]: não há nenhuma outra evidência de unidade, e 400×80 mm não corresponde a nenhum formato óbvio de uma máquina de 12 cabeças. Não se afirma.
- `1210`, `30`, `700`, `300.0`, `500`, `4.0` não têm correspondência no texto nem noutro ficheiro — ficam [Desconhecido]. Candidatos óbvios (a testar em execução): dimensões máximas do desenho, velocidade máxima/mínima, margens, densidade — nenhum se confirma estaticamente.

### 1.7 Flags de capacidade — correlação forte com o texto [Observado + Inferência]

Flags esparsas (u32 224–266), valores 0/1/2/3/6. Tabela dos índices com valores não-zero:

| Índice | 001 (plano) | 002 (fita) | 003 (1 lantej.) | 004 (2 lantej.) | 005 (3-em-1) | 006 (plano+500) | 007 (4-em-1) |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 194 | 0 | 0 | 0 | 0 | 0 | 0 | **1** |
| 198 | 250 | 250 | 250 | 250 | 250 | **500** | 250 |
| 225 | 0 | **2** | **1** | **1** | **2** | 0 | **2** |
| 226 | 0 | 0 | 0 | 0 | **1** | 0 | **1** |
| 230 | 0 | 0 | 0 | **1** | **1** | 0 | **1** |
| 246 | 0 | 0 | **1** | **1** | **1** | 0 | **1** |
| 247 | 0 | 0 | 0 | **1** | **1** | 0 | **1** |
| 248 | 0 | **1** | 0 | 0 | **1** | 0 | **1** |
| 259 | 0 | 0 | 0 | 0 | 0 | 0 | **1** |
| 260 | 1 | 1 | 1 | 1 | 1 | 1 | **6** |
| 261–266 | 0 | 0 | 0 | 0 | 0 | 0 | **3** |

Leitura [Inferência, correlação forte]:
- As duas máquinas de **plano simples** (001, 006) têm **todas as flags a zero** — o perfil "plano simples" é o perfil vazio.
- As máquinas **multi-função** (005 três-em-um, 007 quatro-em-um) têm **todas as flags ligadas**.
- As máquinas de **uma só função** têm um subconjunto: 002 (fita) só `225=2` e `248=1`; 003 (1 lantejoula) só `225=1` e `246=1`; 004 (2 lantejoulas) `225=1`, `230=1`, `246=1`, `247=1`.
- Isto sugere que cada índice é uma capacidade (lantejoula, fita, toalha, dupla-lantejoula…) e que `225` distingue o tipo (0 = nenhuma, 1 = lantejoula, 2 = fita). Mas a atribuição de cada índice a uma capacidade concreta é [Desconhecido] — com 7 amostras e 6 flags, várias atribuições encaixam nos dados.
- O 007 é o único com a cauda 259–266 preenchida (`259:1, 260:6, 261–266:3`) e o único com `194=1` — coerente com ser o único modelo CX9 e o único com toalha (毛巾). A que corresponde cada valor é [Desconhecido].

### 1.8 Contrato para o BordadoLab (proposto, a validar)

- Um `.mft` é um ficheiro de configuração de máquina Dahao: cabeçalho fixo de 23 u32 (constante entre modelos — validar contra os 7), 3 campos de texto UTF-16LE de 200 bytes (modelo ×2, especificação), zona numérica com `12` cabeças em u32[199] e `850` rpm em u32[201], e flags de capacidade em u32[224:267].
- O leitor deve **descodificar os textos como UTF-16LE** (não como u32 nem ASCII) e deve aceitar que o registo A tem um prefixo u32 `0x00980405` antes do texto.
- **Não usar .mft como métrica de fonte.** Não há nenhuma ligação .mft↔.dhf.

## 2. DLGINIT (tipo 240) — semântica resolvida

### 2.1 A estrutura, confirmada pela documentação MFC [Observado]

A REA-05 registou a estrutura empírica `[u16 A, u16 1027, u16 len, u16 0] + dados[len]`, com a semântica das palavras 2 e 4 por explicar. A explicação existe na documentação do MFC:

- **Palavra 2 = `1027` = `0x0403` = `WIN16_CB_ADDSTRING`** — o alias Win16 da mensagem `CB_ADDSTRING` (`0x0143`). A Technical Note 24 do MFC ("MFC-Defined Messages and Resources", 1993) define o recurso `RT_DLGINIT` como: `Control ID (UINT)`, `Message # (UINT)`, `length of data (DWORD)`, `Data (variable)`, repetido, terminado por `0 (BYTE)`. O código `CWnd::ExecuteDlgInit` (MFC/ATL, `wincore.cpp`) lê `WORD nIDC`, `WORD nMsg`, `DWORD dwLen` e traduz: `WIN16_LB_ADDSTRING (0x0401) → LB_ADDSTRING`, `WIN16_CB_ADDSTRING (0x0403) → CB_ADDSTRING`, `AFX_CB_ADDSTRING (0x1234) → CBEM_INSERTITEM` — e exige que o comprimento delimite exatamente a string **incluindo o NUL final**.
- **Palavras 3–4 = o DWORD do comprimento**: baixo = `len`, alto = `0`. Não são dois campos — é um `DWORD` de 32 bits. Por isso a 4.ª palavra é sempre 0: nenhum item tem mais de 65.535 bytes.
- **Os dados são texto ANSI (MBCS)**, não UTF-16: os itens chineses são GBK (2 bytes por caráter; Big5 dá lixo, o que confirma GBK/GB2312 — REA-05). O comprimento conta bytes, incluindo o NUL.

Ou seja, cada registo é: `SendDlgItemMessage(A, CB_ADDSTRING, 0, "texto")` — adiciona um item à combo box `A` do diálogo com o ID do recurso.

### 2.2 Verificação nos dois binários [Observado]

| | English.dll | emCADPro.exe | Total |
|---|---|---|---|
| Recursos tipo 240 | 29 | 32 | 61 |
| Registos | 206 | 277 | 483 |
| Registos com `msg = 1027` | 206/206 | 277/277 | **483/483** |
| Registos com `msg = 0x0401` (listbox) | 0 | 0 | 0 |
| Registos com `msg = 0x1234` (ComboBoxEx) | 0 | 0 | 0 |
| Registos sem NUL final | 0 | 0 | 0 |
| Registos ASCII com `len ≠ len(texto)+1` | 0 | 0 | 0 |
| Recursos com parse completo (0 bytes por consumir) | 29/29 | 32/32 | 61/61 |

Conclusão: **todos** os DLGINIT dos dois binários inicializam combo boxes com `CB_ADDSTRING`. Não há inicialização de listboxes nem de ComboBoxEx nos recursos — qualquer listbox do programa é preenchida em execução.

### 2.3 Cruzamento A × combos do diálogo [Observado]

Para cada recurso tipo 240, comparei o conjunto dos valores A com o conjunto dos IDs das combo boxes do diálogo com o mesmo ID (diálogos da REA-05 para a English.dll, da REA-06 para o exe).

| | English.dll | emCADPro.exe |
|---|---:|---:|
| Recursos com A = combos do diálogo (exato) | **22/29** | **15/32** |
| Recursos divergentes | 7 | 17 |
| Recursos sem o diálogo correspondente | 0 | 0 |
| Diálogos com combos mas sem recurso DLGINIT | 55 | 61 |

As divergências seguem **sempre o mesmo padrão**: o diálogo tem uma combo extra sem itens DLGINIT. Exemplos:

| Recurso | A (DLGINIT) | Combos do diálogo | Combo sem itens |
|---|---|---|---|
| 200 (ENG) | 1086 | 1026, 1086 | 1026 |
| 357 (ENG) | 1112 | 1026, 1112 | 1026 |
| 365 (ENG) | 1054 | 1051, 1054 | 1051 |
| 367 (ENG) | 1027 | 1027, 1198 | 1198 |
| 451 (ENG) | 204, 1430 | 204, 1430, 1431, 1432 | 1431, 1432 |
| 200/220/350/351/352/355 (EXE) | 1086, 1091 | 1026, 1086, 1091 | 1026 |
| 375 (EXE) | 1142, 1143 | 1142, 1143, 1144, 1146, 1147, 1148 | 1144, 1146, 1147, 1148 |
| 385 (EXE) | 1156, 1158, 1162 | 1156, 1158, 1160, 1162 | 1160 |

A combo sem itens é, em 10 dos 17 casos EXE (e 3 dos 7 ENG), a **`1026` — a combo `Stitch Type:`** que aparece em dezenas de diálogos. Isto é coerente: os tipos de ponto dependem do objeto selecionado e são preenchidos em execução, não por recurso estático. As outras combos sem itens (`1051`, `1198`, `1387`, `1431/1432`, `1144/1146/1147/1148`, `1160`, `1242`, `204/257`) são igualmente preenchidas em execução — o conteúdo de cada uma é [Desconhecido] por via estática.

Notas:
- O exe tem DLGINIT mais rico que a English.dll para o mesmo diálogo (ex.: recurso 200: ENG só `1086`, EXE `1086, 1091`) — coerente com a REA-06: o exe é uma versão divergente/mais recente dos recursos, não uma tradução.
- Nenhum recurso DLGINIT ficou sem diálogo — o ID do recurso é sempre o ID do diálogo [Observado, 61/61].

### 2.4 O que isto entrega ao BordadoLab

Os 483 itens DLGINIT são os **domínios de valores das combos** do programa (tipos de ponto, direções, posições, tamanhos de lantejoula, etc.) — já listados na REA-05 §4.1. Agora sabe-se também **quais as combos que o programa preenche em execução** (as 55+61 sem DLGINIT e as extras dos casos divergentes): essas não têm domínio estático e só se conhecem por observação dinâmica.

## 3. Regra exata A/B das paletas — espessura da linha

### 3.1 O que os dados do instalador dizem [Observado]

Verificado por contagem direta em `paletas.csv` (17.189 linhas, 60 ficheiros): **48 ficheiros só A, 7 só B, 0 mistos** (os 5 ficheiros "mistos" aparentes — Angelking, Coats Sylko Brazil, Fufu Rayon, Pearl Yacht, Pearl Yacht 101-3 — só têm as 5 linhas `?A` com a classe em falta, por corrupção da origem; ver REA-06 §6.3). A classe é um atributo do catálogo, não da cor. Os `.tch` não têm cabeçalho — a primeira linha já é uma cor (`codigo,catalogo,nome,classe,r,g,b`) — por isso nenhum outro campo do ficheiro distingue A de B: **a distinção está na identidade do catálogo**.

Os 7 ficheiros B (492 cores):

| Ficheiro | Catálogo | Espessura / tipo |
|---|---|---|
| AURIfil Filato Lana 12.tch | Filato Lana 12 | **12wt lã** [verificado] |
| Ackerman Isacord 30.tch | Isacord 30 | **30wt** (mais grosso que 40wt) [verificado o sistema de pesos] |
| Filato Lana - T 12.tch | Filato Lana - T 12 | **12wt lã** [verificado] |
| Madeira Burmilana.tch | Burmilana | **#12, mistura lã/acrílico 50/50** [verificado] |
| R-A Card 304-4.tch | R-A #7 Floss | **Floss 6 cabos** (fio para bordado manual, muito mais grosso que 40wt) [verificado] |
| R-A Card 40e.tch | 600D Rayon | **600 denier** (rayon pesado; denier alto = grosso) [verificado o sistema denier] |
| R-A Card 70c.tch | SL Cotton | **Não confirmado** — ver §3.3 |

### 3.2 O sistema de pesos, verificado por fontes externas

- A escala wt é inversa: **número maior = fio mais fino**. 40wt é o standard do bordado à máquina (é para ele que os desenhos são digitalizados); 60wt é para letras pequenas; **30wt é mais grosso e cobre mais, com espaçamento de cetim mais largo (0,45–0,5 mm)**; **12wt é muito grosso**, para aspeto manual/decorativo, com agulha 100/16.
- Madeira Burmilana: "#12 weight wool-blend, 50% natural wool / 50% acrylic", densidade média de digitalização 9,0 (contra ~4,0 para 40wt) — confirmação direta do fabricante via revendedores.
- Aurifil Lana: "12wt thread in a lovely, soft blend of 50% acrylic and 50% wool", "the heaviest weight thread that we offer" (Aurifil).
- Floss: fio de 6 cabos feito para ser dividido; a própria documentação de bordado avisa que desfia à máquina — é um fio de outra categoria, muito mais grosso que 40wt.
- 600D: denier é densidade linear (massa por comprimento); 600 denier é uma designação pesada, muito acima do rayon standard de bordado.

### 3.3 A regra, e onde ela fica por provar

**Regra proposta [Inferência forte]:** a classe do catálogo é o **tipo de linha pela espessura**: **A = linha standard 40wt (e mais finas/especiais)**; **B = linha substancialmente mais grossa que 40wt** (wt ≤ 30, 12wt, floss, 600D).

Evidência a favor:
- 6 dos 7 catálogos B são independentemente grossos; **nenhum** dos 48 catálogos A é uma linha grossa conhecida — os A com número no nome são 40wt explícitos (Isacord 40, Classic 40, PolyNeon 40) ou números de cartão/linha, não de peso (`Angelking #6`, `Skylab Cartella Colori No. 12`, `R-A SSR-6`, `Embro Wire S-55` — números de produto, não de peso; confundir estes com pesos é a armadilha óbvia desta regra).
- O manual confirma o mecanismo (EN, §6.1, pp. 50–51): *"Interval deviation is the compensation according to the types of embroidery thread. The different types of thread have the different thread width."* — o desvio de intervalo compensa a largura da linha. E o diálogo 389 `Auto Spacing` tem o grupo `Spacing Offset` com **Thread Type A/B/C/D, cada um com um campo em mm** (ver §3.4): a classe do catálogo seleciona o desvio.

O que fica por provar [Desconhecido]:
- **O limiar exato.** Nenhum catálogo do conjunto fica entre 30wt e 40wt (não há 35wt, 36wt…), por isso não se distingue "wt < 40" de "wt ≤ 30" nem de uma lista fechada de tipos. Um catálogo de 30wt de outra marca seria o teste decisivo — não existe no instalador.
- **O 7.º ficheiro B (R-A 70c, SL Cotton).** Duas pesquisas na web não encontraram a especificação de "SL Cotton" da Robison-Anton. É uma linha especial de algodão, não uma linha standard 40wt — o que é consistente com B — mas o peso não foi confirmado. É o único caso não verificado da regra.
- **Thread Types C e D.** Existem no diálogo 389, mas **nenhum .tch usa C ou D**. Podem ser tipos reservados, para linhas metálicas, para linha de bobina, ou para tipos definidos pelo utilizador — [Desconhecido]. Não se afirma que C/D existam como catálogos.
- **Os valores em mm.** Os desvios por tipo (os campos do diálogo 389) não estão em nenhum ficheiro estático: `settings.ini`, `settings_S.ini`, `SewConfig.ini` (vazio, 0 bytes) e os dois `.TPL` não contêm `spacing`, `thread` nem `deviation` [Observado]. São valores por omissão do código — só observáveis em execução.

### 3.4 O diálogo 389 `Auto Spacing` — estrutura exata [Observado]

Diálogo 389, `Auto Spacing`, 301×201, 66 controlos (REA-05):

- Grupo `Stitch(mm)`: colunas `Length:` / `Spacing:`, 11 linhas de pares edit+spin (IDs 1089–1111) — a tabela comprimento→intervalo do manual ("Length column is the stitch length; interval means the stitch interval for the stitches whose length is below the set range").
- Grupo `Spacing Offset`: `Thread Type A:` / `B:` / `C:` / `D:`, cada um com um campo edit e `mm` — o desvio de intervalo por tipo de linha.
- Botões OK / Cancel.

Os valores por omissão das 11 linhas e dos 4 desvios **não estão no recurso** (os templates de diálogo não guardam valores de edits) — [Desconhecido] por via estática.

### 3.5 Contrato para o BordadoLab (proposto, a validar)

- Ler a classe do `.tch` como **tipo de linha por espessura**: `A` = standard 40wt, `B` = grossa/especial. Ao gerar DST para uma cor de classe B, alargar o espaçamento de cetim (o princípio do manual é o desvio por tipo) — **mas os milímetros exatos são valores por omissão do código do emCADPro, desconhecidos estaticamente**; usar os valores do manual para 30wt (0,45–0,5 mm) como ponto de partida, não como facto do programa.
- Não inferir peso a partir de números no nome do catálogo (`#6`, `No. 12`, `SSR-6`, `S-55` não são pesos).

## 4. O que continua só por validar em Windows licenciado

| Item | Estado |
|---|---|
| Significado dos campos numéricos .mft `1210`, `30`, `700`, `300.0`, `500`, `4.0`, `4000.0`, `800.0` | [Desconhecido] — só 12 cabeças, 850 rpm e 250/500 trocas de cor estão confirmados |
| Atribuição de cada flag .mft (225, 226, 230, 246, 247, 248, 259–266) a uma capacidade | [Inferência] por correlação; a atribuição exata precisa de observar a máquina selecionada e o comportamento (ex.: que funções ficam ativas) |
| Prefixo u32 `0x00980405` do registo A e o `U+00AB` do registo C do 001.mft | [Desconhecido] |
| Layout exato dos campos do cabeçalho .mft | [Desconhecido] — o ladrilhamento está verificado, o emparelhamento não |
| Conteúdo das combos sem DLGINIT (ex.: `1026` Stitch Type em cada diálogo, `1051`, `1198`, `1431/1432`) | [Desconhecido] — só por observação em execução |
| Desvios em mm dos Thread Types A–D e tabela Length→Spacing por omissão | [Desconhecido] — não estão em nenhum ficheiro estático |
| Limiar exato A/B e significado de C/D | [Desconhecido] — ver §3.3 |
| Reação do programa às 6 linhas corruptas das paletas | [Desconhecido] — desde REA-02 |
| P0/P1 (validação dinâmica, amostras DHP/DHA com licença) | Bloqueados — a pergunta sobre licença/dongle legítimo, feita em 01/01, continua sem resposta |

## 5. Notas de método (erros meus, corrigidos nesta sessão)

- **A vista u32 engana.** A REA-06 (e o início desta sessão) leu os .mft como u32 e concluiu "dados empacotados ou hashes". Os dados são texto UTF-16LE — a vista u32 esconde-o porque cada caráter é uma unidade de 16 bits e os valores u32 resultantes parecem aleatórios. A verificação decisiva foi o hexdump com ASCII (`58 00 58 00 36 00` = "XX6" em UTF-16LE) e a descodificação completa, que dá chinês legível e coerente (modelos de máquina + especificações que batem com os campos numéricos). Regra para as próximas sessões: perante bytes com muitos `00` intercalados, tentar UTF-16LE antes de concluir "empacotado".
- **A coluna errada do CSV engana.** A primeira versão da contagem de paletas desta sessão usou `r[1]` (`linha`) como ficheiro e produziu 200 "ficheiros" absurdos. O cabeçalho real é `arquivo,linha,codigo,catalogo,nome,classe,r,g,b,hex,estado,original` — a contagem correta usa `arquivo` e `classe` por `DictReader`, e reproduz exatamente os 60 ficheiros / 48 A / 7 B da REA-06.
- **Sandbox:** o `run-sandboxed` não vê o `venv` nem o script sem `--input` explícito para cada um; o Python do venv tem de ser passado como programa e o diretório do venv como `--input`. Dois arranques falharam por isto antes do correto.
- **Pesquisa web:** a semântica DLGINIT foi confirmada por duas fontes independentes (Technical Note 24 do MFC e o código `ExecuteDlgInit` reproduzido no CodeGuru/OWLNext) — não por uma só. A verificação dos pesos das linhas usou igualmente fontes de fabricantes/revendedores, não um só guia genérico.

## 6. Ficheiros desta continuação (locais, não enviados)

- `~/workspace/emcadpro-rea/REA-08-mft-dlginit-e-paletas-ab.md` — este documento
- `~/workspace/emcadpro-rea/rea08/rea08_analysis.json` — .mft (u32/u16/f32 por ficheiro, cabeçalho, índices constantes/variáveis, .dhf), DLGINIT dos dois binários (61 recursos, 483 registos)
- `~/workspace/emcadpro-rea/rea08/rea08_mft_text.json` — textos UTF-16LE dos 3 registos por ficheiro, com glosas, e tabelas DLGINIT/paletas
- `~/workspace/emcadpro-rea/scripts/rea08_analysis.py`, `rea08_pass2.py` — scripts desta sessão
