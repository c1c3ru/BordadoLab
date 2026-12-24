# BL-005 — Plano de correlação por material (recorte 2)

**Estado: especificação DHE não comprovada.** Complementa [recorte 1](DHE_EVIDENCE_BL005.md) e não fecha #5. Base consultada: main 53e6fee, que integra BL-009 (simulação de linha, lantejoulas e miçangas). O desenho de teste não é o produto: o operador deve poder importar uma arte compatível e escolher os materiais independentemente da amostra.

## Evidência documental e implicações

- [Wilcom — File handling, EmbroideryStudio 2025](https://docs.wilcom.com/embroiderystudio/27/en/OnlineHelp/Release/rn-27-notes/rn-27-notes-24.htm): DHE suporta oito variedades de miçangas e oito de lantejoulas por dispositivo; alerta para incompatibilidades de arquivos de terceiros. Isso descreve capacidade do formato, não a configuração instalada na A15.
- [Wilcom — Sequin & bead export](https://docs.wilcom.com/embroiderystudio/28/en/ProductHelp/Applied/decoration-production/decoration-production-9.htm): separa as intenções de aplicação no desenho do mapeamento feito ao exportar. DST Dahao usa protocolo diferenciado. Não comprova que DHE use os mesmos bytes.
- [Wilcom — Assign sequin/bead device slots](https://docs.wilcom.com/embroiderystudio/28/en/ProductHelp/Applied/decoration-production/decoration-production-12.htm): a associação do adorno ao dispositivo pode ser alterada na exportação sem mudar o desenho; a codificação depende do controlador.

Consequência para o BordadoLab: manter geometria, tipo de material, seleção do operador, dispositivo físico e formato de exportação como contratos distintos. A simulação atual não determina agulha, alimentação, fixação, sequência ou corte de produção. Não assumir que a escolha física na tela da máquina pode remapear qualquer arquivo: confirmar no equipamento e na documentação da instalação.

## Matriz mínima de evidência (a obter, não executada)

Usar arte sintética sem conteúdo de cliente, elaborada em ferramenta autorizada. A cada exportação preservar desenho, versão do exportador e opções; comparar somente arquivos de referência gerados de modo legítimo. Não gerar DHE experimental.

| Caso | Alteração isolada | Evidência que procurar |
| --- | --- | --- |
| C0 | Linha simples, um único trajeto conhecido | Dimensões, origem, pontos e fim, par DHE/DST |
| C0R | Reexportação idêntica de C0 | Distinguir variação incidental de conteúdo |
| C1 | Mesmo desenho, translação conhecida | Campo que acompanha posição, se existir |
| C2 | Mesmo desenho, dimensão alterada | Campo que acompanha extensão/escala, se existir |
| C3 | Mesmo contorno, somente lantejoulas | Contagem e tipo conforme relatório do exportador |
| C4 | Mesmo contorno, somente miçangas | Distinguir materiais sem presumir equivalência |
| C5 | Combinação linha/lantejoulas/miçangas | Ordem/contagens separadas conforme relatório |
| C6 | Mesmo C3 com outro slot mapeado no exportador | Efeito do mapeamento, sem mudar geometria |

C3–C6 só devem ser encomendados se o exportador e o equipamento de referência suportarem o material. Não executar na máquina apenas para preencher a tabela. CSV do BordadoLab não é referência de comandos físicos; pode documentar geometria proposta.

## Ficha a registrar por amostra (local, privada)

- Identificador do caso, hash SHA-256 e tamanho em bytes de cada arquivo original.
- Versão do software exportador, variante/formato de saída e seu relatório de dimensões, pontos por material e sequência prevista.
- Controladora, firmware e, quando disponível, modelo/configuração de dispositivos, materiais, slots e agulhas conforme relatório ou tela de configuração. Uma fotografia privada de configuração é útil; não alterar parâmetros nem copiar identificadores de terceiros.
- Indicar explicitamente quais decisões o operador pode modificar na preparação do trabalho e quais foram fixadas na exportação.
- Estado de leitura/visualização, com versão e configuração; não confundir prévia com execução ou aceitação industrial.

## Gates por etapa

1. Confirmar se há referência comparável suficiente. Atualmente existe um DHE de 5.312 bytes e um DST de outra arte; não formam um par. Não há especificação pública de bytes identificada nas referências consultadas.
2. Definir os campos apenas mediante observação repetível em amostras independentes e, quando possível, documentação do fornecedor. Manter casos não explicados como lacunas.
3. Testar leitores com entradas sintéticas, limites e falhas explícitas; preservar registros originais. Separar equivalência de leitura da emissão.
4. BL-007 permanece bloqueada até especificação comprovada e critérios negativos. BL-006 depende de validação controlada por operador.

Nenhuma amostra, comando de máquina, alteração de licença ou código de exportação foi incluído neste recorte. A seleção de materiais permanece uma funcionalidade genérica do projeto, não uma propriedade dos desenhos de regressão.
