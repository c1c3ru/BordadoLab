# BL-016 — Revisão de cobertura por região (#29)

Base integrada 5696ed81ddb70884b7bed52882c315c6285ffa37 (árvore idêntica a 4e767c5 para os arquivos deste recorte). A alteração restaura em SPEC.md a seção BL-015 perdida durante a integração (#44, origem ab18d36), preservando BL-014 e BL-023. Nenhum escritor, malha, importador ou perfil de máquina foi alterado.

## Contrato

A análise usa os contornos e as posições do plano geométrico; não reconstrói a arte nem tenta a união de polígonos.

- **Região preenchível** (azul): contorno simples com número par de anéis que o contêm, inclusive ilhas. O número de posições de linha corresponde aos pontos dos trajetos horizontais atribuídos pelo ponto médio; lantejoulas e miçangas contam centros do plano. Não inferir uniformidade, fixação física ou área percentual preenchida.
- **Sem material** (laranja): região preenchível com zero posições para pelo menos um material ativo; a lista indica quais. A omissão pode depender de geometria, malha, espaçamento, diâmetro, folga, ordem de alternância ou reserva: o diagnóstico não afirma uma única causa sem teste. Reveja parâmetros e o contorno.
- **Buraco pela paridade** (cinza tracejado): região ímpar excluída pela regra geométrica; confira a intenção do operador. Não é falta de material. Uma ilha tem profundidade par e é listada separadamente.
- **Caminho aberto excluído** (vermelho tracejado): nenhum fechamento automático.
- **Ambiguidade** (roxo) e **não classificado** (cinza pontilhado): interseções, toque, coincidência, autointerseção, fronteira quase incidente ou grupo de caixas de limites sobrepostas afetado por essas condições. A análise não resolve a subdivisão planar de polígonos que se cruzam. A tolerância conservadora de 1e-8 mm evita presumir uma classificação na fronteira; contornos não afetados em grupos disjuntos continuam analisáveis.
- Orçamento: até 20 milhões de passos de análise de pares/arestas/posições; esgotamento torna a classificação de fechados inconclusiva. Posições sem atribuição segura têm contagem explícita. Não publicar número parcial como resultado completo.

## Operação e aceite

1. Gere uma simulação e clique em **Revisar cobertura…**. Na lista, selecione um ou mais contornos para realçar sua localização. A coluna **Bordar** define quais entram no arquivo (BL-029 no SPEC). Cada exportação também abre a revisão do plano atual.
2. Compare contagens por material e tipos de contorno. Em vermelho/roxo/cinza ou laranja, revise a arte/parâmetros e gere novamente; buracos pela paridade não geram alerta de omissão.
3. Se optar por preservar resultado parcial para **inspeção**, confirme ciência dos avisos. Cancelar não abre o destino. Cada exportação (CSV, DST de linha, DST de adornos) repete a revisão; nenhum aceite é persistido. O diálogo de bastidor e preflight DST permanecem independentes.
4. Em Windows, testar seleção e foco, DPI/redimensionamento/rolagem, retorno após cancelar, troca de arquivo/material/diâmetro/folga/reserva e bloqueio de destino até ciência. Refazer o plano e confirmar a revisão nova. Sem equipamento conectado. Os testes deste PR são do Core e de ligação estrutural, não uma sessão gráfica.

## Evidências

RED em 4e767c5: seis casos novos falharam (89/95) com esqueleto sem análise. GREEN: os casos comprovam dois quadrados afastados (2×2 mm sem peças de 3 mm, embora a outra região tenha posições), moldura/buraco/ilha, sobreposição/toque/coincidência sem união presumida e grupo disjunto avaliado, alternância de adornos com só uma posição, contorno aberto em entradas DXF e PLT, e orçamento insuficiente. O plano CSV é comparado antes/depois da consulta. Nenhum teste preexistente foi removido ou alterado além do registro do novo provedor.

A classificação é conservadora para poligonais simples não incidentes, não prova cobertura de toda geometria CAD arbitrária, área real preenchida ou homologação. Suporte a perfis de máquina e validação física seguem #6/#7/#31; não usar saídas experimentais na máquina.

Verificação da base final 5696ed8 em Linux x64, SDK 10.0.405: RED 89/95 na
árvore base equivalente; GREEN 95/95 sintéticos, 98/98 incluindo amostras
locais autorizadas, 32/32 governança (inclui ligação das três exportações),
build Desktop alvo Windows sem erros/avisos. Ambos DST sintéticos
permanecem byte a byte iguais aos controles anteriores; verificação
independente pyembroidery 1.5.1 aprovada. O diagnóstico direto das duas
amostras locais terminou sem esgotar o orçamento, reportou incertezas
(e não cobertura completa); nenhum desenho ou dado de cliente publicado.
