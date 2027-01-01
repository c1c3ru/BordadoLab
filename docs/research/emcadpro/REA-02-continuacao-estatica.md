# REA-02 — Continuação estática do emCADPro 2.10.0.7070

**Data:** 01/01/2027 · **Estado:** rascunho, não enviado ao Drive nem ao GitHub ·
**Base:** REA de 21/12/2026 (`emcad/REA/REA-emCADPro-mapeamento-arquitetural.md` + manifesto JSON) ·
**Escopo:** apenas análise estática. Nenhum binário foi executado, nenhum driver/certificado/registo foi instalado, nada do licenciamento HASP/Sentinel foi tocado, analisado para execução ou neutralizado. Os ficheiros `2-Key.exe`, `dongleext.exe` e `1 Test Mode Enable UAC Disable.exe` não foram executados nem analisados para execução — ficam fora do escopo, como no REA anterior.

## 1. Identidade — verificação por leitura direta

| Item | Valor verificado 01/01/2027 | REA 21/12 | Resultado |
|---|---|---|---|
| Instalador | `3-Setup_emCADPro_2.10.0.7070.exe`, 108.992.475 bytes, baixado do Drive (`emcad/`, id `1DOqI8y5uohc0SZ2A5DCx6Lj7ueLmaaou`) | 108.992.475 bytes | igual |
| SHA-256 instalador | `7b491f85dadc059678bc40d95804799b8f99e18f947933054d4aeddbca199256` | `7b491f85…199256` | **MATCH exato** |
| Tipo | PE32, NSIS-3 Unicode, método Deflate, Headers 26.134 bytes, Embedded Stub 43.520 bytes | NSIS-3 Unicode | confirmado |
| Membros extraídos | **174 ficheiros**, 16 diretórios, 128.411.549 bytes descomprimidos | 174 membros | **confirmado** |
| `emCADPro.exe` | SHA-256 `fe409f39ebba73d520d0fb2fbe8da3fb1313c9d71982c667a7114ae96fa2584e` | idem | **MATCH exato** |
| `English.dll` | SHA-256 `2c1d5c036f70a44bab5368ee93452a1fee74c765341808b86ff254477ef2c33b` | idem | MATCH |
| `MathLib.dll` | SHA-256 `d2ac31789e0a88e4f719a732ba089b9c1446bc4dce86f3f99c05dec72807bc38` | idem | MATCH |
| `ImageProcessLib.dll` | SHA-256 `dff35785e3e85de14416216c2580d72bd97ee5cec65f350ee64647e1dbb51860` | idem | MATCH |
| `gdiplus.dll` | SHA-256 `8199452af9e5289c126d0ff9d99f2302c52861ec49008702b7f95d64d316383c` | idem | MATCH |
| `updater.exe` | SHA-256 `747ad14e48a4ef5d7b40dfc4efe41d76e497fda6e4a1a7fbe419f86ebbc143d2` | idem | MATCH |
| `zlib1.dll` | SHA-256 `92b4e943a1cd10dda4f171ec767c37158ad3792c723802aad391e4e6c58057b4` | idem | MATCH |
| `hasp_windows_107479.dll` | SHA-256 `c3f98b928d3e904902259f0b217bcb197b84c638bd0dec65d7f7bf50a869daba` (só hash de ficheiro; sem análise de conteúdo) | não constava no manifesto | novo |
| `hasp_windows_demo.dll` | SHA-256 `4f4d862e88819e41330c3eb9f1b7b997be1231f64350cc9aa25ac9cee331df75` (só hash de ficheiro; sem análise de conteúdo) | não constava no manifesto | novo |

Ferramentas desta continuação: 7-Zip 24.09 (`7zz`, binário standalone), pefile 2024.8.26, Python 3.12. Extração e análise correram em sandbox (`run-sandboxed`), sem rede e sem execução do alvo.

### 1.1 Composição do pacote extraído (174 ficheiros)

