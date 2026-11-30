# Contas a pagar e previsoes de pagamento

Implementacao local de 30/11/2026. Rotas de leitura no mesmo `DashboardController`, com `ConnectionStringProvider`, autenticacao `X-API-Key`, timeout de 60 segundos, cancelamento e tratamento de erros existentes. Nao houve publicacao.

O Swagger em `/swagger` documenta todos os campos, tipos, nulos, filtros e exemplos. A protecao administrativa do Swagger permanece. A especificacao exportada esta em [openapi.json](openapi.json).

Restricao de acesso solicitada em 30/11/2026: **ambas as rotas retornam somente o grupo de centro de custo fornecedores**. O SQL exige `LOWER(gcc.Nome) = 'fornecedores'`, independentemente dos parametros. A comparacao ignora maiusculas, preservando a grafia original no retorno. Filtros adicionais, inclusive codGrupoCentroCusto, sao combinados por AND e nao permitem consultar outros grupos. Esta limitacao de seguranca reduz intencionalmente a abrangencia dos SQLs originais do Power BI.

## GET /api/dashboard/contas-a-pagar

Reproduz Despesas dentro do grupo fornecedores: `CPagar` com os mesmos INNER JOINs em `CentroCusto`, `GrupoCentroCusto`, `Fornecedor` e `FormaPG`. Mantem `c.Vencimento >= '20170101'`, inclusive quando o periodo solicitado usa cadastro. Sem filtro `pago`, inclui true, false e NULL. Sem filtros, retorna toda a fonte autorizada apos esse corte, sem limite movel ou mes presumido.

Todos os campos abaixo sao nullable. Numeros financeiros usam `decimal?` no .NET e numero JSON, sem arredondar ou substituir NULL por zero. Datas usam `DateOnly?` e JSON `YYYY-MM-DD`, reproduzindo a transformacao de Vencimento/Cadastro do Power Query, sem conversao de fuso.

| Campo JSON | Origem | Tipo .NET |
|---|---|---|
| vencimento | c.Vencimento | DateOnly? |
| codCentroCusto | c.CentroCusto | int? |
| grupoCentroCusto | gcc.Nome | string? |
| centroCusto | cc.Nome | string? |
| codFormaPagamento | c.FormaPagto | int? |
| formaPagamento | fpg.Forma | string? |
| codGrupoCentroCusto | c.CodGrupo | int? |
| valor | c.Valor | decimal? |
| valorPago | c.Vlpago | decimal? |
| operador | c.Operador | string? |
| cadastro | c.Cadastro | DateOnly? |
| loja | c.Empresa | int? |
| codFornecedor | c.CodFor | int? |
| fornecedor | f.nome_for | string? |
| observacao | c.Observacao | string? |
| pago | c.Pago | bool? |

`valorPago` vem de Vlpago, independentemente de Pago. Nao inferir o pagamento pelo valor nominal. `SUM(valor)` inclui contas pagas; o residual analitico e `SUM(valor) - SUM(valorPago)`, preservando valores negativos. Grupos como Emprestimos, Juros e Emprest.Renovaveis ficam fora destas rotas pela restricao de acesso a fornecedores.

## GET /api/dashboard/previsoes-pagar

Reproduz Previsoes Pagar dentro do grupo fornecedores: `ItemPrevisao` com os mesmos INNER JOINs em `GrupoCentroCusto` e `CentroCusto`. Mantem `ip.Vencimento >= '20230101'`, inclusive ao filtrar DtCadastro. Nao acrescenta JOIN em Fornecedor, portanto CodFor nulo/orfao continua elegivel dentro do grupo permitido. Sem filtro `tipo`, inclui true, false e NULL.

Todos os campos sao nullable. Os codigos de centro/grupo sao textos, preservando zeros a esquerda e letras. Datas usam `DateTime?` com horario original em ISO 8601, sem Z/deslocamento ou truncamento. A existencia e a precisao dos horarios fisicos ainda dependem do banco.

