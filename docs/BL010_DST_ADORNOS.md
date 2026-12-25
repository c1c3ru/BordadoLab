# BL-010 · DST de adornos para inspeção

O operador define os códigos na exportação de cada trabalho. O programa não guarda a escolha. Não há associação universal entre agulha, código e peça. Se faltar a tabela do dosador, mantenha a simulação em CSV. Não use o DST experimental na máquina.

## Perfil de arquivo

A tabela de múltiplas lantejoulas do [manual BECS-528, apêndice III](https://theembroiderywarehouse.com/butterflyemb/manuals/BUTTERFLY%20MULTI-HEAD%20EMBROIDERY%20MACHINES%20OPERATION%20MANUAL.pdf#page=115) documenta valores de 1 a 15. O código é a soma das letras selecionadas, com pesos A=1, B=2, C=4 e D=8. Cada grupo tem um salto até o centro e os demais saltos com deslocamento zero no modo especial. Assim, o valor 2 tem dois registros de salto no mesmo grupo. A sequência identifica um código. A quantidade de aplicações físicas depende do dispositivo.

O [mapeamento Dahao documentado pela Wilcom](https://docs.wilcom.com/be-embroiderystudio/27/en/OnlineHelp2/Production/export/export-27.htm) varia por equipamento. A [saída de miçangas e lantejoulas](https://docs.wilcom.com/embroiderystudio/28/en/ProductHelp/Applied/decoration-production/decoration-production-9.htm) pode compartilhar o protocolo DST modificado. Usar essa tabela para ambos é uma hipótese de interoperabilidade até BL-006. Uma combinação de letras pode indicar empilhamento. Códigos idênticos são recusados e letras em comum exigem confirmação adicional. O [manual A15, capítulo 10](https://manualzz.com/doc/61802318/dahao-becs-a15-owner-s-manual) distingue desenhos comuns e especiais. Não se presume que a A15 instalada use o mapeamento da BECS-528.

## Geometria e limites

A reserva aumenta o diâmetro de cálculo em 0,4 mm e preserva os diâmetros exibidos. Cada centro é arredondado em décimos de milímetro. A posição de entrada fica no primeiro décimo além do raio, no lado indicado, e a saída é simétrica. A distância máxima extra é de 0,1 mm mais o erro de arredondamento do centro, inferior a 0,071 mm. O ponto de fixação deve caber no limite de 12,1 mm por eixo. A visualização de materiais mostra centros e diâmetros. Para ver os trajetos efetivos, reabra o arquivo no leitor DST.

O perfil presume peças circulares centradas. A [direção da alimentação](https://docs.wilcom.com/embroiderystudio/27/en/OnlineHelp/Mixed/sequin_basics/sequin_basics-13.htm) e a [fixação de miçangas](https://docs.wilcom.com/embroiderystudio/26/en/OnlineHelp/Mixed/beading/Bead_fixing_considerations.htm) exigem validação própria. A reserva é geométrica e não valida tolerância mecânica, furo, formato, velocidade ou deslocamento do alimentador.

Quando há Tatami, ele vem primeiro. A sequência de centros segue a malha simulada. Cada adorno tem aproximação em salto convencional, ponto inicial, entrada no modo especial, grupo de saltos, ponto oposto e saída do modo. O arquivo termina em modo convencional. Não há cortes, trocas de agulha, troca de cor, compensação do dosador ou garantia de que o fio não cruzará vazios. O limite total é de 500.000 registros com o fim. A contagem ST inclui os saltos e alternâncias e exclui o fim. Alguns controladores adotam outra convenção.

## QA sintético

A amostra de 7 × 3 mm tem duas peças circulares de 2 mm e folga de 0,6 mm. O exemplo usa valores arbitrários de teste. Não são recomendações para o operador.

| Posição | Centro em mm | Primeiro ponto em mm | Último ponto em mm | Código de teste |
|---|---|---|---|---|
| 1 | (1,2 ‧ 1,2) | (1,2 ‧ 2,3) | (1,2 ‧ 0,1) | 1 |
| 2 | (4,2 ‧ 1,2) | (3,1 ‧ 1,2) | (5,3 ‧ 1,2) | 2 |

O runner com a opção de amostra da BL-004 gera também um arquivo auxiliar com sufixo adicional `.adornos.dst` em pasta de testes. Use nomes novos. O verificador independente lê os dois arquivos com pyembroidery. A amostra de adornos tem 14 eventos, quatro alternâncias e dois centros. O leitor externo identifica eventos especiais genéricos e não distingue o material físico.

No Windows, abra o exemplo sintético, selecione os dois adornos e simule sem reserva. Confira o bloqueio da exportação. Marque a reserva, recalcule, confira campos vazios, rejeição de códigos iguais, cancelamento e preservação de destino existente. Reabra o resultado no leitor de inspeção. Verifique que nova importação ou mudança de medidas invalida o plano. Testar teclado e escalas de 100%, 125% e 150%. Registrar resultados em BL-006 antes de qualquer decisão sobre o equipamento.

## BL-017 — registro da configuração declarada

O diálogo mantém vazios os identificadores de equipamento, firmware e
dosador e a escolha de código/lado. Exibe as letras compartilhadas antes
da confirmação. Registrar a identificação real, material/diâmetro, código,
orientação, presença de Tatami e geometria de fixação no protocolo da #6.
A comparação de escopos é exata: mudar qualquer um desses dados exige
nova evidência correspondente. O resultado dessa comparação não é licença
para produção; o aplicativo não tem cadastro de configurações homologadas
e a saída permanece `-experimental.dst`. Não há mudança de bytes do perfil
de arquivo nesta etapa.