| Diretório | Ficheiros | Conteúdo |
|---|---|---|
| raiz | 19 | `emCADPro.exe`, `English.dll`, `MathLib.dll`, `ImageProcessLib.dll`, `gdiplus.dll`, `zlib1.dll`, `updater.exe`, `Uninstall.exe`, `hasp_windows_107479.dll`, `hasp_windows_demo.dll`, `LangDLL.dll` (`$PLUGINSDIR/`), `emCAD.reg`, `settings.ini`, `settings_S.ini`, `SewConfig.ini`, 4 manuais PDF |
| `TCH/` | 60 | paletas de linhas (ver §4) |
| `Font/` | 7 | fontes `.dhf` (Arial, Batang, Caiyun, Hupo, Lishu, Xingkai, Xinwei) |
| `MFT/` | 7 | `001–007.mft` |
| `Template/` | 2 | `Normal.TPL`, `Factory.TPL` |
| `border/` | 3 | `Circle.bdr`, `Heart.bdr`, `Rectangle.bdr` |
| `motif/a/` | 16 | `001–016.mot` |
| `pattern/` | 20 | `01–20.pat` |
| `sequin/` | 29 | `01–29.seq` |
| `Driver/win10/` + `Driver/xp/` | 4 | `HASPUserSetup.exe`, `haspdinst.exe` em cada (só listados; sem execução nem análise) |
| `PDF_RD/` | 5 | manuais de importação de certificado (EN/ZH), `DAHAO.pfx` (não aberto nem importado) |
| `lng/` | 2 | `english.xml`, `chinese.xml` |

Manuais incluídos: `emCAD_User_Manual.pdf`, `emCAD_User_Manual_For_Single_Head_Machine.pdf`, `emCAD用户手册.pdf`, `emCAD单头机用户手册.pdf`.

## 2. Imports do `emCADPro.exe` — lacuna §6 fechada com diagnóstico preciso

O REA de 21/12 registou o inventário de imports do núcleo como incompleto: a ferramenta REA 7.2.0 recusou a tabela completa (`resource_constraint` em `main-inspect-pe-imports.json`, `main-inspect-pe-imports-expanded.json` e `main-inspect-pe-imports-expanded2.json`) e o pefile da altura só devolveu um subconjunto (23 nomes únicos, 30 descritores).

Nesta continuação, pefile 2024.8.26 **conseguiu percorrer** o diretório de imports — e explicou por que o inventário anterior falhou:

- **30 descritores de import, 23 DLLs únicas, 115 funções importadas legíveis.**
- **7 descritores com a tabela danificada:** pefile emite `Damaged Import Table information. ILT and/or IAT appear to be broken` com `OriginalFirstThunk`/`FirstThunk` inválidos (ex.: RVA `0x90a8161e`, `0xdc8ba692`, `0x4a49b04d`, `0x2bc575f4`, `0x63a7d349`, `0xa684e8b9`, `0x65ac0d5b`).
- **Delay imports ilegíveis:** `Too many errors parsing the Delay import directory. Invalid import data at RVA: 0x81385c`.
- **Aviso de empacotamento:** `Suspicious flags set for section 5. Both IMAGE_SCN_MEM_WRITE and IMAGE_SCN_MEM_EXECUTE are set. This might indicate a packed executable.`
- **Secções do PE** (`emCADPro.exe`, 6 secções, machine `0x14c`):

| Secção | Tamanho virtual | Entropia | Nota |
|---|---|---|---|
| `.text` | 7.505.244 | 8,000 | código; entropia máxima |
| `.rdata` | 974.731 | 8,000 | |
| `.data` | 591.680 | 7,999 | |
| `.vmp0` | 28.552 | 7,991 | nome convencional de secção VMProtect |
| `.rsrc` | 3.871.074 | 5,633 | recursos (única secção com entropia baixa) |
| `.protect` | 2.172.073 | 7,938 | |

- **Exports do exe:** 2 — `InitCrashReport`, `UnInitCrashReport`.
- **Padrão da tabela visível:** 2 descritores grandes (`KERNEL32.dll` com 57 funções e `USER32.dll` com 19) e 21 descritores com **exatamente 1 função cada** — padrão compatível com ofuscação de imports por protector (a tabela real não está exposta estaticamente). Isto é inferência a partir da forma da tabela, não prova de execução.

