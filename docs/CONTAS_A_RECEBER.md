# Consultas de CReceber

Desde a versao 1.3.13, o historico dos pedidos e parcelas utilizados nos acordos tambem pode ser consultado em `GET /api/contas-receber/acordos/historico`, diretamente de `CReceberArq`. [Contrato, filtros e exemplos](HISTORICO_ACORDOS.md).

As rotas de titulos e resumo estao disponiveis desde o instalador 1.3.9, de 14/12/2026. O instalador 1.3.10, de 17/12/2026, inclui o campo `seq` dos titulos e a rota de recebimentos descrita abaixo. Instalar a versao atualizada e reiniciar a API no ambiente alvo antes de ativar os novos recursos. Gerar um pacote nao atualiza a API publicada automaticamente. [Resumo da atualizacao e instrucoes para o consumidor](ATUALIZACAO_1.3.10.md).

Migracao de `fetchTitulos` em `src/lib/apigrupos.server.ts`: [guia CRM](../INTEGRACAO_CLIENTES_CRM.md) e [prompt para CRM e outros sistemas](PROMPT_MIGRACAO_CRM_CRECEBER.md).

Recurso independente de `/api/dashboard`, consultando diretamente `CReceber`:

| GET | Resposta |
|---|---|
| `/api/contas-receber/titulos` | Array de parcelas, sem consolidacao; `[]` sem resultados. |
| `/api/contas-receber/resumo` | Um objeto com quantidades, valores nominais e datas dos titulos filtrados. |
| `/api/contas-receber/recebimentos` | Array de valores e datas registrados, de uma fonte por consulta, com vinculo ao titulo. |

O prefixo `/api/contasreceber` tambem e aceito. Todas as rotas exigem `X-API-Key`.

## Evidencia do esquema e limites do historico

A planilha `resultado.xlsx`, recebida em 17/12/2026 como resultado de `scripts/conferir-recebimentos-esquema.sql`, confirma `ContaReceber` como view com `CodCli`, `Seq`, `Pedido`, `Parcela`, `vlpago`, `Baixa`, `Juros`, `Desconto` e `FormaPGBaixa`. Tambem identifica `CReceberOff` com `SeqReceber`, `VlPago`, `Baixa` e `Juros`, e `CreceberBaixa` com valores, datas e parcela. Esses metadados identificam os campos disponiveis, mas nao comprovam se cada linha e um movimento ou um acumulado, nem como os pagamentos parciais e estornos sao tratados.

A definicao enviada em seguida confirma que `ContaReceber` e apenas `CReceber INNER JOIN Clientes`, sem incluir Off. `CReceber.Seq` e `CReceberOff.Seq` sao chaves primarias. A associacao `CReceberOff.SeqReceber = CReceber.Seq` e usada para complementar pedido, parcela e loja; nao veio uma FK declarada para esse vinculo. O JOIN tambem verifica cliente compativel e preserva registros sem titulo localizado.

Nao foi confirmado se `CReceber.vlpago` e o valor da baixa final ou se ja acumula valores de `CReceberOff`, nem se todos os registros de Off representam pagamentos parciais efetivados. Por isso, a nova consulta permite ler cada fonte separadamente e nao fornece uma soma conciliada nem afirma reconstituir cada evento financeiro historico.

As triggers enviadas confirmam que `CReceberExc` recebe titulos excluidos e `ItemReceberEXC` recebe a versao anterior em **UPDATE e DELETE**. Sao registros de auditoria: uma alteracao ou exclusao nao comprova estorno ou devolucao de dinheiro. Esses arquivos nao sao subtraidos dos recebimentos. A origem dos estornos financeiros continua sem confirmacao. As consultas de titulos e resumo permanecem nominais.

## Recebimentos registrados

```http
GET /api/contas-receber/recebimentos?codCli=445717
GET /api/contas-receber/recebimentos?codCli=445717&fonte=creceberoff
GET /api/contas-receber/recebimentos?seqTitulo=123&fonte=creceberoff
GET /api/contas-receber/recebimentos?dataInicio=2026-12-01&dataFim=2026-12-17&lojaRecebimento=1
```

`fonte=creceber` (padrao) retorna o registro atual do titulo quando `Pago IS NOT NULL` e `Baixa IS NOT NULL`, incluindo `Pago=false` conforme a convencao do ERP. Consulta a tabela diretamente, sem excluir um titulo por falta de cadastro em Clientes. `fonte=creceberoff` retorna as linhas de Off com `Baixa IS NOT NULL`, mesmo quando o titulo associado ainda esta aberto. Registros sem data nao sao apresentados como recebimentos. Uma baixa com valor pago nulo e preservada com `valorPagoRegistrado=null`.

