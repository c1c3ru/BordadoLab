# BL-021 (#34) — regressão de fluxos WinForms

## Execução

Em Windows x64 com SDK .NET 10, na raiz do repositório:

```powershell
dotnet run --project UiTests -c Release
```

O harness abre apenas sua própria instância da MainForm, na thread STA
com loop real de mensagens. Usa o exemplo versionado e dois PLT
sintéticos em pasta temporária exclusiva, removida ao final. Pressionar
botões é simulado por eventos reais dos controles (`PerformClick`);
seleções de caixas são feitas programaticamente. Nenhuma interação com
máquina, arquivo privado, periférico, ou janelas de outros processos.

O retorno de um seletor nativo é exercitado pela mesma continuação
`LoadDrawing` usada em produção. Não há automação de seletor nativo.
O watchdog encerra exclusivamente o processo do harness em caso de
bloqueio (90 segundos); o workflow também limita o passo a 3 minutos.
A suíte não tem tratamento que converta timeout/erro em aprovação.

## Cobertura

- Estado inicial, disponibilidade separada dos botões Comparar e Visualizar
  DST, importação pelo botão Abrir exemplo, seleção inicialmente vazia.
- Sete combinações de materiais, disponibilidade correta dos três salvamentos.
- Cancelar revisão de cobertura e cancelar mapeamento de adornos sem abrir
  diálogo de destino; códigos vazios, iguais e diferentes, aviso textual
  de ausência de evidência física. Nenhum encoder foi alterado.
- Reserva obrigatória para exportar adornos e invalidação ao alterar medida.
- Segunda arte sintética, tentativa inválida após válida, reabrir exemplo.
- Nomes acessíveis e controles selecionáveis (TabStop/CanSelect), inclusive
  os quatro campos do dosador. Os controles são verificados em execução,
  mas não se simula a tecla Tab no sistema operacional.

## Evidência e pendências

O guard estático da presença de execução real no workflow falhou na base
e passou após adicionar o passo. A compilação cruzada Linux do harness
para Windows foi executada; não é evidência de execução do WinForms.
Os resultados da execução real em Windows são os logs do novo passo do CI;
registrar falhas, não ocultá-las. O próprio harness imprime commit quando
GITHUB_SHA está disponível, Windows, DPI e área de trabalho.

Antes de fechar a issue, executar em sessão gráfica interativa, em Windows
cliente, DPI 100%, 125% e 150%, inclusive tamanho mínimo; testar seletores
de arquivo, cliques de comparação/inspeção, foco e navegação real por teclado,
alertas sem depender de cor, leitor de tela e capturas de tela sintéticas.
Verificar a base integrada com #31 e #35. Nenhum resultado do harness
habilita uso em máquina, DHE ou produção.

Verificação local 25/12/2026 UTC, SDK 10.0.405, base 291e35f:
110/110 testes sintéticos de Core, 34/34 testes de governança e ambas
compilações (Desktop e UiTests) zero avisos/erros. O sample está presente
na saída do harness. Os dois DST de controle permanecem byte-idênticos,
leitura independente pyembroidery aprovada. Regressão privada pendente.
Revisão independente não encontrou bloqueio concreto por inspeção; confirmou
o isolamento do watchdog, a rota dos diálogos e a presença do sample. Nem
o autor nem o revisor executaram a interface no Windows local; o CI novo
é a próxima evidência.