### 2.1 DLLs únicas declaradas (23) — confirmado

`ADVAPI32.dll`, `COMCTL32.dll`, `comdlg32.dll`, `dbghelp.dll`, `GDI32.dll`, `gdiplus.dll`, `hasp_windows_107479.dll`, `iphlpapi.dll`, `KERNEL32.dll`, `MathLib.dll`, `MSIMG32.dll`, `MSVCRT.dll`, `ole32.dll`, `OLEAUT32.dll`, `oledlg.dll`, `SETUPAPI.dll`, `SHELL32.dll`, `SHLWAPI.dll`, `USER32.dll`, `VERSION.dll`, `WINMM.dll`, `WINSPOOL.DRV`, `WS2_32.dll`.

Idênticas às 23 do REA anterior — **nenhuma DLL nova, nenhuma em falta**.

### 2.2 Funções visíveis por descritor (115 no total)

| Descritor | Funções legíveis |
|---|---|
| `KERNEL32.dll` (57) | TerminateThread, GetExitCodeThread, WaitForSingleObject, Sleep, CloseHandle, GetSystemTimeAsFileTime, IsBadReadPtr, GetCurrentThreadId, GetCurrentProcessId, EnterCriticalSection, InitializeCriticalSection, HeapFree, GetProcessHeap, HeapAlloc, DeviceIoControl, LocalFree, CreateFileA, LocalAlloc, InterlockedDecrement, InterlockedCompareExchange, CreateMutexA, ReleaseMutex, FormatMessageA, GetLastError, GetVolumeInformationA, GetEnvironmentVariableA, CreateThread, GetProcAddress, LoadLibraryA, TlsSetValue, TlsGetValue, TlsAlloc, SystemTimeToFileTime, GetSystemTime, FileTimeToSystemTime, GetCurrentProcess, TlsFree, GetModuleHandleA, ReadFile, WriteFile, GetFileSize, FindClose, GetLocalTime, SetErrorMode, FindFirstFileA, FindNextFileA, GetModuleFileNameA, InterlockedIncrement, HeapReAlloc, SearchPathA, CreateSemaphoreA, OpenSemaphoreA, ReleaseSemaphore, LeaveCriticalSection, DeleteCriticalSection, FreeLibrary, GetVersion |
| `USER32.dll` (19) | IsWindow, ShowWindow, GetClassNameA, GetWindowThreadProcessId, GetWindow, SetWindowPos, GetDlgItem, UpdateWindow, SetWindowTextW, GetWindowTextW, GetClientRect, GetWindowRect, SendMessageA, EnumWindows, GetDesktopWindow, MessageBoxW, GetWindowLongA, SetWindowLongA, DefWindowProcA |
| `KERNEL32.dll` (11) | TerminateThread, Sleep, GetTickCount, GetACP, GetOEMCP, GetCurrentProcess, GetCurrentProcessId, GetCurrentThread, GetLastError, GetSystemDefaultLCID, GetVersion |
| `KERNEL32.dll` (2) | GetModuleHandleA, GetProcAddress |
| `KERNEL32.dll` (1) | GlobalFlags |
| `USER32.dll` (1) | MessageBoxA |
| `USER32.dll` (1) | GetWindowDC |
| `MSVCRT.dll` (1) | strncmp |
| `SETUPAPI.dll` (1) | SetupDiEnumDeviceInfo |
| `ADVAPI32.dll` (1) | GetUserNameA |
| `ADVAPI32.dll` (1) | RegOpenKeyExA |
| `COMCTL32.dll` (1) | InitCommonControlsEx |
| `COMCTL32.dll` (1) | _TrackMouseEvent |
| `MathLib.dll` (1) | `?MatrixMove@@YAXNNAAUtag_XFORM@@@Z` |
| `SHELL32.dll` (1) | ExtractIconW |
| `hasp_windows_107479.dll` (1) | ordinal 14 (só ordinal; sem nome — registado como facto, sem análise do conteúdo) |
| `dbghelp.dll` (1) | SymFunctionTableAccess |
| `GDI32.dll` (1) | GetMapMode |
| `MSIMG32.dll` (1) | TransparentBlt |
| `comdlg32.dll` (1) | GetFileTitleW |
| `WINSPOOL.DRV` (1) | DocumentPropertiesW |
| `SHLWAPI.dll` (1) | PathRemoveExtensionW |
| `oledlg.dll` (1) | OleUIBusyW |
| `ole32.dll` (1) | CoCreateGuid |
| `OLEAUT32.dll` (1) | SafeArrayAccessData |
| `gdiplus.dll` (1) | GdipLoadImageFromFileICM |
| `WS2_32.dll` (1) | inet_ntoa |
| `WINMM.dll` (1) | PlaySoundW |
| `iphlpapi.dll` (1) | GetAdaptersInfo |
| `VERSION.dll` (1) | GetFileVersionInfoSizeW |

