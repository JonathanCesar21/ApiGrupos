# Consultas de CReceber

Disponivel no instalador 1.3.9, de 14/12/2026. Instalar a versao nova e reiniciar a API no ambiente alvo antes de migrar consumidores. Gerar o pacote nao atualiza a API publicada automaticamente.

Migracao de `fetchTitulos` em `src/lib/apigrupos.server.ts`: [guia CRM](../INTEGRACAO_CLIENTES_CRM.md) e [prompt para CRM e outros sistemas](PROMPT_MIGRACAO_CRM_CRECEBER.md).

Recurso independente de `/api/dashboard`, consultando diretamente `CReceber`:

| GET | Resposta |
|---|---|
| `/api/contas-receber/titulos` | Array de parcelas, sem consolidacao; `[]` sem resultados. |
| `/api/contas-receber/resumo` | Um objeto com quantidades, valores nominais e datas dos titulos filtrados. |

O prefixo `/api/contasreceber` tambem e aceito. Todas as rotas exigem `X-API-Key`.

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

Campos: `codCli`, `pedido`, `parcela`, `nParcelas`, `loja`, `valor`, `dtVencimento`, `dtPedido`, `pago`, `dtBaixa`, `codFormaPgt` e `formaPagamento`. Campos nulos continuam `null`; valores monetarios sao decimais. Cada linha de CReceber e preservada, inclusive quando pedido/parcela se repetem. O cadastro de clientes/cidades nao restringe o resultado.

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
```

A suite valida filtros, sintaxe SQL Server 2005/2008, mapeamento, cancelamento, HTTP e OpenAPI numa instancia isolada sem credenciais SQL. A regressao executa os SELECTs gerados pelo C# em SQLite com fixtures sinteticas: inclui titulos antigos, outro cliente, Pago=false, abertos com baixa, valores nulos, formas ausentes/duplicadas e fatos repetidos. Isso nao substitui a homologacao no SQL Server do ERP nem publica as rotas.