| Filtro | Regra |
|---|---|
| `fonte` | `creceber` (padrao) ou `creceberoff`. Nao aceita `todos`. |
| `codCli` | Positivo; com ele, datas sao opcionais e sem limite de duracao. Em Off, usa CodCli da linha; quando nulo, pode usar o cliente do titulo localizado. |
| `seqTitulo` | Positivo; filtra `CReceber.Seq` ou `CReceberOff.SeqReceber`. Tambem permite omitir datas. Com `codCli`, exige ambos os filtros. |
| `loja` | Empresa de origem do titulo. Em Off, exclui registros cujo titulo nao foi localizado. |
| `lojaRecebimento` | EmpresaRec da propria linha de recebimento, independente da loja do titulo. |
| `dataInicio`, `dataFim` | Informadas juntas, por **Baixa**, com fim inclusivo. Sem cliente nem titulo, periodo obrigatorio de ate 120 dias inclusivos. |

Nao aceita `tipoData`, `situacao`, `status`, `page`, `pageSize` ou outros filtros: retorna 400 para evitar aplicar silenciosamente parametros de outra consulta. Sem cortes de 70 dias ou data inicial de negocio. Timeout SQL de 60 segundos e cancelamento da requisicao. A resposta e um array direto, sem `items`; erros nao representam array vazio.

| Campo | Significado |
|---|---|
| `fonte`, `seqRegistro` | Tabela de origem (`CReceber` ou `CReceberOff`) e seu Seq. Juntos identificam o **registro atual**, nao um evento historico imutavel. Sincronizacoes devem atualizar o registro, sem soma-lo novamente a cada leitura. |
| `seqTitulo` | Seq de CReceber ou SeqReceber original de Off; corresponde a `seq` da consulta de titulos. |
| `codCli`, `pedido`, `parcela`, `nParcelas` | Cliente e identificacao da parcela; dados do titulo ficam nulos se nao localizado. |
| `loja`, `lojaRecebimento`, `dtVencimento` | Origem do titulo, loja de recebimento e vencimento registrado. |
| `valor` | Valor original da linha na fonte, sem recomputar. Nao substituir o valor pago por este campo. |
| `valorPagoRegistrado` | `vlpago`/`VlPago` da fonte. Sinais, zero e nulos sao preservados; ausencia nao vira zero. |
| `juros`, `desconto` | Valores originais da fonte. Off nao possui Desconto: retorna `null`, sem derivar uma diferenca artificial. |
| `dataRecebimento` | Baixa com horario original, sem conversao de fuso. |
| `codFormaPgtBaixa`, `formaPagamentoBaixa` | FormaPGBaixa real do registro de CReceber, distinta da FormaPagto do titulo. A descricao usa MAX(Forma) por codigo para nao duplicar valores. Em Off, ambos sao `null`, pois a fonte nao informa essa forma. |
| `operador` | Operador de CReceber ou Usuario de Off. |
| `tituloLocalizado` | Em Off, indica se existe titulo compativel. False preserva a linha com pedido/parcela/loja nulos. |

**Nao somar as duas fontes como recebimento efetivo consolidado sem conciliacao no ERP.** Nao recalcular valor pago por `valor + juros - desconto`. Valores negativos sao preservados sem classifica-los automaticamente como estorno. Nao ha recebimentos derivados de `CReceberCob`: status=0 identifica envio externo e status=1 identifica acordo, sem comprovar pagamento.

## Filtros

| Parametro | Regra |
|---|---|
| `codCli` | Codigo positivo do cliente. Com ele, pode omitir ambas as datas para todo o historico. |
| `situacao` | `todos` (padrao), `pagos` ou `abertos`. |
| `loja` | Filtro por `CReceber.Empresa`. |
| `codFormaPgt` | Filtro por `CReceber.FormaPagto`; por exemplo, `907` para Cartao Ao Barulho. |
| `dataInicio`, `dataFim` | Informar juntas ou omitir ambas. Inicio e fim inclusivos. |
| `tipoData` | `vencimento` (padrao), `pedido` ou `baixa`. Define a coluna usada pelo periodo. |

**Por cliente, nao ha corte de 70 dias, data inicial de negocio nem limite de duracao do periodo.** O limite tecnico para uma data informada e o do SQL `datetime`: de 1753-01-01 ate 9999-12-30 para o ultimo dia consultado.

