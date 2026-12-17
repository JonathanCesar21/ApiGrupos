# ApiGrupos 1.3.10 — 17/12/2026

O instalador inclui API e painel Windows x64 autocontidos, documentacao, OpenAPI e scripts de conferencia somente leitura. Instalar o pacote e reiniciar a API no ambiente alvo antes de ativar os novos recursos no consumidor. Gerar o instalador ou enviar o codigo ao GitHub nao atualiza o servidor automaticamente. Nenhuma tabela, trigger ou indice do ERP foi alterado por esta implementacao.

## Resultado do pedido inicial

| Pedido | Entrega e limites |
|---|---|
| Profissao vinculada ao cliente | Campo `profissao` em `/api/clientes`, `/api/clientes/{codigo}` e `items[]` de `/api/clientes/crm`, com ou sem historico. Texto ou `null`. |
| Valor recebido com cliente, titulo/parcela e data | Nova consulta `/api/contas-receber/recebimentos`, com valor pago registrado, data, juros, desconto disponivel, fonte e vinculo ao titulo. Cada fonte e consultada separadamente; nao e uma soma conciliada nem um historico imutavel. |
| Pagamentos parciais | Consulta aos registros datados de `CReceberOff`. A aditividade com `CReceber.vlpago` e a completude do historico de parciais nao foram confirmadas. |
| Estornos | Sem origem financeira confirmada. Nao foram inventados eventos de estorno a partir de valores negativos ou arquivos de exclusao. |
| Recebimentos de terceiros | A fonte `CReceberCob` nao informa valores pagos da cobranca externa. Seus valores permanecem nominais. Foram documentados status, acordos e filtro de envio, sem tratar titulos como comprovantes de pagamento. |

## Instrucoes para a IA do sistema consumidor

