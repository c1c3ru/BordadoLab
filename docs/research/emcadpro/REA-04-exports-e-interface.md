# REA-04 — Exports e interface do emCADPro 2.10.0.7070

**Data:** 01/01/2027 · **Estado:** rascunho, não enviado ao Drive nem ao GitHub ·
**Base:** REA de 21/12/2026, REA-02 (`REA-02-continuacao-estatica.md`) e REA-03 (`REA-03-manuais-e-templates.md`) ·
**Escopo:** apenas análise estática dos ficheiros já extraídos do instalador. Nenhum binário foi executado, nenhum driver/certificado/registo foi instalado, nada do licenciamento HASP/Sentinel foi tocado, analisado para execução ou neutralizado. Os ficheiros `2-Key.exe`, `dongleext.exe` e `1 Test Mode Enable UAC Disable.exe` não foram executados nem analisados para execução.

**Marcas de confiança usadas neste documento:** [Observado] = lido diretamente do ficheiro/recurso/frame; [Inferência] = deduzido da forma dos nomes/dados, sem prova de execução; [Desconhecido] = não determinável por via estática. As assinaturas "desmangladas" da MathLib são decodificações manuais do esquema MSVC (`?Nome@@YA<ret><args>@Z`, `N`=double, `H`=int, `X`=void, `_N`=bool, `PAU`=ponteiro para struct, `AAU`=referência para struct, `0/1`=referência a tipo anterior) — o `c++filt` do sistema não desmangla nomes MSVC, por isso a decodificação é manual e marcada [Inferência]. A ordem e o sentido exato dos parâmetros (ex. qual o ponto inicial/final) não estão nos nomes e ficam [Desconhecido].

**Ferramentas:** pefile 2024.8.26 (`~/workspace/emcadpro-rea/venv/`), objdump (verificação cruzada da lista de imports da MathLib), ffmpeg (frames do vídeo), scripts `scripts/rea04_exports.py`, `scripts/rea04_strings.py`, `scripts/rea04_engstrings.py`, `scripts/rea04_engwave.py`. A análise dos DLLs correu em sandbox (`run-sandboxed`), sem rede e sem execução do alvo.

## 1. MathLib.dll — os 55 exports, todos listados

**Identidade [Observado]:** 1.556.480 bytes, SHA-256 `d2ac31789e0a88e4f719a732ba089b9c1446bc4dce86f3f99c05dec72807bc38` (igual ao REA-02). PE32, linker 8.0 (VS2005), timestamp 12/08/2014. Secções: `.text` 911.887 bytes (entropia 6,201), `.rdata` 543.068 (5,156), `.data` 28.236 (4,525), `.rsrc` 15.124 (3,938), `.reloc` 63.688 (6,103). Imports (pefile): 10 DLLs — KERNEL32, USER32, GDI32, comdlg32, WINSPOOL.DRV, ADVAPI32, SHELL32, SHLWAPI, ole32, OLEAUT32. A lista de 10 DLLs foi confirmada com objdump; as contagens por DLL do pefile (KERNEL32 167, USER32 235, GDI32 202) são altas para uma DLL de geometria e **não foram reproduzidas** por objdump (o formato de saída não permitiu a contagem por DLL) — ficam como valores do pefile, com esta ressalva. Recursos: presentes (tipo não detalhado nesta sessão).

**Os 55 exports são todos nomes C++ decorados, todos funções livres (nenhuma classe exportada).** Nenhum export sem nome, nenhum forwarder.

### 1.1 Famílias (55 = 13 + 18 + 8 + 3 + 10 + 3)

| Família | N.º | Funções |
|---|---|---:|
| Bézier | 13 | BezierVal ×2, BzrDerivatedRoot, BzrLineCnt ×2, BzrPtArray, BzrTermA/B/C, GetBezierRect, GetBzrHullRect ×2, PtInBzr |
| Matriz / transformação (XFORM) | 18 | IsMatrixNorm, MatrixInvert, MatrixMove, MatrixMul, MatrixNorm, MatrixPoint ×2, MatrixRect ×2, MatrixRotate, MatrixScale, MatrixShear, RotatePoint ×2, ScalePoint ×2, ShearPoint ×2 |
| Distância / comprimento / ângulo | 8 | CalcAngle, LenAB ×3, PtAglLine, PtLineDist, PtSegDist, angle15 |
| Pertinência (ponto em forma) | 3 | PtInRect ×2, PtInTriangle |
| Interseção / retas | 10 | PtAt1Line, PtAt2Line, PtPerpLine, RayItsLine, RayItsSeg, TwoLineIts ×2, TwoPtLine ×2, TwoSegIts |
| Retângulo | 3 | ConvertDesignRect, TwoPtRect ×2 |

**Observação estrutural [Observado]:** 11 funções existem em pares de sobrecarga com tipos gémeos (`tagPOINT`/`tag_POINT`, `tagRECT`/`tag_RECT`, `CPoint`/`CRect`): BzrLineCnt, GetBzrHullRect, MatrixPoint, MatrixRect, PtInRect, RotatePoint, ScalePoint, ShearPoint, TwoLineIts, TwoPtLine, TwoPtRect. `LenAB` tem 3 variantes (tagPOINT, tag_POINT e tag_STITCHPOINT). Isto sugere duas gerações de tipos no código (Win32 `tag_*` vs MFC `CPoint`/`CRect`) mantidas em paralelo, com `STITCHPOINT` como tipo próprio do domínio de bordado.

### 1.2 Tabela completa — ordinal, nome decorado, assinatura decodificada [Inferência]