### 2.3 O que isto fecha — e o que não fecha

**Fecha:** a lacuna "inventário incompleto" passa de "ferramenta recusou" para um diagnóstico verificável — a tabela de imports está parcialmente danificada/ofuscada (7 descritores com ILT/IAT inválidos, delay imports ilegíveis, secções `.vmp0` + `.protect` com entropia ~8,0). O número 115 é o total **legível**, não o total real.

**Não fecha:** o conjunto real de imports não é recuperável por análise estática. Em particular, só **1 função** de `MathLib.dll` é visível (`MatrixMove`, nome C++ decorado) apesar de a DLL exportar 55 funções — as restantes chamadas não estão na tabela legível. Da mesma forma, `ImageProcessLib.dll` (2.208 exports), `English.dll` e `zlib1.dll` **não aparecem como imports do exe** na tabela legível: as ligações continuam por hipótese, como no REA anterior. **Não inferir ausência de dependência a partir desta tabela.** A confirmação das ligações reais exige análise dinâmica em ambiente Windows licenciado e isolado (P1, §6).

### 2.4 Nota de método (erros meus, corrigidos nesta sessão)

- A primeira versão do script de imports usou um dicionário por nome de DLL e colapsou os descritores duplicados (cada DLL ficava com 1 função). Detetado na revisão dos números, corrigido para lista de descritores e repetido — os números acima são da segunda corrida.
- `py7zr` não abre instaladores NSIS (`Bad7zFile: not a 7z file`). O `apt-get install p7zip-full` não concluiu (repositório sem o pacote / `apt-get update` lento; processo terminado por mim). A extração foi feita com o binário standalone 7-Zip 24.09 (`7zz`) obtido do GitHub (`ip7z/7zip`, release 24.09).

## 3. Ficheiros auxiliares — inventário verificado

Os 8 ficheiros-amostra do REA anterior foram **identificados por nome** nesta continuação e conferem em tamanho, SHA-256 e entropia:

| Extensão | Ficheiro identificado | Bytes | SHA-256 | Entropia | REA 21/12 |
|---|---|---|---|---|---|
| `.dhf` | `Font/Arial.dhf` | 51.360 | `afac319cdf384fe474bb754578ecb8abf8c8e7c8dc29631162afb09fb59f08c9` | 6,290 | igual |
| `.mft` | `MFT/001.mft` | 1.344 | `30f36c66e41719687e71f03e59e205d4cf9fd3284b2c7769a6e8a1b160bc9cf9` | 0,741 | igual |
| `.tch` | `TCH/Default.tch` | 1.224 | `4379b1a12e48434072d700ec86b5148d6c2c2f1e8c77b8631382e69d13ec50a3` | 3,251 | igual |
| `.tpl` | `Template/Normal.TPL` | 57.658 | `687ef82daa4f891e862d0e739aa8cf58046a32f0c0ad9186264374f45c701afd` | 3,556 | igual |
| `.bdr` | `border/Circle.bdr` | 612 | `f4b2f0ea2c1c1b6b8a18e56477f85b6defccc25c529a94d915e3be689f2138cc` | 3,324 | igual |
| `.mot` | `motif/a/001.mot` | 14.864 | `9ffa8b09eec497d7c2f2f91c3803f15c8c643408461778a6d40730b828beed7a` | 1,931 | igual |
| `.pat` | `pattern/01.pat` | 516 | `8786ee3bd96f6c960f382dcecd40d9f194481e201eb8a46ac81dfb8f10c0ea48` | 2,947 | igual |
| `.seq` | `sequin/01.seq` | 324 | `4b9262a24449cc9453501ae7c3731c1c8e9ab4e08b1689fb5c56b9826a9f5bf4` | 2,213 | igual |