| Campo JSON | Origem | Tipo .NET |
|---|---|---|
| vencimento | ip.Vencimento | DateTime? |
| valor | ip.Valor | decimal? |
| loja | ip.Empresa | int? |
| tipo | ip.Previsao | string? |
| codFornecedor | ip.CodFor | int? |
| codGrupoCentroCusto | ip.Codgrupo | string? |
| codCentroCusto | ip.CentroCusto | string? |
| dtCadastro | ip.DtCadastro | DateTime? |
| grupoCentroCusto | gcc.Nome, alias original GrupoCentorCusto | string? |
| centroCusto | cc.Nome | string? |

`tipo` retorna os textos `"true"` e `"false"`. Somente booleanos, textos true/false sem distinguir maiusculas, e 0/1 inteiros ou textuais sao equivalencias aceitas. NULL permanece null. Valor inesperado falha como erro da origem (500), sem converte-lo arbitrariamente em true e sem expor o valor na resposta/log. O filtro usa as mesmas equivalencias explicitas. Nao sao presumidos textos como `sim`, `nao` ou qualquer texto preenchido.

As fontes permanecem separadas. A medida DAX de previsao de pagamento soma valor para tipo="true"; a de compra para tipo="false". `REMOVEFILTERS(AjusteCapitalizacao[AjusteCapitalizacao])` pertence ao dashboard. Nao somar automaticamente previsoes e despesas, pois os anexos nao comprovam ausencia de sobreposicao.

## Filtros e resposta

Todos os filtros sao opcionais e combinados por AND. Todos os valores sao parametros SQL tipados; colunas de data e fragmentos de pago/tipo sao escolhidos por listas fixas no servidor.

| Filtro | Contrato |
|---|---|
| dataInicio, dataFim | Informar ambas ou omitir ambas; YYYY-MM-DD inclusivos. Minimo 1753-01-01, fim maximo 9999-12-30. Sem limite de quantidade de dias. |
| tipoData | vencimento (padrao) ou cadastro; cadastro corresponde a c.Cadastro ou ip.DtCadastro, nunca a data de pagamento. |
| loja | Empresa; inteiro nao negativo. |
| codFornecedor | CodFor; inteiro nao negativo. Cadastro existente: GET /api/fornecedor. |
| codCentroCusto | Inteiro nao negativo em Despesas; texto de 1 a 200 caracteres em Previsoes. |
| codGrupoCentroCusto | Inteiro nao negativo em Despesas; texto de 1 a 200 caracteres em Previsoes. Apenas restringe dentro do grupo fornecedores; outro grupo retorna []. |
| codFormaPagamento | Somente Despesas; inteiro nao negativo sobre FormaPagto. |
| pago | Somente Despesas; true, false ou nulo. Omitido inclui todos. nulo aplica IS NULL, diferente de false. |
| tipo | Somente Previsoes; true ou false. Omitido inclui todos, inclusive nulos. |

O periodo adiciona `>= @DataInicio AND < @DataFimExclusivo`, com o inicio do dia seguinte ao fim, sobre a coluna escolhida. O fim inclui linhas com horario no ultimo dia. O corte historico permanece sobre Vencimento. Horas eventualmente informadas nos parametros de periodo sao reduzidas ao dia, conforme o padrao dashboard.

HTTP 200 retorna array completo, inclusive `[]` quando a consulta nao encontra linhas. Nao existe DISTINCT, agrupamento, paginacao, truncamento ou coluna inventada de documento/parcela/baixa/chave. `page`/`pageSize`, filtros invalidos, enums desconhecidos, datas invalidas/parciais/invertidas ou fim alem do limite retornam 400. Autenticacao: 401; configuracao ausente: 503; timeout: 504; falha de consulta/mapeamento: 500.

Exemplos (enviar `X-API-Key`):