| # | Nome decorado | Assinatura decodificada |
|---|---|---|
| 1 | `?BezierVal@@YA?AUtag_POINT@@AAU1@000N@Z` | `tag_POINT BezierVal(tag_POINT&, tag_POINT, tag_POINT, tag_POINT, double)` |
| 2 | `?BezierVal@@YANNNNNN@Z` | `double BezierVal(double, double, double, double, double, double)` |
| 3 | `?BzrDerivatedRoot@@YAHNNNNAAY01N@Z` | `int BzrDerivatedRoot(double, double, double, double, double(&)[])` — último parâmetro: referência para array de double (dimensão não decodificada) |
| 4 | `?BzrLineCnt@@YAHAAUtagPOINT@@000N@Z` | `int BzrLineCnt(tagPOINT&, tagPOINT, tagPOINT, tagPOINT, double)` |
| 5 | `?BzrLineCnt@@YAHAAUtagRECT@@N@Z` | `int BzrLineCnt(tagRECT&, double)` |
| 6 | `?BzrPtArray@@YAXAAUtagPOINT@@000PAU1@H@Z` | `void BzrPtArray(tagPOINT&, tagPOINT, tagPOINT, tagPOINT, tagPOINT*, int)` |
| 7 | `?BzrTermA@@YANNNNN@Z` | `double BzrTermA(double, double, double, double)` |
| 8 | `?BzrTermB@@YANNNN@Z` | `double BzrTermB(double, double, double)` |
| 9 | `?BzrTermC@@YANNN@Z` | `double BzrTermC(double, double)` |
| 10 | `?CalcAngle@@YANAAVCPoint@@0@Z` | `double CalcAngle(CPoint&, CPoint)` |
| 11 | `?ConvertDesignRect@@YA?AVCRect@@Utag_RECT@@@Z` | `CRect ConvertDesignRect(tag_RECT)` |
| 12 | `?GetBezierRect@@YA?AUtag_RECT@@AAUtag_POINT@@000@Z` | `tag_RECT GetBezierRect(tag_POINT&, tag_POINT, tag_POINT, tag_POINT)` |
| 13 | `?GetBzrHullRect@@YA?AUtagRECT@@AAUtagPOINT@@000@Z` | `tagRECT GetBzrHullRect(tagPOINT&, tagPOINT, tagPOINT, tagPOINT)` |
| 14 | `?GetBzrHullRect@@YA?AUtag_RECT@@AAUtag_POINT@@000@Z` | `tag_RECT GetBzrHullRect(tag_POINT&, tag_POINT, tag_POINT, tag_POINT)` |
| 15 | `?IsMatrixNorm@@YA_NAAUtag_XFORM@@@Z` | `bool IsMatrixNorm(tag_XFORM&)` |
| 16 | `?LenAB@@YANAAUtagPOINT@@0@Z` | `double LenAB(tagPOINT&, tagPOINT)` |
| 17 | `?LenAB@@YANPAUtag_POINT@@0@Z` | `double LenAB(tag_POINT*, tag_POINT)` |
| 18 | `?LenAB@@YANPAUtag_STITCHPOINT@@0@Z` | `double LenAB(tag_STITCHPOINT*, tag_STITCHPOINT)` |
| 19 | `?MatrixInvert@@YAXAAUtag_XFORM@@0@Z` | `void MatrixInvert(tag_XFORM&, tag_XFORM)` |
| 20 | `?MatrixMove@@YAXNNAAUtag_XFORM@@@Z` | `void MatrixMove(double, double, tag_XFORM&)` |
| 21 | `?MatrixMul@@YA?AUtag_XFORM@@AAU1@0@Z` | `tag_XFORM MatrixMul(tag_XFORM&, tag_XFORM)` |
| 22 | `?MatrixNorm@@YAXAAUtag_XFORM@@@Z` | `void MatrixNorm(tag_XFORM&)` |
| 23 | `?MatrixPoint@@YAXAAUtag_XFORM@@AAUtagPOINT@@@Z` | `void MatrixPoint(tag_XFORM&, tagPOINT&)` |
| 24 | `?MatrixPoint@@YAXAAUtag_XFORM@@AAUtag_POINT@@@Z` | `void MatrixPoint(tag_XFORM&, tag_POINT&)` |
| 25 | `?MatrixRect@@YAXAAUtag_XFORM@@AAUtag_RECT@@@Z` | `void MatrixRect(tag_XFORM&, tag_RECT&)` |
| 26 | `?MatrixRect@@YAXAAUtag_XFORM@@AAVCRect@@@Z` | `void MatrixRect(tag_XFORM&, CRect&)` |
| 27 | `?MatrixRotate@@YAXNNNAAUtag_XFORM@@@Z` | `void MatrixRotate(double, double, double, tag_XFORM&)` |
| 28 | `?MatrixScale@@YAXNNNNAAUtag_XFORM@@@Z` | `void MatrixScale(double, double, double, double, tag_XFORM&)` |
| 29 | `?MatrixShear@@YAXNNNNAAUtag_XFORM@@@Z` | `void MatrixShear(double, double, double, double, tag_XFORM&)` |
| 30 | `?PtAglLine@@YAXAAUtagPOINT@@NAAU_LineForm@@@Z` | `void PtAglLine(tagPOINT&, double, _LineForm&)` |
| 31 | `?PtAt1Line@@YAHAAUtag_POINT@@AAU_LineForm@@@Z` | `int PtAt1Line(tag_POINT&, _LineForm&)` |
| 32 | `?PtAt2Line@@YAHAAUtag_POINT@@AAU_LineForm@@@Z` | `int PtAt2Line(tag_POINT&, _LineForm&)` |
| 33 | `?PtInBzr@@YAHPAUtagPOINT@@HU1@NNH@Z` | `int PtInBzr(tagPOINT*, int, tagPOINT, double, double, int)` |
| 34 | `?PtInRect@@YAHAAUtagRECT@@AAUtagPOINT@@@Z` | `int PtInRect(tagRECT&, tagPOINT&)` |
| 35 | `?PtInRect@@YAHAAUtag_RECT@@AAUtag_POINT@@@Z` | `int PtInRect(tag_RECT&, tag_POINT&)` |
| 36 | `?PtInTriangle@@YAHUtag_POINT@@000@Z` | `int PtInTriangle(tag_POINT, tag_POINT, tag_POINT, tag_POINT)` |
| 37 | `?PtLineDist@@YANU_LineForm@@AAUtagPOINT@@@Z` | `double PtLineDist(_LineForm, tagPOINT&)` |
| 38 | `?PtPerpLine@@YA?AUtagPOINT@@U_LineForm@@AAU1@@Z` | `tagPOINT PtPerpLine(_LineForm, tagPOINT&)` |
| 39 | `?PtSegDist@@YANAAUtagPOINT@@00@Z` | `double PtSegDist(tagPOINT&, tagPOINT, tagPOINT)` |
| 40 | `?RayItsLine@@YAHAAU_LineForm@@AAUtagPOINT@@N1@Z` | `int RayItsLine(_LineForm&, tagPOINT&, double, tagPOINT)` |
| 41 | `?RayItsSeg@@YAHAAUtagPOINT@@00N0@Z` | `int RayItsSeg(tagPOINT&, tagPOINT, tagPOINT, double, tagPOINT)` |
| 42 | `?RotatePoint@@YAXAAUtag_XFORM@@AAUtag_POINT@@1@Z` | `void RotatePoint(tag_XFORM&, tag_POINT&, tag_POINT)` |
| 43 | `?RotatePoint@@YAXAAUtag_XFORM@@AAVCPoint@@1@Z` | `void RotatePoint(tag_XFORM&, CPoint&, CPoint)` |
| 44 | `?ScalePoint@@YAXAAUtag_XFORM@@AAUtag_POINT@@1@Z` | `void ScalePoint(tag_XFORM&, tag_POINT&, tag_POINT)` |
| 45 | `?ScalePoint@@YAXAAUtag_XFORM@@AAVCPoint@@1@Z` | `void ScalePoint(tag_XFORM&, CPoint&, CPoint)` |
| 46 | `?ShearPoint@@YAXAAUtag_XFORM@@W4_ShearMode@@AAUtag_RECT@@AAUtag_POINT@@@Z` | `void ShearPoint(tag_XFORM&, ShearMode, tag_RECT&, tag_POINT&)` |
| 47 | `?ShearPoint@@YAXAAUtag_XFORM@@W4_ShearMode@@AAVCRect@@AAVCPoint@@@Z` | `void ShearPoint(tag_XFORM&, ShearMode, CRect&, CPoint&)` |
| 48 | `?TwoLineIts@@YAHAAU_LineForm@@0AAUtagPOINT@@@Z` | `int TwoLineIts(_LineForm&, _LineForm, tagPOINT&)` |
| 49 | `?TwoLineIts@@YAHAAU_LineForm@@0AAUtag_POINT@@@Z` | `int TwoLineIts(_LineForm&, _LineForm, tag_POINT&)` |
| 50 | `?TwoPtLine@@YAHAAUtagPOINT@@0AAU_LineForm@@@Z` | `int TwoPtLine(tagPOINT&, tagPOINT, _LineForm&)` |
| 51 | `?TwoPtLine@@YAHAAUtag_POINT@@0AAU_LineForm@@@Z` | `int TwoPtLine(tag_POINT&, tag_POINT, _LineForm&)` |
| 52 | `?TwoPtRect@@YA?AUtagRECT@@AAUtagPOINT@@0@Z` | `tagRECT TwoPtRect(tagPOINT&, tagPOINT)` |
| 53 | `?TwoPtRect@@YA?AUtag_RECT@@AAUtag_POINT@@0@Z` | `tag_RECT TwoPtRect(tag_POINT&, tag_POINT)` |
| 54 | `?TwoSegIts@@YAHAAUtag_POINT@@0000@Z` | `int TwoSegIts(tag_POINT&, tag_POINT, tag_POINT, tag_POINT, tag_POINT)` |
| 55 | `?angle15@@YANN@Z` | `double angle15(double)` |