Nota: os ficheiros `.tpl` e o `.tch` de amostra começam com BOM UTF-16LE; os restantes têm prefixo binário não identificado. Os formatos `.dhf`, `.mft`, `.bdr`, `.mot`, `.pat` e `.seq` continuam **não identificados** — só tamanho, hash e entropia. Nenhum deles foi interpretado além disso.

## 4. Paletas `.tch` — verificação reproduzida

Corrido `verificar.py` (reprodução com caminhos absolutos; a corrida original falha fora do diretório por usar `paletas.csv` relativo) contra os 60 `.tch` **extraídos nesta sessão**:

- **Resultado: PASS.** 60 ficheiros, 17.189 linhas, estados `ok` 17.183 / `ambiguo` 5 / `rgb_invalido` 1 — exatamente os valores do REA anterior.
- **Regeneração byte-idêntica:** `paletas.py` corrido sobre os `.tch` extraídos reproduz `paletas.csv` byte a byte (`cmp` sem diferenças; 2.130.303 bytes).
- **Vírgulas finais confirmadas:** 32 registos com um campo vazio extra, 381 com dois — igual ao README do REA.

### 4.1 Exceções (6 linhas, identificadas)

| Ficheiro | Linha | Caso |
|---|---|---|
| `Angelking.tch` | 637 | `Caf?A` — 3.º campo termina em `?A`, classe vazia |
| `Coats Sylko Polyester Brazil.tch` | 181 | `Caf?A` — idem |
| `Fufu Rayon.tch` | 349 | `Macram?A` — idem |
| `Pearl Yacht.tch` | 159 | `Caf?A` — idem |
| `Pearl Yacht 101-3.tch` | 159 | `Caf?A` — idem (mesmo registo duplicado em dois ficheiros) |
| `Madeira PolyNeon 40.tch` | 136 | `rgb_invalido` — campo verde `59  1` (dois números separados por espaços); hex vazio |

**Em aberto (inalterado):** o significado da classe A/B e a reação do programa a estas exceções; os rótulos das colunas. A interpretação de `?A` como sufixo de nome (e não classe) continua por confirmar — nenhuma reparação foi feita nos dados.

## 5. Configurações e templates — verificação reproduzida

