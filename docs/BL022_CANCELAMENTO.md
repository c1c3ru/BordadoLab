# BL-022 (#35) — cancelamento de operações, recorte 1

## Uso e limites

Enquanto a importação, a comparação, a simulação (Tatami, adornos e
cobertura) ou a gravação CSV estiver em execução, use **Cancelar operação**.
A solicitação é cooperativa: uma chamada de E/S, expressão regular,
ordenação ou cópia vetorial em andamento não é interrompida à força.
O botão deixa de aceitar novo pedido e a operação libera a interface
somente ao terminar. A importação cancelada não reaproveita a arte anterior;
a simulação cancelada não disponibiliza um plano parcial. A comparação
cancelada não abre seu relatório; um CSV interrompido antes da última verificação que inicia a transferência definitiva não fica
no destino, e os arquivos existentes são preservados. Depois dessa verificação,
uma solicitação concorrente não desfaz o salvamento concluído.

Fechar a janela durante uma operação solicita cancelamento, quando
disponível, e impede o descarte de controles. Após o término, feche novamente.
A gravação DST e a inspeção DST continuam no fluxo anterior: não ativar
cancelamento nelas até reconciliar #31. A pintura da prévia ainda não foi
otimizada. Nenhuma mudança no codificador, na reserva ou nos limites.

## Medição sintética de host

25/12/2026 UTC, Linux x64 virtualizado (AMD EPYC 9V45, 9 CPUs
visíveis, aproximadamente 10 GB RAM visíveis), SDK 10.0.405. Uma execução
por caso em processo separado, incluindo JIT; tempo de plano+cobertura
e pico de memória do processo até a construção do CSV. Não são metas,
benchmarks estatísticos nem medições de responsividade WinForms.

Todos os casos são quadrados, Tatami com espaçamento e passo de 0,5 mm,
dois adornos de 1 mm com folga 0,1 mm. Nenhuma arte de cliente.

| Caso | Trajetos / posições Tatami | Lantejoulas / miçangas | Base ms / MiB | Recorte ms / MiB |
| --- | ---: | ---: | ---: | ---: |
| 30 mm | 60 / 3.660 | 411 / 411 | 20 / 33,7 | 19 / 33,6 |
| 120 mm | 240 / 57.840 | 6.782 / 6.781 | 34 / 45,3 | 30 / 44,9 |
| 350 mm | 700 / 490.700 | 58.262 / 58.261 | 108 / 96,5 | 97 / 98,9 |

As contagens, ausência de avisos de cobertura e SHA-256 dos CSVs completos
permaneceram iguais na base 291e35f e no recorte. A variação de tempo
não comprova ganho de desempenho.

| Caso | SHA-256 CSV (UTF-8, LF em Linux) |
| --- | --- |
| 30 mm | ca77cf9a2e56656d2782d4585620ac6bb4eabcda3cb0be1d5da2c3467f6da2eb |
| 120 mm | 77a5f07e78c80a705b1d8f8281b8900f5ffcdb5872a0ab11a0754eae2c12f5b6 |
| 350 mm | 09dd87afce9a2e924259a8dc91284976c1c7518f33c26eb4deb98f6b9b00470f |

Reprodução: `dotnet run --project tools/Bl022Bench -c Release -- small`
(trocar por `typical` ou `near-limit`). Para base histórica, após checkout
isolado, compilar o mesmo harness com `-p:CorePath=/caminho/base/Core/Core.csproj`.
O harness não gera arquivos de máquina.

## Verificação e QA restante

RED: 110/115 (contratos ausentes), depois 115/116 para importação.
GREEN final: 117/117 sintéticos, 34/34 governança; build de alvo
Windows sem avisos/erros. Regressão privada não executada nesta cópia.
As duas fixtures DST continuam byte-idênticas ao controle, com leitura
independente por pyembroidery e verificação de coordenadas/grupos.
Revisor independente: 116/116 no recorte anterior ao teste adicional,
4/4 contratos de UI, hashes de DST preservados; uma prova com 10.000
pontos cancelou durante a escrita (ponto 5.000), constatou temporário,
remoção, original intacto e retentativa completa. Reproduzido também
na suíte final com uma lista sintética controlada.