Sem `codCli`, e obrigatorio informar um periodo de ate 120 dias inclusivos, mesmo ao filtrar loja ou forma de pagamento. Isso evita buscar todo o banco para atender uma consulta individual. Para intervalos gerais maiores, dividir em periodos.

`pagos` significa `CReceber.Pago IS NOT NULL`, incluindo `false`, conforme a regra existente do ERP. `abertos` significa `Pago IS NULL`. O campo `Baixa`, isoladamente, nao define a situacao. Para filtrar os abertos por vencimento, usar o tipoData padrao; filtrar por baixa naturalmente exclui datas de baixa nulas.

As datas retornam em ISO sem conversao de fuso; os horarios originais sao preservados. `dataFim` inclui registros ate o final do dia. `page` e `pageSize` retornam 400; nao ha truncamento silencioso nem paginacao por chaves presumidas. Timeout SQL de 60 segundos, com cancelamento da requisicao.

## Exemplos

```http
GET /api/contas-receber/titulos?codCli=445717
GET /api/contas-receber/titulos?codCli=445717&situacao=pagos
GET /api/contas-receber/titulos?codCli=445717&situacao=abertos
GET /api/contas-receber/resumo?codCli=445717
GET /api/contas-receber/resumo?codCli=445717&codFormaPgt=907
GET /api/contas-receber/titulos?codCli=445717&tipoData=baixa&dataInicio=2021-01-01&dataFim=2026-12-31
GET /api/contas-receber/titulos?dataInicio=2026-12-01&dataFim=2026-12-31&loja=1
X-API-Key: <chave>
```

## Titulos

Campos: `codCli`, `pedido`, `parcela`, `nParcelas`, `loja`, `valor`, `dtVencimento`, `dtPedido`, `pago`, `dtBaixa`, `codFormaPgt`, `formaPagamento` e `seq`. O novo `seq` identifica CReceber.Seq e permite vincular os registros de recebimentos. Campos nulos continuam `null`; valores monetarios sao decimais. Cada linha de CReceber e preservada, inclusive quando pedido/parcela se repetem. O cadastro de clientes/cidades nao restringe o resultado.

`formaPagamento` e apenas uma descricao de `FormaPG`. A consulta agrupa esse cadastro por codigo para evitar multiplicar titulos; se houver descricoes diferentes para o mesmo codigo, retorna `MAX(Forma)`. Titulos sem forma cadastrada continuam no resultado, com descricao nula.

## Resumo

O resumo aplica os mesmos filtros da listagem, inclusive `situacao`; para comparar pagos e abertos no mesmo resultado, omitir `situacao` ou usar `todos`.

| Campo | Origem |
|---|---|
| `qtdTitulos` | Quantidade de linhas de CReceber no filtro. |
| `qtdPagos` | Quantidade com Pago preenchido. |
| `qtdEmAberto` | Quantidade com Pago nulo. |
| `qtdTitulosSemValor` | Quantidade com Valor nulo; nao entra nas somas. Se maior que zero, as somas abrangem apenas os valores conhecidos. |
| `valorNominalTotal` | Soma de CReceber.Valor no filtro. |
| `valorNominalPago` | Soma de CReceber.Valor dos pagos no filtro. |
| `valorNominalEmAberto` | Soma de CReceber.Valor dos abertos no filtro. |
| `primeiroVencimento`, `ultimoVencimento` | Menor e maior vencimento no filtro. |
| `ultimaBaixa` | Maior Baixa entre os titulos com Pago preenchido no filtro. |

Sem resultados, contagens e somas retornam zero e datas retornam null.

**Os valores sao nominais.** Nao representam `ContaReceber.vlpago` e nao apuram juros, descontos ou pagamentos parciais. As consultas abrangem somente CReceber; nao somam CReceberCob/terceiros.

## Validacao local

```powershell
dotnet run --project tests/ApiGrupos.Dashboard/ApiGrupos.Dashboard.csproj -c Release -- --export-openapi
python tests/ApiGrupos.Dashboard/contas_receber_regressao.py
python tests/ApiGrupos.Dashboard/recebimentos_regressao.py
```

A suite valida filtros, sintaxe SQL Server 2005/2008, mapeamento, cancelamento, HTTP e OpenAPI numa instancia isolada sem credenciais SQL. A regressao executa os SELECTs gerados pelo C# em SQLite com fixtures sinteticas: inclui titulos antigos, outro cliente, Pago=false, abertos com baixa, valores nulos, formas ausentes/duplicadas e fatos repetidos. Isso nao substitui a homologacao no SQL Server do ERP nem publica as rotas.