| Ficheiro | Verificado 01/01/2027 | REA 21/12 |
|---|---|---|
| `Template/Normal.TPL` | XML válido, raiz `Template`, **310 elementos, 81 tipos**; tags mais frequentes: `Mode` 100, `Auto_Spacing_Values` 22, `BaseLine` 20, `offsetlist` 16, `Offset` 8, `Motor` 8, `Satin` 2, `Tatami` 2 | igual (310/81) |
| `Template/Factory.TPL` | XML válido, raiz `Template`, **310 elementos, 81 tipos** — **novo:** não estava documentado no REA; difere de `Normal.TPL` a partir do byte 611 (linha 6), SHA-256 `97bb456b6ba3c850a50599bc40aabd59c6968b5926761c6463ecee54553aa4de` | não documentado |
| `settings.ini` | 782 bytes, 6 secções (`UPDATER`, `UPDATEINFO`, `APPLICATION`, `CONNECTION`, `PROXY`, `NOTIFY`), 39 chaves; SHA-256 `98f7e52018705da34488589e0b05f8de9718f1180d771a2df3e315720f6b64a1` | 6 secções, 39 chaves |
| `settings_S.ini` | 784 bytes, 6 secções, 39 chaves; SHA-256 `f5e0309fbf91e8c0c484626a4d6c1ff1361822d98ed2cd870e990f73ed202d49` | 6 secções, 39 chaves |
| `SewConfig.ini` | 0 bytes, vazio; SHA-256 `e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855` | vazio |
| `lng/english.xml` | **XML inválido reproduzido:** `not well-formed (invalid token): line 164, column 274` | igual |
| `lng/chinese.xml` | SHA-256 `5af319d4b7289c317e5694e499a7ba062bf2d2098d7250becd3673d52d07fcfe` (não validado como XML nesta sessão) | não documentado |
| `emCAD.reg` | SHA-256 `3f77d9f30c8f6808e44032dce7cee3d100126cacfc424d2d61b74d9c3293e9e1` (só inventário; conteúdo não interpretado) | — |

### 5.1 Diferenças novas

- **`settings.ini` vs `settings_S.ini`:** diferem numa única linha — o URL de atualização: `http://www.dahaobj.com/download/emcad/update/updatefile.xml` vs `.../emcad_s/update/updatefile.xml`. O sufixo `_S` corresponde a um canal de atualização distinto. Valores das restantes 38 chaves não foram comparados individualmente nem reproduzidos aqui.
- **`english.xml`, causa raiz do erro:** na linha 164, o texto de `IDS_RESTORE_EXPLANATION` (mensagem do atualizador sobre restauro de versão anterior) contém a sequência literal `</<input type="password" ><i` — markup não escapado dentro do texto. É isto que o parser rejeita na coluna 274. O ficheiro tem 184 linhas, 18.867 caracteres. Nenhum reparo foi feito. A causa é do conteúdo, não da codificação (UTF-16LE descodificado corretamente).

## 6. O que mudou face ao REA de 21/12

| # | Mudança |
|---|---|
| 1 | **Instalador re-verificado por download independente:** SHA-256 confere; extração NSIS reproduzida (174 membros, 7-Zip 24.09 em vez de 26.06). |
| 2 | **Imports do núcleo diagnosticados, não só listados:** 115 funções legíveis em 30 descritores / 23 DLLs, com 7 descritores danificados, delay imports ilegíveis e aviso de executável empacotado. A recusa anterior (`resource_constraint`) fica explicada. |
| 3 | **8 amostras auxiliares identificadas por nome** (antes só extensão/tamanho/hash). Todas conferem. |
| 4 | **Paletas re-verificadas contra ficheiros extraídos de novo** (não só contra o CSV herdado): PASS + regeneração byte-idêntica + contagens de vírgulas finais confirmadas. |
| 5 | **`Factory.TPL` documentado** (310 elementos, 81 tipos; difere de `Normal.TPL`). |
| 6 | **Causa raiz do erro de `english.xml`** identificada (markup literal em `IDS_RESTORE_EXPLANATION`, linha 164). |
| 7 | **Diferença `settings.ini`/`settings_S.ini`** identificada (URL de atualização `emcad` vs `emcad_s`). |
| 8 | **Hashes SHA-256 novos** para `hasp_windows_107479.dll`, `hasp_windows_demo.dll`, `Factory.TPL`, `settings.ini`, `settings_S.ini`, `SewConfig.ini`, `lng/english.xml`, `lng/chinese.xml`, `emCAD.reg` (só inventário). |
| 9 | **Manifesto JSON recuperado:** o download inicial via Drive devolveu ficheiro de 0 bytes; o conteúdo foi recuperado por redireção do stdout e validado como JSON — 29 entradas de evidência (24 com sucesso + 5 incompletas/indisponíveis, exatamente como o `.md` resume). |
| 10 | **Nada contradiz o REA anterior.** Nenhum hash, contagem ou estado verificado divergiu. |

## 7. O que continua incompleto