Em Windows real, registrar versão, commit, DPI, resolução, hardware e
medir pintura/redimensionamento (incluindo zoom ajustado), duração e
latência entre clicar Cancelar e retorno ao estado ocioso para cada
tamanho. Repetir abrir/calcular/cancelar/fechar, verificar a tentativa
seguinte, controlar colisões e arquivos temporários em pasta própria.
Repetir depois de integrar #31; só então avaliar metas na plataforma
alvo e completar #35. #34 e #6 permanecem independentes; não executar
na máquina de bordado.

## Recorte 2 — DST, após integração de BL-018

Base 725840a, PRs #49–#54 integrados; CI da main 51700812436 aprovado.
Este recorte estende o mesmo botão de operação para leitura DST, codificação
de linha/adornos, conferência de sequência e prévia, e gravação verificada
BL-018. A E/S de gravação/releitura agora fica no worker; antes de mover o
temporário, conferir novamente o token. Em cancelamento, tenta-se limpar
o temporário desta tentativa; erros de limpeza de IO/permissão não ocultam
a causa original. Se cancelar após o ponto de não
retorno, o arquivo já confirmado permanece. Os diálogos modais mantêm
Cancelar próprio; não interrompemos chamadas individuais de disco ou sort.

O token não altera nenhuma coordenada, grupo, cabeçalho ou regra de validação.
O verificador continua independente e necessário, incluindo recusa de
divergência, nome experimental, colisão e preservação de outros arquivos.

RED 139/144, GREEN preliminar 144/144 sintéticos na base integrada; 53 casos de
governança (52 aprovados, 1 omitido por PowerShell ausente). Build Windows alvo
Linux aprovado sem avisos/erros; regressão privada pendente. As seções
BL-021 e BL-022/recorte 1 da SPEC foram recuperadas das respectivas
árvores testadas, sem retirar a documentação integrada de outras issues.
A medição de pintura/zoom, ciclos reais de cancelamento no Windows e
homologação física continuam pendentes.

Revisão independente sem bloqueio importante (144/144 no recorte
preliminar e hashes de controle preservados). Sugestões aplicadas:
verificar token novamente após cada diálogo, distinguir falha de limpeza e
adicionar cancelamento durante a reconstrução da expectativa BL-018 em
arquivo temporário já escrito; retentativa e arquivos existentes preservados.
Verificação final 145/145 sintéticos, 52/53 governança (1 omitido: pwsh
ausente), build Desktop zero avisos/erros; UiTests compilou para alvo Windows.
Ambos controles DST f70e9e… e f46f74… permanecem byte-idênticos e o leitor
independente pyembroidery passou. CI Windows e QA real de cancelamento/
pintura ainda necessários. Nenhum arquivo de produção.

## Recorte 3 — regressão WinForms após integração do #55

Base ed524c7. O harness `UiTests` usa um adaptador de teste ao redor do
importador PLT real. O adaptador lê uma arte válida e aguarda um sinal de
liberação, com prazo máximo de 15 s. Mesmo quando recebe cancelamento,
devolve o desenho lido: a interface de produção precisa recusar essa
resposta tardia. O teste não simula tempo de disco nem modifica o aplicativo.

Após as 11 verificações anteriores, o runner cria um plano válido, inicia
nova importação e aciona o botão Cancelar. Confere que os comandos ficam
indisponíveis até liberar o worker, que nenhum plano antigo é exportável
e que a mensagem textual indica cancelamento. Reabre o exemplo e repete
o ciclo usando o fechamento da janela (deve solicitar cancelamento sem
descartar controles). Por fim, recalcula e confere as opções de exportação
de linha. Não abre destino nativo nem escreve saída de máquina.

O teste estático de registro falha sem o novo cenário na entrada do runner;
a execução efetiva das asserções ocorre em Windows no CI existente. A
prévia, latência sob carga, outros workers e estação Windows do operador
continuam pendentes; não interpretar o prazo do adaptador como meta de
desempenho. #35 permanece aberta. Nenhum dado de cliente ou arquivo de máquina.