Tipos próprios que os nomes revelam [Observado nos nomes, conteúdo [Desconhecido]]: `tag_POINT`/`tagPOINT`, `tag_RECT`/`tagRECT`, `tag_XFORM`, `tag_STITCHPOINT`, `_LineForm`, `W4_ShearMode` (enum), `CPoint`/`CRect` (MFC). Nenhuma definição destes tipos está nos exports — os tamanhos/campos só se conhecem por análise dinâmica ou por descompilação, nenhuma das duas feita.

### 1.3 Contratos de geometria propostos para o BordadoLab

Contratos no sentido de "operações que o emCADPro expõe e o BordadoLab precisa de equivalentes" — inferidos só dos nomes/assinaturas, sem copiar implementação. O BordadoLab já resolve curvas DXF com erro ≤0,01 mm (REA-02 §3 / #33); estes contratos cobrem o que lhe falta do lado da edição.

| # | Contrato proposto | Base [Observado] | Estado |
|---|---|---|---|
| G1 | Avaliar ponto de Bézier cúbica por parâmetro t, e valor escalar 1-D | `BezierVal` ×2 | [Inferência] — 4 pontos de controlo + t é a leitura natural; a ordem dos pontos é [Desconhecido] |
| G2 | Amostrar Bézier em array de pontos (`BzrPtArray`: 4 pontos + ponteiro + contagem) | `BzrPtArray` | [Inferência] |
| G3 | Termos de Bernstein / base de Bézier (`BzrTermA/B/C`, 4/3/2 doubles) | `BzrTermA/B/C` | [Inferência] — nomes sugerem os termos da base; os papéis exatos são [Desconhecido] |
| G4 | Raízes da derivada de Bézier (`BzrDerivatedRoot`, com array de saída) | `BzrDerivatedRoot` | [Inferência] |
| G5 | Contagem de interseções Bézier–reta (`BzrLineCnt`, 2 sobrecargas) e retângulo envolvente da curva e do seu casco convexo (`GetBezierRect`, `GetBzrHullRect` ×2) | `BzrLineCnt`, `GetBezierRect`, `GetBzrHullRect` | [Inferência] |
| G6 | Teste ponto-em-Bézier (`PtInBzr`: array de pontos + contagem + ponto + 2 doubles + int) | `PtInBzr` | [Inferência] — tolerâncias nos doubles são [Desconhecido] |
| G7 | Transformação afim 2-D por `XFORM`: compor (`MatrixMul`), inverter (`MatrixInvert`), normalizar (`MatrixNorm`, com teste `IsMatrixNorm`), transladar (`MatrixMove`, 2 doubles), rodar (`MatrixRotate`, 3 doubles), escalar (`MatrixScale`, 4 doubles), cisalhar (`MatrixShear`, 4 doubles); aplicar a ponto (`MatrixPoint`, `RotatePoint`, `ScalePoint`, `ShearPoint`) e a retângulo (`MatrixRect`) | família Matriz, 18 exports | [Inferência] — `MatrixScale/Shear` com 4 doubles sugere (sx, sy, cx, cy); `MatrixRotate` com 3 doubles sugere (ângulo, cx, cy) |
| G8 | Distâncias ponto–reta (`PtLineDist`), ponto–segmento (`PtSegDist`), comprimento entre dois pontos incluindo pontos de ponto (`LenAB` ×3, com `STITCHPOINT`) | `PtLineDist`, `PtSegDist`, `LenAB` | [Inferência] |
| G9 | Interseções: reta–reta (`TwoLineIts`), segmento–segmento (`TwoSegIts`), raio–reta (`RayItsLine`), raio–segmento (`RayItsSeg`); reta por dois pontos (`TwoPtLine`); perpendicular (`PtPerpLine`); ponto sobre reta, 1.ª/2.ª interseção (`PtAt1Line`, `PtAt2Line`); ponto–ângulo–reta (`PtAglLine`) | família Interseção, 10 exports | [Inferência] — o valor de retorno int é provavelmente contagem/booleano, [Desconhecido] |
| G10 | Pertinência: ponto em retângulo (`PtInRect` ×2) e em triângulo (`PtInTriangle`); retângulo por dois pontos (`TwoPtRect` ×2); conversão de retângulo de desenho (`ConvertDesignRect`) | `PtInRect`, `PtInTriangle`, `TwoPtRect`, `ConvertDesignRect` | [Inferência] |
| G11 | Ângulo entre dois pontos (`CalcAngle`) e ajuste de ângulo a múltiplos de 15° (`angle15`) | `CalcAngle`, `angle15` | [Inferência] — `angle15` casa com o manual: Ctrl restringe linhas a incrementos de 15° (REA-03 §2.3) |

**Limite importante [Observado]:** o `emCADPro.exe` só importa **1** destas 55 funções na tabela legível — `MatrixMove` (REA-02 §2.2). As outras 54 não aparecem na tabela de imports legível, por a tabela estar ofuscada/danificada. O uso real de cada função pelo núcleo é [Desconhecido] por via estática. Nenhum destes contratos afirma que o emCADPro chama a função — afirma apenas que a DLL a exporta.

## 2. ImageProcessLib.dll — os 2.208 exports, agregados

**Identidade [Observado]:** 4.894.720 bytes, SHA-256 `dff35785e3e85de14416216c2580d72bd97ee5cec65f350ee64647e1dbb51860` (igual ao REA-02). PE32. Secções: `.text` 3.395.000 (entropia 6,548), `.rdata` 1.241.373 (5,904), `.data` 730.248 (5,552), `.rsrc` 19.756 (3,715), `.reloc` 156.382 (5,078). Imports (pefile): AVIFIL32 (14), MSVFW32 (4), AVICAP32 (2), KERNEL32 (148), USER32 (115), GDI32 (43), WINSPOOL.DRV (3), ADVAPI32 (10), COMCTL32 (1), SHLWAPI (2), ole32 (6), OLEAUT32 (4), gdiplus (11) — captura de vídeo (AVI/VFW) e GDI+ [Observado]. Exports: **2.208, 0 sem nome, 0 forwarders.**

### 2.1 A decomposição (contagens exatas)

| Grupo | N.º | % | O que é |
|---|---|---:|---|
| API C do OpenCV (`cv*`, ex. `cvCanny`, `cvLoadImage`) | 399 | 18,0% | Interface C legada do OpenCV (inclui `cv2DRotationMatrix`) |
| C++ `cv::` decorado (`??...@cv@@`, ex. `cv::Mat`) | 1.723 | 78,0% | Classes/métodos C++ do OpenCV |
| Operadores livres `cv::` (`??Xcv@@...`, ex. `Mat+Mat`) | 64 | 2,9% | Sobrecargas de operadores (`+`, `-`, `*`, `==`, `<<`…) sobre `Mat`/`MatExpr` |
| Infraestrutura legada `CvModule`/`CvType`/`CvOpenGlFuncTab` + globais `first`/`last` + `icvCheckGlError`/`icvSetOpenGlFuncTab` | 17 | 0,8% | Registo de módulos/tipos do OpenCV 2.x e tabela de funções OpenGL |
| **API própria da Dahao** | **5** | 0,2% | Ver §2.3 |
| **Total** | **2.208** | 100% | |

Ou seja: **2.203 dos 2.208 exports (99,8%) são OpenCV; 5 são da Dahao.**

### 2.2 Prova de versão: OpenCV 2.4.3 [Observado, nas strings]

Strings ASCII extraídas da DLL (somente leitura) contêm:

- `General configuration for OpenCV 2.4.3 =====================================`
- `Install path: C:/Program Files/OpenCV2.4.3/build project/install` e `cvconfig.h is in: C:/Program Files/OpenCV2.4.3/build project`
- Caminhos de fonte `C:\Program Files\OpenCV2.4.3\opencv\modules\core\include\opencv2/core/mat.hpp`, `.../imgproc/src/precomp.hpp`, e caminhos relativos `..\..\..\opencv\modules\core\src\*.cpp`, `...\imgproc\src\...`, `...\highgui\src\cap_ffmpeg.cpp`, `cap_vfw.cpp`, `loadsave.cpp`
- `OpenCV Error: %s (%s) in %s, file %s, line %d`

Módulos evidenciados pelos caminhos de fonte (amostra de 40 strings; a lista foi limitada a 40 no script, por isso a cobertura é parcial): **core, imgproc, highgui**. Os símbolos evidenciam ainda: **video** (`VideoCapture` 17, `VideoWriter` 23), **gpu** (`GpuMat` 62, `cuda` 3), **flann** (`KDTree` 13), **features2d/calib3d** (`GeneralizedHough` 6, `Hough` 16). Pesquisa por palavra-chave nos nomes: **0 ocorrências** de SURF, SIFT, ORB, BRIEF, FREAK e CascadeClassifier — ausência de nome não prova ausência de funcionalidade (podem existir com outros nomes), fica [Desconhecido].

### 2.3 A API própria: só 5 funções [Observado]

| Função exportada | Evidência adicional nas strings | Leitura [Inferência] |
|---|---|---|
| `ImageCreateDesignObjectFunc` | — (só o nome) | Criar objeto de desenho a partir de imagem — entrada do fluxo "foto para pontos" |
| `ImageDecreaseColorFunc` | Classes `CDecreaseColorDlg` / `.?AVCDecreaseColorDlg@@` | Reduzir cores da imagem (quantização) — diálogo MFC próprio; casa com o menu `Stitch > Photo to Stitches` e com a string "Decease Image color" (sic) da English.dll |
| `ImageSmoothFunc` | Classes `CSmoothDlg` / `.?AVCSmoothDlg@@`; string `cvSmooth` e `Smoothing not supported with nonstandard sampling ratios` | Suavizar contorno da imagem — diálogo MFC próprio, por cima de `cvSmooth` |
| `FreeDllDesignContainerMemoryFunc` | — | Libertar a memória do contentor de desenho criado pela DLL |
| `ProcessCamera` | — | Captura por câmara — casa com o item de menu `File > Input Image By Camera` (English.dll, menu 129) e com os imports AVICAP32/MSVFW32 |

**Público vs interno [Observado]:** as 5 funções acima são os únicos exports com nomes simples em C (não decorados, sem namespace) fora do OpenCV — são a superfície pública da DLL. Todo o resto (2.203 exports) é a biblioteca OpenCV ligada estaticamente e re-exportada; não há forma estática de distinguir que parte do OpenCV o núcleo realmente chama — os imports legíveis do `emCADPro.exe` **não incluem a ImageProcessLib.dll** (REA-02 §2.3), por isso a ligação núcleo↔DLL continua [Desconhecido] e só se confirma por observação dinâmica.

### 2.4 API C do OpenCV (399) por área — verbos e exemplos

Agrupamento por verbo inicial do nome (contagem de funções; a lista completa de 399 nomes está em `rea04/rea04_plain_cv.json`):

| Área | Exemplos [Observado] | N.º (verbo) |
|---|---|---|
| Acesso Get/Set/Create/Release | `cvGetSize`, `cvSetImageROI`, `cvCreateImage`, `cvReleaseImage`, `cvCreateMat`, `cvCloneImage` | Get 50, Set 29, Create 22, Release 13, Clone 6 |
| Sequências / estruturas | `cvCreateSeq`, `cvSeqPush`, `cvGetSeqElem`, `cvClearSeq`, `cvCvtSeqToArray` | Seq 16, Clear 6 |
| Cor e limiar | `cvCvtColor`, `cvThreshold`, `cvAdaptiveThreshold`, `cvEqualizeHist`, `cvLUT` | Cvt 2, Threshold incluído em área; ver lista |
| Contornos | `cvFindContours`, `cvApproxPoly`, `cvArcLength`, `cvBoundingRect`, `cvContourArea`, `cvConvexHull2`, `cvPointPolygonTest` | Find 5, Approx 2 |
| Desenho | `cvCircle`, `cvLine`, `cvRectangle`, `cvEllipse`, `cvPolyLine`, `cvFillPoly`, `cvPutText`, `cvLinearPolar` | — |
| Transformação geométrica | `cvWarpAffine`, `cvWarpPerspective`, `cvResize`, `cvRemap`, `cvFlip`, `cvTranspose`, `cv2DRotationMatrix` | Warp 2, Resize 2 |
| Filtros / morfologia | `cvSmooth`, `cvCanny`, `cvSobel`, `cvDilate`, `cvErode`, `cvMorphologyEx`, `cvFilter2D` | — |
| Histograma | `cvCalcHist`, `cvCompareHist`, `cvEqualizeHist`, `cvCalcBackProject` | Calc 7 |
| Ficheiro / imagem | `cvLoadImage`, `cvSaveImage`, `cvDecodeImage`, `cvEncodeImage` | Load 3, Save 3 |
| Câmara / vídeo | `cvCreateCameraCapture`, `cvQueryFrame`, `cvGrabFrame`, `cvRetrieveFrame`, `cvCreateVideoWriter` | Create incluído acima |
| Diversos (matemática, etc.) | `cvAdd`, `cvAddWeighted`, `cvAbsDiff`, `cvMul`, `cvNormalize`, `cvSolve`, `cvMatchTemplate`, `cvCalcPCA`, `cvCalcCovarMatrix` | Add 3, Calc 7 |

### 2.5 Classes C++ `cv::` mais exportadas (famílias decoradas)

Contagem por classe (token imediatamente antes de `@cv@@`; tokens de template contam à parte — por isso `Mat` 76 é um piso, não o total de métodos de `Mat`):

| Classe | Exports | Classe | Exports |
|---|---|---:|---|
| `gpu` | 88 | `Mat` | 76 |
| `SparseMat` | 45 | `Algorithm` | 45 |
| `GlBuffer` | 29 | `MatOp` | 24 |
| `GlTexture` | 22 | `VMat` | 20 |
| `AlgorithmInfo` | 17 | `FileNode` | 15 |
| `GlArrays` | 14 | `VBaseFilter` | 12 |
| `_InputArray` / `_OutputArray` | 12 / 10 | `VBaseColumnFilter` / `VBaseRowFilter` | 11 / 11 |
| `MatExpr` | 11 | `VAlgorithm` | 10 |
| `VideoCapture` | 9 | `FileStorage` | 9 |
| `KDTree` | 7 | `GeneralizedHough` | 6 |

(Restante: `AutoBuffer` e outras templates, `GlCamera`, `GlFont`, `FilterEngine`, `DeviceInfo`, `TargetArchs`, etc. — ver `rea04/ImageProcessLib-exports.json`.)

### 2.6 Contratos de processamento de imagem propostos para o BordadoLab

| # | Contrato proposto | Base [Observado] | Estado |
|---|---|---|---|
| I1 | **Entrada por imagem:** carregar imagem (`cvLoadImage`/`cvDecodeImage`), capturar por câmara (`ProcessCamera`, `cvCreateCameraCapture`) | §2.3, §2.4 | [Inferência] — o fluxo "foto para pontos" do manual casa com isto; os parâmetros das 5 funções próprias são [Desconhecido] |
| I2 | **Redução de cores (quantização)** antes de digitalizar | `ImageDecreaseColorFunc` + `CDecreaseColorDlg` + string "Decease Image color" | [Inferência] — n.º de cores e algoritmo são [Desconhecido] |
| I3 | **Suavização de contorno** (`ImageSmoothFunc` sobre `cvSmooth`) | §2.3 | [Inferência] |
| I4 | **Conversão de cor e limiarização** (`cvCvtColor`, `cvThreshold`, `cvAdaptiveThreshold`, `cvEqualizeHist`) — pré-processamento para extrair contornos | §2.4 | [Inferência] |
| I5 | **Extração de contornos e simplificação** (`cvFindContours`, `cvApproxPoly`, `cvArcLength`, `cvBoundingRect`, `cvContourArea`, `cvConvexHull2`, `cvPointPolygonTest`) — ponte entre imagem e os contornos fechados do Complex filling | §2.4 | [Inferência] |
| I6 | **Filtros e deteção de arestas** (`cvCanny`, `cvSobel`, `cvDilate`, `cvErode`, `cvMorphologyEx`, `cvFilter2D`) | §2.4 | [Inferência] |
| I7 | **Transformação geométrica da imagem** (`cvWarpAffine`, `cvWarpPerspective`, `cvResize`, `cvFlip`) — alinhar/escalar a imagem de fundo antes de digitalizar | §2.4 | [Inferência] |
| I8 | **Gestão de memória do contentor de desenho** (`FreeDllDesignContainerMemoryFunc`) — quem cria liberta; o BordadoLab deve ter o mesmo par criar/libertar se expor API nativa | §2.3 | [Inferência] |

**Nota de versão para o BordadoLab [Observado]:** o OpenCV embutido é o **2.4.3 (2012–2013)** — API C (`cv*`) + C++ inicial (`cv::Mat`). Qualquer reimplementação moderna deve mapear estes nomes para OpenCV 4.x (onde a API C foi removida e `cv::gpu` passou a `cv::cuda`), e não copiar a DLL. Os 5 nomes próprios da Dahao são os únicos pontos de integração documentáveis; o resto é OpenCV público.

## 3. Interface 2.10.0.7070 a partir do vídeo

**Fonte [Observado]:** `~/workspace/your_files/emCAD-Dahao-2.10-whatsapp.mp4`, 223,24 s, 1920×1080, gravação de ecrã datada 09/01/2026, 14:40–14:45, Windows 10 Pro em Test Mode. O vídeo mostra: explorador de ficheiros com o instalador, instalação do emCADPro (janela `emCADPro Setup`, progresso, `haspdinst.exe`), arranque da aplicação e a janela principal vazia (`Design1.DHP`). **Não é a instalação do utilizador** — é uma gravação de terceiros ("Jug no Computers"). Frames usados: `f_001`–`f_011` (1 frame/20 s, extraídos anteriormente), 26 frames por deteção de cena (`/tmp/emcad-frames2/scene_001`–`026`) e frames a tempos fixos `/tmp/emcad-frames3/t160|175|185|195|205|215|220.jpg`. As referências abaixo são tempos aproximados do vídeo (±2 s).

### 3.1 Sequência do vídeo

| Tempo aprox. | Frame | O que se vê [Observado] |
|---|---|---|
| 0–~100 s | `f_001`–`f_005`, `scene_001`–`010` | Explorador: pasta `emCADPro Dahao 2.10 Embroidery Punching System (Enhanced)`, instalador `EmCadPro_2.10.0.7070` (103 MB, 19/07/2023) |
| ~100–150 s | `f_006`, `scene_011`–`019` | Instalação: `emCADPro Setup — Installing`, `C:\Program Files (x86)\DAHAO\emCAD`, `haspdinst.exe`, atalho `emCADPro.lnk`; janela `3 - Key` (ficheiro do pacote; não analisada para execução) |
| ~160–190 s | `t160`, `t175`, `t185` | Transição/fade; ambiente de trabalho com o ícone `emCADPro` |
| ~195 s | `t195` | **Janela principal em chinês** (ver §3.2) |
| ~205–215 s | `t205`, `t215` | **Janela principal em inglês** (ver §3.2) — a língua foi mudada no menu Language |
| ~200–220 s | `f_011` | Menu **Help aberto**: `User Manual`, `Update`, `About emCAD` |
| ~220 s | `t220` | Fim da gravação (ecrã de transição) |

### 3.2 A janela principal — chinês (~195 s) e inglês (~215 s)

**Título [Observado]:** chinês `emCADPro大豪绣花制版系统[增强版-2.10.0.7070] - [Design1.DHP]`; inglês `emCADPro Dahao Embroidery Punching System[Enhanced-2.10.0.7070] - [Design1.DHP]`. Documento vazio, 0 pontos.

**Barra de menus — 15 itens, mesma ordem nas duas línguas [Observado]:**

| EN (t215) | ZH (t195) |
|---|---|
| File | 文件 |
| Edit | 编辑 |
| View | 查看 |
| Insert | 插入 |
| Drawing | 图形 |
| Display | 显示 |
| Transform | 变换 |
| Travel | 运行 |
| Stitch | 针迹 |
| Other | 其他 |
| Arrange | 排列 |
| Image | 图像 |
| Machine | 机器 |
| Language | 语言 |
| Window | 窗口 |
| Help | 帮助 |

A ordem e 11 dos 15 itens **coincidem** com o menu 129 da English.dll (§4.2): File, Edit, View, Insert, Stitch, Arrange, Image, Machine, Language, Window, Help. **Divergência [Observado]: os 5 menus `Drawing`, `Display`, `Transform`, `Travel` e `Other` visíveis no vídeo NÃO aparecem nas strings extraídas do menu 129** — nem os títulos nem os seus itens. Os itens do menu Travel existem como strings soltas (`Travel to Start/End`, `Travel by Object/Segment/Color/Function`, `Travel 1000 Stitches`), mas não como itens do menu 129. De onde vêm os 5 menus em falta é [Desconhecido] — hipótese: construídos em execução pelo núcleo ou noutro recurso; não provado. O bloco `Special / Motif / Make Program Split... / Design Repeat... / Options...` que no menu 129 surge entre os itens de Stitch e o Arrange corresponde, pela posição, ao menu `Other` do vídeo [Inferência].

**Barras de ferramentas [Observado]:** 3 filas por cima da área de desenho. Fila 1: operações de ficheiro (novo/abrir/guardar/imprimir), edição e ferramentas de objeto. Fila 2: ícones de tipos de ponto e costura, um dropdown de lantejoula (`金片A` em chinês / `SequinA` em inglês) e **dois grupos de botões A–H** (A B C D E F G H, duas vezes). Fila 3: controlos de objeto/sequência — seletores numerados 1–10, contadores e ângulo. Por cima da área de desenho, uma segunda barra estreita com ícones de ponto e valores (4, 0, 5, 0). **Os ícones individuais não têm rótulo visível nos frames** — a função de cada ícone é [Desconhecido] a partir do vídeo; só os grupos (ficheiro, ponto, lantejoula, A–H) são legíveis.

**Barra lateral esquerda [Observado, frame t215 ampliado]:** 4 colunas de ícones (~40 ícones). Coluna da direita: formas geométricas — linha, curva, arco, oval, retângulo, pentágono, espiral. Colunas centrais: ferramentas de lantejoula (ícones com setas para cima/baixo) e seletores de passo **1000 / 100 / 10 / 1**. Coluna da esquerda: seta de seleção, edição de nós, lápis/ziguezague, alvo, coração, **T de lettering**, paleta de cores, **STOP**, e ferramentas de edição. **A correspondência ícone↔função (qual o ícone de Input A/B/C ou de Complex Fill) não é determinável a partir dos frames** — [Desconhecido]. O menu Insert (§4.2) é a fonte fiável para localizar o Complex Fill, não a barra lateral.

**Área de desenho [Observado]:** grelha com réguas em mm (X −80 a +80, Y −20 a +20 visíveis), origem marcada a vermelho no centro, cursor em cruz. **Barra de cores em baixo:** seletor `Default` + 20 cores numeradas 1–20. **Barra de estado [Observado]:** `Coordination: X=17.23(17.23) Y=18.50(18.50) L=25.28`, `Stitch Position:0`, `Stitch Count:0`, `Zoom Faction:2.0` (sic, "Faction" no original), `Ready` (em inglês; `??` em chinês). Dois indicadores circulares (amarelo/azul) no canto superior direito da área de desenho, sem legenda legível.

### 3.3 Comparação com o manual V03 de 2015 (REA-03)

| Aspeto | Manual V03 (2015) | Vídeo 2.10.0.7070 (2023) | Veredito |
|---|---|---|---|
| Layout em 4 áreas (§1.1: Main Tool Bar; Tools for Editing and Generating Object; Design Area; Parking Tools Bar) | Descrito | Visível: 3 filas de ferramentas em cima, barra lateral esquerda, área de desenho, barra de cores em baixo | [Observado] — compatível |
| Input A = satin de largura variável, B = radial, C = largura igual; Complex filling §5.4 | Descrito | Menu Insert tem `Input A`, `Input B`, `Complex Fill`, `Input C` (menu 129, §4.2) | [Observado] — nomes iguais |
| Menu Language / mudança ZH→EN em execução | Não verificado nos excertos extraídos | Demonstrada no vídeo (t195 ZH → t215 EN) | [Observado] no vídeo; presença no manual [Desconhecido] |
| Dropdown de lantejoula (`SequinA`) e botões A–H (×2) | Não verificado nos excertos extraídos | Visíveis na fila 2 da barra de ferramentas | [Desconhecido] no manual |
| Atalhos Shift+M/I/N, U (Apêndice 1) | Documentados | Não testados no vídeo (nenhuma tecla premida nos frames) | [Desconhecido] na 2.10 |
| Menu Help: User Manual / Update / About emCAD | — | Visível em f_011 | [Observado] |

**Divergência de nomes a registar [Observado]:** o manual chama "Complex filling" ao método; o menu 129 e o diálogo 140 chamam-lhe **"Complex Fill"**; o marketing do fornecedor chama-lhe "Compound Filling". São três nomes para o mesmo conceito (REA-03 §3). O utilizador que procurar "Compound Fill" na interface não o encontra — o que existe é `Insert > Complex Fill`.

**O que os frames não mostram [Desconhecido]:** nenhum objeto desenhado, nenhum diálogo aberto (exceto o menu Help), nenhum preenchimento executado, nenhum tooltip de ícone, o conteúdo dos menus (só o Help foi aberto), e a barra de ferramentas depois de selecionar uma ferramenta.

## 4. English.dll — os 803 recursos

**Identidade [Observado]:** 3.874.816 bytes (3,7 MB), SHA-256 `2c1d5c036f70a44bab5368ee93452a1fee74c765341808b86ff254477ef2c33b` (igual ao REA-02). PE32, **0 exports** — é uma DLL só de recursos. Secções: `.text` 123.845 (6,597), `.rdata` 28.404 (4,994), `.data` 23.544 (3,829), **`.rsrc` 3.588.384 bytes (5,387)** — 92,6% do ficheiro são recursos — `.reloc` 26.974 (2,609). Imports (pefile): KERNEL32 (106), USER32 (88), GDI32 (23), WINSPOOL.DRV (3), ADVAPI32 (9), SHLWAPI (2), OLEAUT32 (3) — uma DLL de recursos com código residual [Observado].

**Versão [Observado, RT_VERSION]:** FileDescription `Dahao Punching System`, ProductName `emCAD.EXE`, FileVersion `2, 1, 0, 3239`, Copyright `(C) 2009`. Ou seja, a DLL de recursos ingleses tem versão interna **2.1.0.3239**, mais antiga que o 2.10.0.7070 do instalador — indício de que os recursos de interface não foram todos revistos na 2.10 [Inferência].

### 4.1 Recursos por tipo — 803 no total [Observado]

| Tipo | N.º | Bytes totais | Conteúdo |
|---|---|---:|---:|
| RT_BITMAP | 160 | 3.095.414 | Imagens de barra de ferramentas/ícones (86,3% dos recursos) |
| RT_ICON | 140 | 161.056 | Ícones |
| RT_GROUP_ICON | 105 | 2.590 | Grupos de ícones |
| RT_DIALOG | 200 | 215.532 | Diálogos (ver §4.3) |
| RT_STRING | 99 | 31.848 | Tabelas de strings — 649 strings extraídas |
| RT_CURSOR | 19 | 5.596 | Cursores |
| RT_GROUP_CURSOR | 17 | 368 | Grupos de cursores |
| RT_MENU | 6 | 8.414 | Menus (ver §4.2) |
| RT_ACCELERATOR | 2 | 528 | Atalhos de teclado |
| RT_VERSION | 1 | 556 | Versão (acima) |
| RT_MANIFEST | 1 | 86 | Manifesto |
| WAVE | 3 | 22.068 | Áudio RIFF/WAVE (ver §4.4) |
| Tipo 240 | 29 | 3.077 | Tipo não standard [Desconhecido] |
| Tipo 241 | 21 | 646 | Tipo não standard [Desconhecido] |
| **Total** | **803** | **3.588.384** | Confere com o REA de 21/12 (803 recursos) |

### 4.2 Menus — 6 recursos [Observado]

| ID | Conteúdo |
|---|---|
| 128 | **Menu principal em chinês** — 11 strings extraídas: File (文件/新建/打开/打印设置/最近文件/退出), View (查看/工具栏/状态栏), Help (帮助/关于 emCAD). É um menu reduzido, não o menu principal completo — [Desconhecido] a que janela pertence. |
| 129 | **Menu principal em inglês** — 197 strings extraídas; transcrição completa no Anexo A. Títulos de topo presentes no recurso: File, Edit, View, Insert, Stitch, Arrange, Image, Machine, Language, Window, Help (11). **Ausentes do recurso: Drawing, Display, Transform, Travel, Other** — os 5 menus visíveis no vídeo (§3.2) não estão nas strings do menu 129; os itens de Travel só existem como strings soltas (`Travel to Start/End`, `Travel by Object/Segment/Color/Function`, `Travel 1000 Stitches`). |
| 184 | Menu de contexto `Function(&F)` — Properties, Group, Ungroup, Branch, Lock, Unlock, Show, Hide, Hide Others, Reorder by Number, Unlock All, Show All |
| 196 | Menu de contexto `Object Property` — Property, Zoom Box, Show/Hide, Select Object Tool, Select All, Cut/Copy/Paste, Duplicate, Delete, Mirror In X/Y, Object Sequin Converting |
| 216 | Menu de contexto `Stitch List` — Black Text, MultiColored Text, Show Background, Move Stitch, Show All, Show Functions/Stitches, Insert/Edit/Clear Function, Edit Flag, Edit Speed |
| 217 | Menu de contexto `Move Or Paste Here` — Move Here, Paste Here |

**Nota de método:** a extração crua de strings UTF-16LE dos recursos de menu/diálogo produz artefactos — carateres CJK isolados no início de alguns itens (ex. `腵Design Properties...`). São bytes da estrutura do template de menu/diálogo lidos como texto, **não** texto real do menu. Os itens em inglês transcritos no Anexo A são os que sobrevivem a esta ressalva; os artefactos de 1 caratere foram ignorados na transcrição.

**Itens do menu Insert (id 129) [Observado] — a localização do Complex Fill:** `Input A`, `Input B`, **`Complex Fill`**, `Auto Applique`, `Lettering... (A)`, `Input C`, `Run`, `Triple Run`, `Motif Run`, `Manual`, `Triple Manual`, `Circle`, `Ring`, `Star`, `Template Design`, `Outline` — e ainda `Embroidery File`, `DOS Disk`, `Embroidery Disk`, `Border...`.

**Itens do menu Stitch (id 129) [Observado]:** `Generate Stitches (G)`, `Stitch Type` (Satin, Tatami, Zigzag, E Stitch, Easy Loop, Contour, Program Split, Motif Fill, Coil, Straight, Perpendicular Fill, Island Coil), `Stitch Effects...`, `Define Style...`, `Apply Style...`, `Object Properties...`, `Apply Current Properties`, `Auto Start and End`, `Small Stitches...`, `Sequin Hit Detection`, `Adjust Sequin Fixd Thread...`, `Switch Object Start and End`, `Control Point to Line/Curve Point`, `Photo to Stitches`, `Merge Overlapped Points of Drawing Vectors`, `Patch Convert Drawing Vectors`, `Resize Objects with no Regenerating Stitches`.

**Outros menus (id 129) [Observado]:** File tem `Input Image By Camera` (casa com `ProcessCamera`, §2.3) e `Capture Design Bitmap...`; View tem `Measure (M)`, `Zoom Box (B)`, `Grid...`, `Overview Window (Shift+V)`, `Stitch List (Shift+J)`, `Color/Object List (Shift+L)`, `Point and Stitch(TM) (Ctrl+I)`; Machine tem `Penetrations`, `Borers`, `Sequin Mode`, `Set Color`, `Stop`, `Inset Function`, `Clear Function`, `Edit Function`, `Select Mahine Format...` (sic), `Machien Fomrat Values...` (sic), `BIN Design Manage`, `Send Design by Network`; Language tem `Chinese` / `English`; Help tem `Online User Manual`, `Softwaer Update...` (sic), `About emCAD...`.

### 4.3 Diálogos — 200 recursos [Observado]

Todos os 200 diálogos têm strings extraíveis. Títulos identificados (amostra, com ID do recurso):

| ID | Título do diálogo |
|---|---|
| 139 | `Input C Property` |
| 140 | **`Complex Fill`** |
| 174 | `Make Pattern` |
| 182 | `Stitch List` |
| 200 / 350–357 | `Stitch Values` (vários) |
| 218 | `Stitch Length:` |
| 220 | `Offset Fraction` / `Partition Line` |
| 224 | `Toolbars` |
| 241 | `Auto Applique` (Guide Run / Track / Cover) |
| 251 | `Show Stitches` |
| 304 | `Print Options` |
| 307 | `DST、DSB File Open Options` |
| 319 | `Move Stitch` |
| 320 | `Fill Stitch` |
| 334 | `Select Border` |
| 346 | `Select by Stitch` |
| 358 | `Motif` (Symbol Set / Stitch Type) |

A lista completa de títulos está em `rea04/English-resources-strings.json` (200 diálogos, cada um com as suas strings). Os campos/controlo de cada diálogo não foram mapeados nesta sessão — só os títulos e as primeiras strings.

**Strings (RT_STRING, 649) [Observado]:** amostras relevantes: `Input Method C`, `Sequin Fill`, `Sequin Used`, `Sequin Type`, `Decease Image color` (sic, = Decrease), `Smooth Image Outline`, `About PDS`, `PDS DAHAO Sewing Design System`, `Stitch Spacing`, `Sewing Speed`, `Thread Used:`, `Bottom Thread Used:`, `emCAD has already been running!`, `Save pattern successfully!`, `Sequin Stitch Position`, `Convert selected jump to stain` (sic, = satin), `Convert selected stain to jump`. Contagens por palavra-chave nas 649 strings: `Sequin` 28, `Star` 18, `Satin` 6, `Input C` 5, `Tatami` 4, `Complex` 3, `Input A` 3, `Input B` 2, `Smooth` 1, `Photo` 0, `Decrease` 0.

### 4.4 Áudio — 3 recursos WAVE [Observado]

Três recursos WAVE confirmados como RIFF (`52494646...57415645`, cabeçalho `WAVEfmt `): IDs 347 (2.064 bytes), 348 (1.944 bytes) e 352 (18.060 bytes). **Não foi extraído nem ouvido nenhum conteúdo** — só o cabeçalho RIFF e o tamanho. É a primeira evidência de áudio no pacote e a única pista nova para a pergunta do som do clique (REA-03 §2.8: nada no manual; só `playSound="1"` nos .TPL). Se um destes WAVs for o som de clique, a confirmação exige ouvir o conteúdo num leitor — [Desconhecido] até lá. (Nota: um script intermédio classificou também bitmaps como "wave" por o tipo 3 ser RT_ICON; só os 3 RIFF acima são áudio.)

### 4.5 Carregamento em execução [Desconhecido, com indício forte]

Nada prova estaticamente que o `emCADPro.exe` carrega a English.dll em execução — a DLL **não aparece** nos imports legíveis do exe (REA-02 §2.3, tabela ofuscada). Indícios a favor [Inferência]: 11 dos 15 títulos do menu do vídeo coincidem com o menu 129 (mesma ordem); os títulos dos diálogos (Complex Fill, Input C Property) coincidem com os menus; os itens de Travel existem como strings soltas. Contra: os 5 menus Drawing/Display/Transform/Travel/Other não estão no recurso 129 (§3.2, §4.2), por isso a correspondência é parcial — a English.dll cobre parte da interface, não toda. O carregamento provável é por `LoadLibrary`/`AfxLoadLibrary` em execução (o exe importa `LoadLibraryA`/`GetProcAddress` — REA-02 §2.2), mas isso é [Inferência], não prova.

## 5. O que continua por confirmar (só com validação dinâmica em Windows licenciado)

- **Uso real das 55 funções MathLib** pelo núcleo (só `MatrixMove` é visível nos imports legíveis); assinaturas reais dos tipos `tag_POINT`, `tag_XFORM`, `tag_STITCHPOINT`, `_LineForm` (tamanhos/campos).
- **Ligação `emCADPro.exe → ImageProcessLib.dll`** e os parâmetros das 5 funções próprias (em especial `ImageCreateDesignObjectFunc` e `ImageDecreaseColorFunc`); que parte do OpenCV 2.4.3 é realmente chamada.
- **Correspondência ícone↔função** na barra lateral e nas 3 filas de ferramentas; conteúdo dos menus (só o Help foi aberto no vídeo); atalhos Shift+M/I/N na 2.10.
- **Conteúdo dos 3 WAVs** e se algum é o som de clique; onde se desliga o som (o manual não diz; `playSound="1"` nos .TPL é só uma pista).
- **Tipos 240/241** da English.dll (50 recursos, conteúdo [Desconhecido]).
- **Formatos auxiliares, classe A/B das paletas, manuais de cabeça única** — em aberto desde REA-02/03.
- **P0/P1** continuam bloqueados sem Windows licenciado e isolado; a pergunta sobre licença/dongle legítimo, feita em 01/01, continua sem resposta.

## 6. Ficheiros desta continuação (locais, não enviados)

- `~/workspace/emcadpro-rea/REA-04-exports-e-interface.md` — este documento
- `~/workspace/emcadpro-rea/rea04/MathLib-exports.json` — 55 exports + imports + secções (pefile)
- `~/workspace/emcadpro-rea/rea04/ImageProcessLib-exports.json` — 2.208 exports + imports + secções
- `~/workspace/emcadpro-rea/rea04/English-exports.json` — 0 exports + imports + recursos por tipo + 649 strings
- `~/workspace/emcadpro-rea/rea04/gdiplus-exports.json`, `zlib1-exports.json` — controlo (609 e 76 exports, iguais ao REA de 21/12)
- `~/workspace/emcadpro-rea/rea04/ImageProcessLib-strings.json`, `MathLib-strings.json` — strings com "OpenCV 2.4.3", caminhos de build e classes de diálogo
- `~/workspace/emcadpro-rea/rea04/English-resources-strings.json` — 6 menus, 200 diálogos, 649 strings
- `~/workspace/emcadpro-rea/rea04/English-wave-version.json` — 3 WAV RIFF + versão 2.1.0.3239
- `~/workspace/emcadpro-rea/rea04/rea04_plain_cv.json` — lista ordenada das 399 funções da API C do OpenCV
- `~/workspace/emcadpro-rea/scripts/rea04_exports.py`, `rea04_strings.py`, `rea04_engstrings.py`, `rea04_engwave.py` — scripts desta sessão

## Anexo A — Menu principal em inglês, id 129 (transcrição completa)

**File:** New (Ctrl+N), Open... (Ctrl+O), Close, Save (Ctrl+S), Save As..., Design Properties..., Print... (Ctrl+P), Print Preview, Print Setup..., Capture Design Bitmap..., Input Image By Camera, Recent Files, Exit.
**Edit:** Undo (Ctrl+Z), Redo (Ctrl+Y), Cut (Ctrl+X), Copy (Ctrl+C), Paste (Ctrl+V), Paste Drawing (As Vector / As Bitmap), Duplicate (Ctrl+D), Delete (Del), Resequence, By Selects, By Color..., Branching (I), Select All (Ctrl+A), Deselect All (X), Select By (Color / Stitch Type...), Selects On, Process, Colorways..., Object Split, Object Cut, Mirror, Mirror&Copy.
**View:** Measure (M), Show All, Design (O), Selected Objects (Shift+O), Previous View (V), Pan (P), Center Current Stitch (C), Redraw (R), Slow Redraw... (Shift+R), Zoom Box (B), Zoom, Zoom 1:1 (1), Zoom Factor... (F), Zoom In 2X (Z), Zoom Out 2X (Shift+Z), Grid..., Aim Grid (G), View by Color..., View by Machine Function, Chain/Moss, Stepp/Blatt, Schiffli Needles In/Out, Overview Window (Shift+V), Stitch List (Shift+J), Color/Object List (Shift+L), Team List, Letter Box, Point and Stitch(TM) (Ctrl+I), Toolbars, Design Options...
**Insert:** Embroidery Object — Input A, Input B, Complex Fill, Auto Applique, Lettering... (A), Input C, Run, Triple Run, Motif Run, Manual, Triple Manual, Circle, Ring, Star, Template Design, Outline; Embroidery File — DOS Disk, Embroidery Disk, Border...
**Drawing, Display, Transform, Travel:** os títulos e os itens destes 4 menus **não constam** das strings extraídas do menu 129 (§4.2) — só existem no vídeo e, no caso do Travel, como strings soltas (`Travel to Start/End`, `Travel by Object/Segment/Color/Function`, `Travel 1000 Stitches`). A origem destes menus é [Desconhecido].
**Stitch:** Generate Stitches (G), Stitch Type (Satin, Tatami, Zigzag, E Stitch, Easy Loop, Contour, Program Split, Motif Fill, Coil, Straight, Perpendicular Fill, Island Coil), Stitch Effects..., Define Style..., Apply Style..., Object Properties..., Apply Current Properties, Auto Start and End, Small Stitches..., Sequin Hit Detection, Adjust Sequin Fixd Thread..., Switch Object Start and End, Control Point to Line Point, Control Point to Curve Point, Photo to Stitches, Merge Overlapped Points of Drawing Vectors, Patch Convert Drawing Vectors, Resize Objects with no Regenerating Stitches.
**Other:** o título `Other` também não consta do menu 129; o bloco `Special / Motif (Make..., Select..., Use) / Make Program Split... / Make Sequin Fix Lines... / Make Lines for (User Defined Split) / Sequin Texture / Make Border... / Make Sequin Pattern... / Alphabet / Stitch Angles / Design Repeat... (Shift+W) / Options...` surge no recurso entre os itens de Stitch e o Arrange, e corresponde pela posição ao menu `Other` do vídeo [Inferência].
**Arrange:** Group (Ctrl+G), Ungroup (Ctrl+U), Lock (K), Unlock (Shift+K), Align (Left, Right, Top, Bottom, Horizontal Center, Vertical Center, Center), Make Same Size (Width, Height, Both), Space Evenly (Across, Down), Shaping (Weld, Intersect, Exclude, Front-Back, Back-Front, Flattern, Divide, Combine).
**Image:** Insert Drawing File...
**Machine:** Penetrations, Borers, Sequin Mode, Set Color, Stop, Inset Function, Clear Function, Edit Function, Select Mahine Format... (sic), Machien Fomrat Values... (sic), BIN Design Manage, Send Design by Network.
**Language:** Chinese, English.
**Window:** New Window, Cascade, Tile Horizontally, Arrange Icons.
**Help:** Online User Manual, Softwaer Update... (sic), About emCAD...

## Anexo B — A API C do OpenCV (399 nomes, lista ordenada)

Ver `rea04/rea04_plain_cv.json`. Primeiros 60, para referência: `cv2DRotationMatrix`, `cvAbsDiff`, `cvAbsDiffS`, `cvAdaptiveThreshold`, `cvAdd`, `cvAddS`, `cvAddWeighted`, `cvAlloc`, `cvAnd`, `cvAndS`, `cvApproxChains`, `cvApproxPoly`, `cvArcLength`, `cvAttrValue`, `cvAvg`, `cvAvgSdv`, `cvBackProjectPCA`, `cvBoundingRect`, `cvBoxPoints`, `cvCalcArrBackProject`, `cvCalcArrBackProjectPatch`, `cvCalcArrHist`, `cvCalcBayesianProb`, `cvCalcCovarMatrix`, `cvCalcPCA`, `cvCalcProbDensity`, `cvCanny`, `cvCartToPolar`, `cvCbrt`, `cvChangeSeqBlock`, `cvCheckArr`, `cvCheckContourConvexity`, `cvCheckHardwareSupport`, `cvCheckTermCriteria`, `cvCircle`, `cvClearGraph`, `cvClearHist`, `cvClearMemStorage`, `cvClearND`, `cvClearSeq`, `cvClearSet`, `cvClipLine`, `cvClone`, `cvCloneGraph`, `cvCloneImage`, `cvCloneMat`, `cvCloneMatND`, `cvCloneSparseMat`, `cvCmp`, `cvCmpS`, `cvCollectGarbage`, `cvCompareHist`, `cvComputeCorrespondEpilines`, `cvConvert`, `cvConvertScale`, `cvConvertScaleAbs`, `cvCopy`, `cvCopyMakeBorder`, `cvCountNonZero`, `cvCreateCameraCapture`, `cvCreateData`, `cvCreateFileCapture`, `cvCreateGraph`, `cvCreateGraphScanner`, `cvCreateHist`, `cvCreateImage`, `cvCreateImageHeader`, `cvCreateMat`, `cvCreateMatHeader`, `cvCreateMatND`, `cvCreateMemStorage`, `cvCreateRowHeader`, `cvCreateSeq`, `cvCreateSet`, `cvCreateSparseMat`, `cvCreateVideoWriter`, `cvCvtColor`, `cvCvtSeqToArray`.