- **Imports reais do exe:** só 115 funções legíveis; o conjunto real está oculto pela proteção (secções `.vmp0`/`.protect`, tabela danificada). Não é fechável por via estática.
- **Ligações funcionais:** `ImageProcessLib.dll`, `English.dll`, `zlib1.dll` e `updater.exe` continuam hipóteses (presentes no instalador, sem aresta declarada no exe legível). `MathLib.dll` só mostra 1 import visível (`MatrixMove`) apesar de 55 exports.
- **Formatos auxiliares:** `.dhf`, `.mft`, `.bdr`, `.mot`, `.pat`, `.seq` continuam sem identificação de formato; só existem hashes/entropias de uma amostra por extensão (as restantes 100+ amostras por tipo não foram inventariadas individualmente).
- **Paletas:** classe A/B, rótulos de coluna e comportamento do programa perante as 6 exceções continuam em aberto.
- **`english.xml`:** erro explicado, não reparado; `chinese.xml` não validado.
- **Manuais:** o manual de cabeça única não foi lido (limitação herdada: `pdftotext` sem suporte a Adobe.PubSec). Os manuais em inglês/chinês não foram extraídos nesta sessão.
- **Sem validação dinâmica:** nenhum fluxo (importação/exportação DHP/DST/DHA, edição, renderização, preenchimento Tatami/Satin) foi observado em execução.

## 8. Próximo passo — P0/P1 (precisa de Windows licenciado e isolado)

| Prioridade | Tarefa | Critério de aceite |
|---|---|---|
| P0 | Inventário de formatos públicos DST/DSB e amostras DHP/DHA criadas com licença autorizada | Hashes e casos de teste sintéticos; nenhum dado de licença capturado |
| P1 | Validar fluxos normais em ambiente Windows licenciado e isolado | Registar importação/exportação, edição, renderização, preenchimento (Tatami/Satin/Compound) e testes de regressão; sem modificação de controlos de licença |
| P1 | Confirmar as ligações funcionais por observação dinâmica | Arestas `emCADPro.exe → ImageProcessLib.dll / English.dll / zlib1.dll / updater.exe` confirmadas ou refutadas por execução, não por presença no instalador |
| P2 | Revisão independente das hipóteses de ligação e formatos | Separação de observações, inferências e desconhecidos; registar divergências |

**Bloqueio explícito:** P0/P1 não avançam sem um ambiente Windows com licença legítima do emCADPro (a pergunta foi feita ao utilizador em 01/01 e continua sem resposta). Sem isso, o REA fica no estado estático documentado aqui.

## 9. Ficheiros desta continuação (locais, não enviados)

- `~/workspace/emcadpro-rea/REA-02-continuacao-estatica.md` — este documento
- `~/workspace/emcadpro-rea/3-Setup_emCADPro_2.10.0.7070.exe` — instalador (SHA-256 verificado)
- `~/workspace/emcadpro-rea/extract/` — 174 ficheiros extraídos (123 MB)
- `~/workspace/emcadpro-rea/extract-list.txt` — lista de membros
- `~/workspace/emcadpro-rea/emCADPro-imports.json` — inventário de imports (pefile)
- `~/workspace/emcadpro-rea/aux-inventory.json` — hashes/entropia das 8 amostras (+ `Rectangle.bdr`, `sequin/02.seq` de controlo)
- `~/workspace/emcadpro-rea/configs-check.json` — verificação TPL/INI/XML
- `~/workspace/emcadpro-rea/paletas-regen.csv` — regeneração byte-idêntica de `paletas.csv`
- `~/workspace/emcadpro-rea/scripts/` — `pe_imports.py`, `file_inventory.py`, `check_configs.py`, `verify_paletas_abs.py`, `extract_nsis.py`
- `~/workspace/emcadpro-rea/venv/` — pefile 2024.8.26 + py7zr (só para esta análise)
- `~/workspace/emcadpro-rea/REA-emCADPro-mapeamento-arquitetural.json` — manifesto 21/12 recuperado e validado (29 entradas)
