# Capitalizacao — versao 1.3.8, 04/12/2026

Regra autorizada: incluir MAQ STONE PIX, RV CARDS e CHEQUE PRE; excluir todas as formas CIELO. As vendas CIELO serao reclassificadas pelo operador no ERP.

## Rotas e periodo

As duas rotas abaixo executam a mesma consulta:

```http
GET /api/recebimentos/crediarista/capitalizacao?dataInicio=2026-11-01&dataFim=2026-11-30&loja=4
GET /api/dashboard/capitalizacao?dataInicio=2026-11-01&dataFim=2026-11-30&loja=4
X-API-Key: <CHAVE_CONFIGURADA_NO_BACKEND>
```

Periodo obrigatorio, `dataFim` inclusiva, maximo de 120 dias. Retorno em array completo. Filtros opcionais `loja` e `codCli` aplicados nas duas origens. Pedido igual a `REC AG.` excluido.

| Origem | Fonte e valor | Data do indicador |
|---|---|---|
| `recebimento` | ContaReceber.vlpago das formas elegiveis, exceto CHEQUE PRE | ContaReceber.Baixa |
| `cheque-pre` | CReceber.Valor de CHEQUE PRE, pago ou nao | CReceber.DtPedido |

CHEQUE PRE exige uma venda existente com o mesmo par `(Pedido, Loja)`. O vinculo usa EXISTS: varios itens na venda nao multiplicam o titulo. O cheque e contabilizado somente na origem CReceber, inclusive depois de pago; sua baixa em ContaReceber nao e somada novamente. Cada parcela de cheque conserva o proprio valor, sem deduplicacao presumida.

`lojaRecebimento` filtra exclusivamente os recebimentos e exclui os cheques de CReceber, pois essa fonte nao informa EmpresaRec. Para a capitalizacao completa da loja, usar `loja=4`, sem `lojaRecebimento`. `operador` e `lojaRecebimento` sao nulos nos cheques; `baixa` permanece o valor real da origem, inclusive nulo ou fora do periodo.

## Campos e compatibilidade

Os campos anteriores permanecem. Foram acrescentados:

| Campo | Significado |
|---|---|
| `valorCapitalizacao` | Valor a somar no indicador. |
| `dataCapitalizacao` | Data a relacionar com o calendario; baixa nos recebimentos e data do pedido nos cheques. |
| `origemCapitalizacao` | `recebimento` ou `cheque-pre`. |

Nesta rota, `vlpago` continua como alias do valor a somar para compatibilidade. Em um cheque sem baixa, esse campo representa a capitalizacao da venda, sem comprovar recebimento. `valor` e o valor original do recebimento/titulo e pode diferir de `valorCapitalizacao` nos recebimentos.

As 19 formas elegiveis, preservando espacos e acentos:

```json
["PIX","CHEQUE A VISTA"," DINHEIRO","MAQ STONE 02-06X","MAQ STONE 07-12X","MAQ STONE 02-06X ELO","MAQ STONE CRED ELO","MAQ STONE CREDITO","MAQ STONE DEBITO","MAQ STONE DEBITO ELO","ENTRADA","CARTAO ECOMMERCE","CONVENIOS CARD","MAQ STONE 07-12X ELO","VALECON","SOROCRED 01-07X","CHEQUE PRÉ","MAQ STONE PIX","RV CARDS"]
```

## Dashboard e Power BI

Para capitalizacao, consumir `/api/dashboard/capitalizacao`, somar `valorCapitalizacao` e usar `dataCapitalizacao` como data do calendario (tipo date no Power Query). Relacionar Loja com a dimensao de lojas. Para vendedor, aplicar o semijoin por pares distintos `(Pedido, Loja)` das vendas no contexto. Nao reaplicar a lista antiga do DAX nem filtrar pela coluna `baixa`, pois isso retiraria o cheque sem baixa.

Exemplo para uma tabela importada chamada CapitalizacaoAPI:

```dax
Capitalização (base) = SUM(CapitalizacaoAPI[valorCapitalizacao])
```

`/api/dashboard/recebimentos` continua entregando todas as formas e somente baixas reais. Os indicadores de caixa/recebimentos devem continuar nessa fonte. Ao calcular recebimentos de crediario/terceiros por diferenca, excluir as formas de capitalizacao sobre a propria fonte de recebimentos; nao subtrair o cheque sem baixa do caixa do mes.

Atualizar o instalador/API nao altera automaticamente medidas nem consultas de um PBIX existente.

## Reconciliacao de novembro/2026, loja 04

Na fotografia consultada em 04/12/2026, antes das reclassificacoes CIELO:

| Componente | Valor |
|---|---:|
| Rota anterior | 33.414,37 |
| MAQ STONE PIX | 9.601,21 |
| RV CARDS | 359,40 |
| CHEQUE PRE da venda de 04/11, vencimento 25/12, sem baixa | 5.999,60 |
| Total esperado pela regra nova | 49.374,58 |

Os 2.767,24 de CIELO ficam fora ate a reclassificacao no ERP. O total de 49.374,58 foi reconciliado sobre respostas GET reais; a nova consulta SQL ainda precisa ser homologada no servidor ERP. Nenhuma alteracao foi feita no banco ou no PBIX.

## Validacao

```powershell
dotnet run --project tests/ApiGrupos.Dashboard/ApiGrupos.Dashboard.csproj -c Release -- --export-openapi
python tests/ApiGrupos.Dashboard/capitalizacao_regressao.py
```

O primeiro comando valida contratos, mapeamento de cheque sem baixa e sintaxe SQL Server 2005/2008, e exporta planos sinteticos. O segundo executa o SQL gerado em SQLite em memoria com fixtures independentes: STONE PIX/RV CARDS, exclusao de CIELO/crediario/REC AG., cheques pagos e sem baixa, baixa em mes posterior, venda com varios itens, loja incorreta, filtros e limites do mes. Essa execucao nao substitui a homologacao no SQL Server real.
