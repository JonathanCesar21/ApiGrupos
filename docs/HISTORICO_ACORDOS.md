# Historico de pedidos e parcelas dos acordos — ApiGrupos 1.3.13

Disponivel no instalador 1.3.13, de 19/12/2026. Instalar o pacote e reiniciar a API no servidor para disponibilizar a rota.

## Consulta

`GET /api/contas-receber/acordos/historico`

Alias: `/api/contasreceber/acordos/historico`. Enviar `X-API-Key` como nas demais consultas.

Consulta diretamente `CReceberArq`, que guarda os pedidos e parcelas utilizados para gerar acordos, conforme o SELECT fornecido:

```sql
SELECT Codcli, Vencimento, Valor, Parcela, NParcelas AS Total_parcelas,
       pedido, DtPedido, Empresa, Acordo
FROM CReceberArq;
```

Retorna um array JSON, com uma linha por registro arquivado, sem agrupamento ou eliminacao de duplicidades. Sem filtros, inclui todo o historico preservado na tabela, inclusive registros com acordo nulo ou sem prefixo `AC`. Sem resultados, retorna `[]`.

## Filtros opcionais

| Parametro | Comportamento |
| --- | --- |
| `codCli` | Igualdade pelo codigo positivo do cliente. |
| `acordo` | Igualdade pelo identificador do acordo, como texto de 1 a 200 caracteres. |
| `pedido` | Igualdade pelo pedido original, como texto de 1 a 200 caracteres. |
| `empresa` | Igualdade pelo codigo da empresa de origem, maior ou igual a zero. |
| `dataInicio` / `dataFim` | Informar juntas, no formato `YYYY-MM-DD`. Incluem integralmente os dois dias, sem limite de duracao. Minimo `1753-01-01`; maximo final `9999-12-30`. |
| `tipoData` | `vencimento` (padrao) usa Vencimento; `pedido` usa DtPedido. |

Todos os filtros se combinam por `AND` no SQL e usam parametros. Codigos textuais preservam zeros e prefixos; a igualdade segue a collation do banco. Nao ha corte de 70 dias ou data inicial fixa. Prefira filtrar por cliente ou acordo quando nao precisar do arquivo completo. A rota retorna o array completo e rejeita `page`, `pageSize` e filtros desconhecidos com HTTP 400.

Exemplos (enviar o header `X-API-Key`):

```http
GET /api/contas-receber/acordos/historico?codCli=445717
GET /api/contas-receber/acordos/historico?codCli=445717&acordo=AC000123&empresa=1
GET /api/contas-receber/acordos/historico?pedido=000456&empresa=1
GET /api/contas-receber/acordos/historico?dataInicio=2026-12-01&dataFim=2026-12-19&tipoData=pedido
```

## Resposta

Exemplo ficticio:

```json
[
  {
    "codCli": 445717,
    "vencimento": "2026-10-10T00:00:00",
    "valor": 150.75,
    "parcela": 2,
    "total_parcelas": 5,
    "pedido": "000456",
    "dtPedido": "2026-08-10T14:30:00",
    "empresa": 1,
    "acordo": "AC000123"
  }
]
```

| Campo | Origem / significado |
| --- | --- |
| `codCli` | CReceberArq.CodCli: cliente do registro. |
| `vencimento` | Vencimento da parcela original. |
| `valor` | Valor nominal da parcela original. |
| `parcela` | Numero da parcela no pedido original. |
| `total_parcelas` | CReceberArq.NParcelas, com o alias solicitado; total de parcelas do pedido original. |
| `pedido` | Pedido original usado na geracao do acordo. |
| `dtPedido` | Data/hora do pedido original. |
| `empresa` | Empresa de origem. |
| `acordo` | Identificador do acordo vinculado, como texto. |

Todos os campos preservam `null`. Valores decimais e sinais sao mantidos. Datas usam ISO 8601, com o horario do banco e sem conversao UTC. Ordenacao por empresa, cliente, acordo, pedido, parcela e vencimento.

Para exibir a composicao de um acordo, filtre por `codCli`, `acordo` e, quando necessario, `empresa`; mostre os pedidos e suas parcelas. `valor` informa o nominal arquivado, sem juros ou descontos recalculados. `dtPedido` e `vencimento` se referem ao pedido e parcela originais: a consulta nao fornece a data de criacao nem o saldo atual do acordo. Para titulos classificados como acordo em CReceberCob, a consulta existente continua sendo `/api/contas-receber-terceiros/titulos?status=1`.

## Erros, pacote e validacao

- HTTP 400: filtro invalido, periodo incompleto/invertido ou parametro desconhecido.
- HTTP 401: API key ausente ou invalida.
- HTTP 503: credenciais do banco nao configuradas.
- HTTP 504: consulta excedeu o timeout SQL de 60 segundos.
- HTTP 500: falha ao consultar; o erro nao e convertido em historico vazio.

O instalador inclui API e painel Windows x64 autocontidos, este contrato e OpenAPI atualizado. Nenhuma tabela do ERP e alterada. Testes locais cobrem sintaxe SQL Server 2005/2008, execucao das consultas sobre dados sinteticos, filtros, nulos, precisao, datas, autenticacao, rotas e Swagger. A conferencia dos tipos reais de CReceberArq e dos resultados no ERP depende de conexao SQL no ambiente alvo e nao foi executada localmente. Commit e push nao instalam a atualizacao no servidor.