```text
Atualize o consumidor para a ApiGrupos 1.3.10. Leia tambem INTEGRACAO_CLIENTES_CRM.md, docs/CONTAS_A_RECEBER.md e docs/openapi.json. Confirme que a API atualizada foi instalada e reiniciada antes de ativar os recursos. Preserve a URL base e a X-API-Key ja configuradas no servidor.

1. PROFISSAO
Leia profissao como string ou null em /api/clientes, /api/clientes/{codigo} e items[] de /api/clientes/crm. No CRM, o campo tambem existe com incluirHistorico=false. A origem e Clientes.Profissao -> Profissao.Codigo, com descricao em Profissao.Descricao. A API usa Clientes diretamente porque CCliente tambem inclui empresas e pode repetir codigos. Descricoes sao agregadas por codigo para nao duplicar clientes. Nao substitua ausencia de profissao por uma profissao presumida.

2. TITULOS E VALORES PAGOS REGISTRADOS
GET /api/contas-receber/titulos continua retornando valores nominais. Recebeu o campo seq, que identifica CReceber.Seq. O resumo /api/contas-receber/resumo tambem continua nominal: valorNominalPago nao e dinheiro recebido.

Use as novas consultas, com arrays diretos, sem items:
GET /api/contas-receber/recebimentos?codCli=<codigo>&fonte=creceber
GET /api/contas-receber/recebimentos?codCli=<codigo>&fonte=creceberoff

Campos do recebimento: fonte, seqRegistro, seqTitulo, codCli, pedido, parcela, nParcelas, loja, lojaRecebimento, dtVencimento, valor, valorPagoRegistrado, juros, desconto, dataRecebimento, codFormaPgtBaixa, formaPagamentoBaixa, operador e tituloLocalizado.

valorPagoRegistrado e vlpago/VlPago original da fonte. dataRecebimento e Baixa. Nao substituir pelo nominal valor, nem recalcular por valor + juros - desconto. Preserve sinais, zero, null e horarios de negocio sem deslocamento UTC. NULL nao e zero.

fonte=creceber retorna o registro atual do titulo com Pago IS NOT NULL e Baixa preenchida, incluindo Pago=false conforme a convencao do ERP. FormaPGBaixa identifica a forma da baixa e e distinta de FormaPagto do titulo.

fonte=creceberoff retorna registros datados de Off, mesmo com titulo ainda aberto. SeqReceber e associado a CReceber.Seq, verificando cliente compativel. Se o titulo nao for localizado, a linha e preservada com tituloLocalizado=false e pedido/parcela/loja nulos. Off nao informa desconto nem forma de baixa; esses campos retornam null, sem completar com dados do pagamento final.

As fontes nao sao reunidas, pois nao foi confirmado se CReceber.vlpago ja inclui valores de Off. NAO SOME as fontes como recebimento efetivo consolidado. Nao prometa um historico completo de cada pagamento parcial ou estorno. fonte + seqRegistro identificam o registro atual: atualizar em sincronizacoes, sem somar o mesmo valor novamente a cada leitura.

Filtros de recebimentos: codCli, seqTitulo, loja, lojaRecebimento, fonte, dataInicio e dataFim. Com cliente ou titulo, datas sao opcionais e sem limite de duracao. Sem ambos, periodo obrigatorio de ate 120 dias inclusivos. O periodo usa sempre Baixa; informar as duas datas juntas. Nao enviar page, pageSize, situacao, tipoData ou status nessa rota: filtros desconhecidos retornam 400. Incluir fonte, cliente/titulo, lojas e periodo na chave de cache.

3. COBRANCA EXTERNA E ACORDOS
Em CReceberCob, status=0 classifica cobranca externa; status=1 classifica acordo. Status nao indica pagamento ou quitacao.

As rotas /api/contas-receber-terceiros/titulos e /api/contas-receber-terceiros/clientes-resumo aceitam status e o novo filtro enviado. /api/dashboard/terceiros tambem aceita enviado.
enviado=true -> DtEnvio IS NOT NULL.
enviado=false -> DtEnvio IS NULL.
enviado omitido -> nao restringe envio e preserva o resultado anterior.

Para reproduzir o recorte Enviados para Cobranca Externa do ERP, combinar status=0&enviado=true. Para consultar acordos, usar status=1, sem presumir uma restricao de envio. somenteEmAberto e independente: true (padrao nas rotas de terceiros) filtra Recebimento IS NULL; false inclui registros com ou sem essa data.

Exemplos por cliente, para todo o historico:
GET /api/contas-receber-terceiros/titulos?codCli=<codigo>&status=0&enviado=true&somenteEmAberto=false
GET /api/contas-receber-terceiros/clientes-resumo?codCli=<codigo>&status=0&enviado=true&somenteEmAberto=false
GET /api/contas-receber-terceiros/titulos?codCli=<codigo>&status=1&somenteEmAberto=false

Sem codCli, essas duas rotas exigem datas, com ate 730 dias; filtrar loja nao dispensa periodo. No dashboard, o periodo por vencimento e obrigatorio, com ate 120 dias. Para comparar todo o historico de uma loja, dividir em periodos e contar codCli distintos entre os resultados; nao somar contagens de clientes de periodos ou grupos diferentes. Titulos sem vencimento nao entram em filtros por vencimento e exigem conferencia separada. O resumo agrupa por cliente/cobranca: quantidade de linhas nao e quantidade de clientes distintos.

CReceberCob.valor e valorTotalSemJuros sao nominais. Recebimento, DtRetorno, qtdeComRecebimento, qtdeComRetorno ou a existencia de uma parcela nao comprovam valor recebido. Nao preencher valor pago com o nominal ou com zero para representar ausencia de informacao. Incluir status, enviado, somenteEmAberto e os demais filtros na chave de cache.

4. LIMITACOES QUE DEVEM PERMANECER EXPLICITAS
As triggers enviadas mostram CReceberExc como arquivo de titulos excluidos e ItemReceberEXC como arquivo da versao anterior em UPDATE e DELETE. Esses registros de auditoria nao comprovam estorno financeiro. Nao subtrair seus valores dos recebimentos nem classificar automaticamente todo valor negativo como estorno.

Os agregados legados do CRM, como qtdEmAbertoTerceiros, totalEmAbertoTerceiros, comTerceiros/semTerceiros e contagens do historico, nao foram recalculados por status/envio. O historico ainda identifica acordos pelo prefixo AC e considera CReceberCob como terceiros. Para distinguir tipos e envios registrados, usar as consultas de titulos com status e enviado explicitos. Indicadores comportamentais e datas de baixa nao comprovam montantes financeiros recebidos.

5. VALIDACAO E ATIVACAO
Preserve erros HTTP: nao converter falha em [] ou zero. Atualize ou versione caches dos contratos modificados. Teste profissao nula, fontes separadas, forma de baixa, nulos, valores negativos, titulo nao localizado e enviado true/false/omitido. Nao fixe valores de clientes reais como expectativas permanentes de teste. Informe rotas, telas e caches atualizados e eventuais dependencias de instalacao. Nao declare o consumidor ativo em producao apenas porque o instalador foi gerado ou o codigo foi enviado ao GitHub.
```

## Conferencia com o ERP

Resultados informados pelo operador em 17/12/2026, loja do titulo 11, status 0 e todo o historico:

| Recorte | Clientes distintos | Parcelas | Valor nominal |
|---|---:|---:|---:|
| Sem restricao de envio | 1.899 | 23.172 | R$ 2.195.047,44 |
| DtEnvio preenchida | 1.851 | 22.551 | R$ 2.131.245,40 |

Parcelas e valor da segunda linha coincidiram com a tela do ERP. A diferenca de 621 parcelas e R$ 63.802,04 corresponde aos registros sem data de envio. A regra do contador de clientes da tela nao foi confirmada; o SQL conta codigos distintos.

Os scripts `conferir-cobranca-externa-loja.sql`, `diagnosticar-divergencia-terceiros-loja11.sql`, `conferir-recebimentos-esquema.sql` e `conferir-recebimentos-vinculos.sql` estao incluidos no pacote e fazem somente leitura. A conferencia informada pelo operador e os testes locais nao substituem a homologacao das novas rotas com o banco real, especialmente a conciliacao financeira de Off e estornos.