```http
GET /api/dashboard/contas-a-pagar?dataInicio=2026-11-01&dataFim=2026-11-30&loja=1
GET /api/dashboard/contas-a-pagar?dataInicio=2026-11-01&dataFim=2026-11-30&tipoData=cadastro&codFornecedor=10&pago=nulo
GET /api/dashboard/contas-a-pagar?pago=false&codCentroCusto=1&codGrupoCentroCusto=2&codFormaPagamento=1
GET /api/dashboard/previsoes-pagar?dataInicio=2026-11-01&dataFim=2026-11-30&loja=1&tipo=true
GET /api/dashboard/previsoes-pagar?tipoData=cadastro&codCentroCusto=001&codGrupoCentroCusto=G01&tipo=false
```

## Validacao executada e pendencias

Compilacao Release: passou com 0 avisos e 0 erros. Suite Dashboard: 288 verificacoes passaram, incluindo parsers SQL Server 2005/2008, projecoes/DTOs, preservacao de nulos/false/precisao, codigos textuais, datas/horarios, filtros, restricao obrigatoria ao grupo fornecedores, seguranca e Swagger HTTP isolado. Tambem passaram as 27 verificacoes existentes de CRM e a suite de compatibilidade SQL. O runner exporta o OpenAPI real da aplicacao. A instancia HTTP sem credenciais valida 401/400/503; sucesso 200 com dados reais depende da integracao SQL.

```powershell
dotnet build ApiGrupos.csproj -c Release
dotnet run --project tests/ApiGrupos.Dashboard/ApiGrupos.Dashboard.csproj -c Release -- --export-openapi
```

Nao ha conexao SQL configurada neste ambiente. Nao foram confirmados os tipos fisicos, a precisao/escala, as chaves, a cardinalidade, os valores inesperados de Previsao nem os totais do ERP/Power BI. Os tipos dos DTOs seguem o contrato dos anexos e os padroes locais; podem exigir ajuste apos a conferencia real. Nenhuma linha ou estrutura do ERP foi alterada.

A integracao opcional existente foi estendida. Configure `APIGRUPOS_TEST_SQL_CONNECTION` no ambiente local por mecanismo seguro, conforme [VALIDACAO_DASHBOARD.md](../VALIDACAO_DASHBOARD.md), e execute:

```powershell
dotnet run --project tests/ApiGrupos.Dashboard/ApiGrupos.Dashboard.csproj -c Release -- --sql
```

Esse modo executa [conferir-contas-pagar.sql](../scripts/conferir-contas-pagar.sql) somente leitura: tipos/nulos/precisao/escala, indices/chaves, codigos repetidos das dimensoes, cardinalidade e somas por periodo/loja. Valida os metadados das projecoes; exige decimal SQL com precisao <= 28 para a garantia conservadora de representacao .NET e Pago bit, sinalizando necessidade de ajuste se diferirem.

O runner compara todas as linhas/campos, quantidade, SUM(Valor), SUM(Vlpago), residual e somas das previsoes por tipo com os SQLs originais, para novembro/2026 e loja 1, sempre dentro do grupo fornecedores. Execute sobre fotografia estavel; mudancas concorrentes entre os SELECTs podem causar divergencia. Compare tambem com a mesma fotografia do Power BI filtrada para fornecedores quando disponivel. As copias originais estao em `tests/ApiGrupos.Dashboard/originais/`, intactas; o runner normaliza o literal historico na execucao e aplica aliases/filtros externos, incluindo a restricao obrigatoria do grupo.

As fixtures opcionais usam apenas #temporarias e cobrem orfaos nos JOINs, multiplicidade, cortes historicos, fim com horario, pagos true/false/null, previsoes true/false/null e 0/1, precisao, codigos com zeros/letras e filtros. Elas foram compiladas e tiveram a sintaxe validada, mas sua execucao SQL permanece pendente. Sem `--sql`, o runner informa PENDENTE explicitamente; nunca declara homologacao SQL.
