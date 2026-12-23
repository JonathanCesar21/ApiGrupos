# Documentacao da API ApiGrupos

## CPF no RH - 23/12/2026, instalador 1.3.16

Incluido `cpf` no retorno de `GET /api/rh/funcionarios`, obtido de `Clientes.CPF` pelo vinculo `Fornecedor.codcli = Clientes.Codigo`. Retorna texto preservando zeros a esquerda e formatacao, ou `null` quando nao ha cliente vinculado ou CPF informado. O funcionario continua na listagem mesmo sem cadastro de cliente. Instalar a versao 1.3.16 e reiniciar a API para disponibilizar o campo. [Contrato de RH](docs/RH.md). Validacao SQL real pendente de conexao de testes.

## RH - 23/12/2026, instalador 1.3.15

Incluidas seis rotas em `/api/rh`: `funcionarios`, `cargos`, `lojas`, `aniversariantes`, `movimentacoes` e `resumo`. O cadastro inclui loja/cargo vinculados, salario, admissao/demissao, nascimento, idade calculada, sexo e WhatsApp. Todos os indicadores de funcionarios exigem `Fornecedor.Ckfuncionario = 1`; LEFT JOINs preservam cadastros incompletos. Resumo separa quadro atual das movimentacoes do periodo e usa apenas salarios cadastrados; pagamentos/CPagar ficam fora do modulo. Exigem `X-API-Key`. [Contrato, filtros, exemplos e limites da validacao](docs/RH.md). Instalar a versao 1.3.15 e reiniciar a API no servidor para disponibilizar as rotas. Homologacao SQL real pendente de conexao de testes.

## Fotos dos produtos - 22/12/2026, instalador 1.3.14

Incluido `GET /api/produtos/fotos`, com os campos `codigo`, `referencia`, `foto`, `codcor` e `cor`. Preserva os `LEFT JOINs` da consulta original, incluindo produtos sem foto e repeticoes por variacao ou multiplas fotos, sem corte por data de cadastro. Filtros opcionais por codigo e referencia, com paginacao opcional. Fotos binarias retornam em Base64; textos e valores nulos sao preservados. Exige `X-API-Key`. Instalar a versao 1.3.14 e reiniciar a API no servidor para disponibilizar a rota. Compilacao e 687 verificacoes locais aprovadas; integracao SQL real pendente de conexao de testes.

## Historico de pedidos e parcelas dos acordos - 19/12/2026, instalador 1.3.13

Incluido `GET /api/contas-receber/acordos/historico`, com alias `/api/contasreceber/acordos/historico`, consultando diretamente `CReceberArq`. Retorna `codCli`, `vencimento`, `valor`, `parcela`, `total_parcelas` (NParcelas), `pedido`, `dtPedido`, `empresa` e `acordo`. Filtros opcionais por cliente, acordo, pedido, empresa e periodo por vencimento/pedido; sem filtros, retorna todo o arquivo preservado. Uma linha por registro original, sem agrupar ou recalcular valores. Requer `X-API-Key`. [Contrato, exemplos e limites](docs/HISTORICO_ACORDOS.md). Instalar a versao 1.3.13 e reiniciar a API no servidor.

## Ultima atualizacao do cliente - 18/12/2026, instalador 1.3.12

Incluido `dtAtualiza` nas respostas de `GET /api/clientes` e `GET /api/clientes/{codigo}`, obtido de `Clientes.dtAtualiza`. Retorna a data e hora da ultima atualizacao cadastral em ISO 8601, preservando o horario do banco sem conversao de fuso (exemplo: `2026-12-18T10:30:00`), ou `null` quando nao informada. Instalar a versao 1.3.12 e reiniciar a API no ambiente alvo para disponibilizar o campo.

## Inicio no trabalho - 18/12/2026, instalador 1.3.11

Incluido `trabalhadesde` nas respostas de `GET /api/clientes` e `GET /api/clientes/{codigo}`, unindo `Clientes.DiaTrabalho`, `Clientes.MesTrabalho` e `Clientes.AnoTrabalho`. Retorna texto no formato `DD/MM/AAAA`, ou `null` para datas incompletas ou invalidas. Instalar a versao 1.3.11 e reiniciar a API no ambiente alvo para disponibilizar o campo.

## Profissao, valores pagos registrados e envios externos — 17/12/2026, instalador 1.3.10

Incluidos `profissao` no cadastro e CRM, `seq` nos titulos de CReceber, a consulta `/api/contas-receber/recebimentos` com fontes separadas `creceber` e `creceberoff`, e o filtro opcional `enviado` nas consultas de terceiros e dashboard. O recorte de enviados externos usa `status=0&enviado=true`; acordos usam `status=1`. Valores de terceiros continuam nominais. Nao foi confirmada a aditividade das fontes de recebimentos nem uma origem financeira de estornos. [Resumo completo e instrucoes para a IA consumidora](docs/ATUALIZACAO_1.3.10.md). Instalar a versao 1.3.10 e reiniciar a API no ambiente alvo antes de ativar os recursos.

## Consultas de CReceber por cliente — 14/12/2026, instalador 1.3.9

Adicionadas `GET /api/contas-receber/titulos` e `GET /api/contas-receber/resumo`, independentes do dashboard. Filtros `codCli`, `situacao=todos/pagos/abertos`, `loja`, `codFormaPgt` e periodo opcional por vencimento/pedido/baixa. Com `codCli`, consultam todo o historico, sem corte de 70 dias nem limite de duracao do periodo. Sem cliente, exigem periodo de ate 120 dias. O resumo calcula quantidades e valores nominais dos pagos e abertos diretamente no SQL. [Contrato](docs/CONTAS_A_RECEBER.md), [migracao do CRM](INTEGRACAO_CLIENTES_CRM.md) e [prompt pronto](docs/PROMPT_MIGRACAO_CRM_CRECEBER.md). Instalar a versao 1.3.9 e reiniciar a API no ambiente alvo antes de ativar os consumidores.

## Capitalizacao — 04/12/2026, instalador 1.3.8

Corrigidas `/api/recebimentos/crediarista/capitalizacao` e sua nova rota equivalente `/api/dashboard/capitalizacao`: MAQ STONE PIX e RV CARDS incluidos; formas CIELO excluidas. CHEQUE PRE entra por DtPedido de CReceber, pago ou nao, com venda vinculada por pedido/loja, sem somar novamente na baixa. Demais formas continuam por Baixa de ContaReceber. Somar `valorCapitalizacao` e usar `dataCapitalizacao` no calendario. Contrato, filtros e ajuste do Power BI: [Capitalizacao](docs/CAPITALIZACAO.md).

## Contas a pagar e previsoes — 30/11/2026

Adicionadas `GET /api/dashboard/contas-a-pagar` (CPagar/Despesas, desde 2017) e `GET /api/dashboard/previsoes-pagar` (ItemPrevisao, desde 2023), conforme os SQLs do Power BI. Ambas aceitam periodo opcional por vencimento/cadastro, loja, fornecedor, centro e grupo de centro de custo. Despesas aceita tambem forma de pagamento e pago=true/false/nulo; Previsoes aceita tipo=true/false. Sem pago/tipo, incluem todos os valores, inclusive nulos. Mantem INNER JOINs, nulos, arrays completos e autenticacao existente.

Ambas as rotas sao restritas ao grupo de centro de custo **fornecedores**, por regra fixa no SQL; parametros nao ampliam esse acesso. Contrato, campos, exemplos e limites da validacao: [Contas a pagar](docs/CONTAS_A_PAGAR.md). Swagger/OpenAPI atualizado em [docs/openapi.json](docs/openapi.json). Implementacao compilada e validada localmente; esquema real e reconciliacao com ERP/Power BI pendentes de conexao SQL. Nao publicada.

## Ampliacoes Book Lojas — 17/11/2026

Foram implementadas 12 rotas separadas em `/api/dashboard/*`, sem alterar as regras das rotas atuais de vendas, estoque, entradas, crediarista, terceiros e produtos. Subgrupos recebeu a correcao da paginacao/contagem e o campo adicional `departamentoCodigo`, preservando os campos anteriores. O pipeline de autenticacao permanece o mesmo.

**Implementacao local, ainda nao publicada. Conferencia do esquema real e integracao SQL pendentes por ausencia de conexao de homologacao, conforme autorizado pelo operador.** Sintaxe SQL validada localmente nao comprova os nomes e tipos no ERP.

- [Contrato completo e mapa indicador → endpoint → campos → filtros → transformacao para a Lovable](INTEGRACAO_DASHBOARD_LOVABLE.md)
- [OpenAPI gerado pela aplicacao, incluindo as rotas e campos novos](docs/openapi.json)
- [Testes, limites da validacao e configuracao de APIGRUPOS_TEST_SQL_CONNECTION](VALIDACAO_DASHBOARD.md)

| GET | Finalidade | Filtros principais |
|---|---|---|
| `/api/dashboard/recebimentos` | Todas as formas/pedidos de ContaReceber, baixas desde 2022 | Periodo obrigatorio; tipoData=baixa/vencimento; loja; lojaRecebimento |
| `/api/dashboard/titulos` | CReceber integral, sem corte de 70 dias | Periodo opcional; tipoData=pedido/vencimento/baixa; situacao; loja |
| `/api/dashboard/metas-lojas` | Metas mensais aditivas desde 2022 | ano; mes; loja |
| `/api/dashboard/metas-vendedores` | Metas por codigo de vendedor desde 2022 | ano; mes; loja da meta |
| `/api/dashboard/vendedores` | Cadastro minimo, incluindo historicos | loja; codVend |
| `/api/dashboard/entradas-a-confirmar` | EntradaControle + ProdutoBarras por barras | loja; periodo opcional sem limite |
| `/api/dashboard/transferencias` | UNION ALL dos dois ramos do PBIX | origem; loja; periodo opcional sem limite; tipoTransferencia; somentePendentes |
| `/api/dashboard/ativacoes` | Primeira compra historica, antes do filtro | Periodo obrigatorio; loja |
| `/api/dashboard/referencias` | Menor codigo elegivel por referencia, sem corte 2025 | referencia exata opcional |
| `/api/dashboard/terceiros` | CReceberCob + CobrancaTerceiros do PBIX | Periodo obrigatorio por vencimento; loja; status; enviado opcional na API atualizada |
| `/api/dashboard/vendas-agregado` | Faturamento/custo pelas formulas do detalhe | Periodo obrigatorio; loja |
| `/api/dashboard/entradas-agregado` | Quant*Venda e Quant*Valor apos deduplicacao global desde 2022 | Periodo obrigatorio; loja |

Todas as rotas novas retornam arrays completos; nao aceitam `page`/`pageSize` (400), pois nao foram confirmadas chaves estaveis para paginar os fatos. Periodos de eventos e periodos opcionais de titulos tem limite de 120 dias inclusivos. Fotografias permitem omitir ambas as datas. DataFim e inclusiva, datas ISO sem deslocamento UTC, valores/quantidades decimais e nulos preservados. Timeout SQL de 60 s, com cancelamento. Essas regras sao especificas das rotas novas; os limites legados abaixo permanecem.

Desde a versao 1.3.8, a capitalizacao do dashboard usa `/api/dashboard/capitalizacao`, com a mesma regra da rota de capitalizacao anterior agora corrigida. A fonte `/api/dashboard/recebimentos` permanece completa para os indicadores de recebimento real. Para terceiros do PBIX, preferir `/api/dashboard/terceiros`: o INNER JOIN e o campo nomeCobranca nao foram introduzidos silenciosamente na rota de cobranca existente.

## Visao geral

- URL local padrao: `http://localhost:5122`
- Swagger: `/swagger` protegido por usuario/senha admin.
- Formato das respostas: JSON, exceto a pagina `/configuracao`.
- Os endpoints comuns da API exigem o header `X-API-Key`.
- As credenciais do SQL Server sao configuradas e mantidas apenas em memoria.

## Seguranca

### API key

Todos os endpoints em `/api/*`, exceto `/api/configuracao/*`, exigem uma API key no header:

```http
X-API-Key: SUA_API_KEY
```

A aplicacao cliente deve guardar a chave em variavel de ambiente ou arquivo local nao versionado. O servidor deve guardar apenas o SHA-256 da chave em `ApiSecurity:ApiKeyHash`.

Configuracao por variaveis de ambiente:

```powershell
$env:ApiSecurity__ApiKeyHash = "SHA256_DA_API_KEY"
```

### Acesso admin

As rotas `/swagger`, `/swagger/*`, `/configuracao` e `/api/configuracao/*` exigem Basic Auth de admin.

Configuracao por variaveis de ambiente:

```powershell
$env:ApiSecurity__AdminUsername = "admin"
$env:ApiSecurity__AdminPasswordHash = "SHA256_DA_SENHA_ADMIN"
```

Para calcular o SHA-256 de um segredo no PowerShell:

```powershell
$segredo = "troque-este-valor"
$sha256 = [System.Security.Cryptography.SHA256]::Create()
$bytes = $sha256.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($segredo))
(-join ($bytes | ForEach-Object { $_.ToString("x2") }))
```

Nao envie a API key por query string e nao salve chaves reais em arquivos versionados.

## Regras comuns

### Paginacao opcional

Os endpoints de cadastros aceitam:

- `page`: numero da pagina, iniciando em `1`.
- `pageSize`: quantidade de itens por pagina, entre `1` e `150000`.

Se nenhum parametro de paginacao for enviado, o endpoint retorna diretamente um array com todos os registros.
Se apenas um dos parametros for enviado, `page` assume `1` e `pageSize` assume `100` quando ausentes.

Exemplo:

```http
GET /api/categoria?page=1&pageSize=100
```

Resposta paginada:

| Campo | Tipo | Descricao |
|---|---|---|
| `page` | inteiro | Pagina atual. |
| `pageSize` | inteiro | Quantidade maxima de itens da pagina. |
| `total` | inteiro | Total de registros encontrados. |
| `totalPages` | inteiro | Total de paginas. |
| `items` | array | Registros da pagina atual. |

### Filtro por periodo

Os endpoints de vendas e entradas que consultam por periodo exigem:

- `dataInicio`: primeiro dia incluido no resultado, no formato `YYYY-MM-DD`.
- `dataFim`: ultimo dia incluido no resultado, no formato `YYYY-MM-DD`.

Nao existe limite de dias para o intervalo. As consultas possuem timeout de 60 segundos e podem ser canceladas ao abortar a requisicao HTTP.
Os endpoints agregados aceitam consultas a partir de `2024-01-01`; datas iniciais anteriores sao recusadas.

### Status HTTP comuns

| Status | Significado |
|---|---|
| `200` | Consulta executada com sucesso. |
| `400` | Parametros invalidos ou ausentes. |
| `401` | Credenciais admin ausentes/invalidas ou API key ausente/invalida. |
| `500` | Erro ao executar ou processar a consulta. |
| `503` | Credenciais do banco ou seguranca da API ainda nao configuradas. |
| `504` | Consulta de vendas, entradas, estoque das lojas ou controle de volumes excedeu 60 segundos. |

## Configuracao

### `GET /configuracao`

Exibe uma pagina HTML para informar usuario e senha do SQL Server.

### `POST /api/configuracao/credenciais`

Configura as credenciais do SQL Server em memoria.

Corpo:

| Campo | Tipo | Descricao |
|---|---|---|
| `usuario` | texto | Usuario do SQL Server. |
| `senha` | texto | Senha do SQL Server. |

Resposta:

| Campo | Tipo | Descricao |
|---|---|---|
| `mensagem` | texto | Confirmacao da configuracao. |

### `GET /api/configuracao/status`

Informa se as credenciais do banco estao configuradas.

| Campo | Tipo | Descricao |
|---|---|---|
| `configurado` | booleano | `true` quando a API possui credenciais em memoria. |

## Clientes

### `GET /api/clientes`

Lista clientes de forma paginada para uso no CRM. A resposta sempre usa paginacao, mesmo quando `page` e `pageSize` nao sao informados.

Parametros:

| Parametro | Obrigatorio | Descricao |
|---|---|---|
| `busca` | nao | Busca por nome, codigo, telefone, WhatsApp, telefone de referencia, bairro ou cidade. |
| `loja` | nao | Filtra pela loja cadastrada no cliente (`Clientes.Loja`). |
| `page` | nao | Pagina atual. Padrao `1`. |
| `pageSize` | nao | Quantidade de clientes por pagina. Padrao `100`. |

Exemplo:

```http
GET /api/clientes?busca=maria&loja=10&page=1&pageSize=50
```

Resposta:

| Campo | Descricao |
|---|---|
| `page` | Pagina atual. |
| `pageSize` | Quantidade maxima de itens da pagina. |
| `total` | Total de clientes encontrados. |
| `totalPages` | Total de paginas. |
| `items` | Lista de clientes. |

Campos de cliente:

| Campo | Descricao |
|---|---|
| `codigo` | Codigo do cliente. |
| `nome` | Nome do cliente. |
| `profissao` | Descricao da profissao, vinculada por `Clientes.Profissao = Profissao.Codigo`. Usa MAX(Descricao) por codigo para evitar duplicar clientes se o cadastro de profissoes repetir codigos. Retorna `null` sem correspondencia. |
| `trabalhadesde` | Data de inicio no trabalho, formada por `Clientes.DiaTrabalho`, `Clientes.MesTrabalho` e `Clientes.AnoTrabalho`, como texto no formato `DD/MM/AAAA` (exemplo: `05/03/2020`). Retorna `null` quando algum componente esta ausente ou a data e invalida. |
| `bairro` | Bairro do cliente. |
| `nomeCidade` | Cidade do cliente. |
| `dtNascimento` | Data de nascimento. |
| `dtAtualiza` | Data e hora da ultima atualizacao do cadastro (`Clientes.dtAtualiza`), em ISO 8601, sem conversao de fuso. Retorna `null` quando nao informada. |
| `sexo` | Homem, Mulher ou Nao informado. |
| `codGrupo` | Grupo do cliente. |
| `limite` | Limite cadastrado. |
| `renda` | Renda cadastrada. |
| `idade` | Idade cadastrada. |
| `loja` | Loja cadastrada no cliente. |
| `fone` | Telefone principal. |
| `fwhats` | Numero de WhatsApp do cliente (`Clientes.Fwhats`). |
| `foneReferencia1` | Telefone de referencia 1. |
| `foneReferencia2` | Telefone de referencia 2. |

### `GET /api/clientes/{codigo}`

Retorna a ficha cadastral de um cliente pelo codigo.

Inclui `profissao` com a mesma regra da listagem. O `LEFT JOIN` preserva clientes sem profissao cadastrada.

Inclui tambem `trabalhadesde` com o mesmo formato e tratamento de datas da listagem.

Inclui `dtAtualiza` com a mesma data e hora de ultima atualizacao cadastral retornada na listagem.

Exemplo:

```http
GET /api/clientes/12345
```

### `GET /api/clientes/crm`

Guia das alteracoes para integrar ao CRM, com tipos, exemplo JSON e tratamento de valores nulos: [INTEGRACAO_CLIENTES_CRM.md](INTEGRACAO_CLIENTES_CRM.md). O pacote 1.3.5, de 22/10/2026, inclui o campo `celular` no retorno e na busca do CRM e limita as transferencias entre lojas pendentes a registros desde 01/06/2026. Os indicadores de historico foram implementados e medidos na versao 1.3.3.

Retorna clientes com indicadores consolidados para o CRM e campanhas. Este endpoint foi criado para evitar que o CRM precise fazer varias consultas pesadas em recebimentos, terceiros e cadastro para calcular "sem parcelas em aberto", limite disponivel e quitacao de carne.

O cadastro inclui `profissao` como texto ou `null`, obtida de `Clientes.Profissao` e `Profissao.Descricao`, com ou sem historico. Usa a tabela Clientes diretamente: CCliente e uma view que tambem inclui empresas e pode repetir codigos. A inclusao esta no codigo e requer atualizacao da API no ambiente alvo.

Os telefones retornados incluem `fone`, `celular`, `fwhats`, `foneReferencia1` e `foneReferencia2`. O campo `celular` vem diretamente de `Clientes.celular`, como texto ou `null`, com ou sem historico, e tambem participa do filtro `busca`.

A resposta sempre usa paginacao.

Parametros:

| Parametro | Obrigatorio | Descricao |
|---|---|---|
| `busca` | nao | Busca por nome, codigo, telefone, WhatsApp, telefone de referencia, bairro ou cidade. |
| `codCli` | nao | Filtra um cliente especifico. |
| `loja` | nao | Filtra pela loja cadastrada no cliente (`Clientes.Loja`). |
| `codGrupo` | nao | Filtra por `Clientes.CodGrupo`. |
| `sexo` | nao | Aceita `0`/`homem`, `1`/`mulher` ou `nao-informado`. |
| `rendaMin` | nao | Renda minima cadastrada. |
| `rendaMax` | nao | Renda maxima cadastrada. |
| `limiteDispMin` | nao | Limite disponivel minimo, ja descontando crediario e terceiros em aberto. |
| `limiteDispMax` | nao | Limite disponivel maximo, ja descontando crediario e terceiros em aberto. |
| `somenteSemParcelasEmAberto` | nao | Quando `true`, retorna apenas clientes sem aberto em `CReceber` e sem aberto em `CReceberCob`. |
| `somenteComParcelasEmAberto` | nao | Quando `true`, retorna apenas clientes com aberto em `CReceber` ou `CReceberCob`. |
| `comTerceiros` | nao | Quando `true`, retorna apenas clientes com aberto em `CReceberCob`. |
| `semTerceiros` | nao | Quando `true`, retorna apenas clientes sem aberto em `CReceberCob`. |
| `quitacaoDe` | nao | Filtra por `dtUltimaQuitacaoCarne` maior ou igual a esta data (`YYYY-MM-DD`). |
| `quitacaoAte` | nao | Filtra por `dtUltimaQuitacaoCarne` menor ou igual a esta data (`YYYY-MM-DD`). |
| `incluirHistorico` | nao | Padrao `true`. Inclui o objeto `historico` com pagamentos dos ultimos 12 meses e pedidos de acordo/terceiros de todo o historico existente. Com `false`, executa a consulta anterior e omite esse objeto. |
| `page` | nao | Pagina atual. Padrao `1`. |
| `pageSize` | nao | Quantidade de clientes por pagina. Padrao `100`. |

Exemplos:

```http
GET /api/clientes/crm?quitacaoDe=2026-07-01&quitacaoAte=2026-07-31&somenteSemParcelasEmAberto=true&limiteDispMin=500&page=1&pageSize=100
```

```http
GET /api/clientes/crm?codCli=2656405
```

Campos adicionais de indicadores:

| Campo | Descricao |
|---|---|
| `celular` | Numero de celular do cadastro (`Clientes.celular`), retornado como texto ou `null`. |
| `dtCadastro` | Data de cadastro do cliente (`Clientes.cadastro`), em texto no formato `DD/MM/AAAA`, sem horario. Exemplo: `2026-10-19 09:50:19.990` retorna `19/10/2026`. Retorna `null` quando nao ha data de cadastro. |
| `qtdEmAbertoCrediario` | Quantidade de parcelas em aberto em `CReceber` (`Pago IS NULL`). |
| `totalEmAbertoCrediario` | Soma de `CReceber.Valor` em aberto. |
| `qtdEmAbertoTerceiros` | Quantidade de parcelas em aberto em `CReceberCob` (`Recebimento IS NULL`). |
| `totalEmAbertoTerceiros` | Soma de `CReceberCob.Valor` em aberto, sem juros. |
| `qtdParcelasEmAberto` | Soma de abertos do crediario e terceiros. |
| `totalEmAberto` | Soma de aberto do crediario e terceiros. |
| `temParcelasEmAberto` | `true` quando `qtdParcelasEmAberto > 0`. |
| `limiteDisponivel` | `limite - totalEmAberto`. Quando limite estiver nulo, considera `0` no calculo. |
| `dtVencimentoMaisAntigoEmAberto` | Menor vencimento em aberto entre `CReceber` e `CReceberCob`. |
| `diasMaiorAtraso` | Dias desde o vencimento mais antigo em aberto. Retorna `0` para vencimentos futuros e `null` quando nao ha aberto. |
| `dtUltimaBaixa` | Maior `CReceber.Baixa` do cliente. |
| `dtUltimaQuitacaoCarne` | Maior data de quitacao de carne/pedido. Considera pedidos de `CReceber` com todas as parcelas pagas e sem parcela em aberto no mesmo pedido em `CReceberCob`. |

Regra de quitacao de carne:

- Agrupa `CReceber` por `CodCli` e `Pedido`.
- Um pedido so conta como quitado quando nao existe parcela com `Pago IS NULL`.
- A data da quitacao do pedido e `MAX(Baixa)`.
- O cliente recebe `dtUltimaQuitacaoCarne = MAX(data de quitacao dos pedidos quitados)`.
- Se existir titulo em aberto em `CReceberCob` para o mesmo `CodCli` e `Pedido`, o pedido nao conta como quitado.

Historico de pagamentos e encaminhamentos:

```http
GET /api/clientes/crm?codCli=2021001
GET /api/clientes/crm?codCli=2021001&incluirHistorico=false
```

Os novos campos ficam dentro de `items[].historico`. Os campos anteriores, incluindo `qtdEmAbertoTerceiros` e `totalEmAbertoTerceiros`, continuam no item principal.

**Regra legada dos agregados:** esses campos e os filtros `comTerceiros`/`semTerceiros` consideram `CReceberCob` sem separar status. O historico identifica acordos pelo prefixo `AC` e terceiros pela presenca nessa fonte. Essa implementacao nao equivale a classificacao por tipo confirmada em 17/12/2026 (`Status = 0`: cobranca externa; `Status = 1`: acordo). Para distinguir os tipos, consultar `/api/contas-receber-terceiros/titulos` com `status` explicito. Datas de `CReceberCob` usadas no historico nao comprovam valores efetivamente recebidos. Os agregados nao foram recalculados nesta alteracao.

| Campo em `historico` | Descricao |
|---|---|
| `qtdEncaminhamentosHistorico` | Pedidos distintos por cliente, reunindo pedidos `AC` de `CReceber` e todos os pedidos de `CReceberCob`, pagos ou em aberto. Um pedido presente nas duas fontes conta uma vez. |
| `qtdAcordosHistorico` | Pedidos distintos iniciados por `AC`, nas duas fontes, sem limite de data. |
| `qtdAcordosEmAberto` | Acordos que ainda possuem pelo menos uma parcela em aberto em qualquer fonte. |
| `qtdAcordosQuitados` | Acordos sem parcelas em aberto nas fontes consultadas. |
| `qtdEncaminhamentosTerceirosHistorico` | Pedidos distintos existentes em `CReceberCob`, incluindo os ja recebidos. |
| `qtdEncaminhamentosTerceirosEmAberto` | Pedidos de terceiros com pelo menos uma parcela sem recebimento. |
| `qtdEncaminhamentosTerceirosQuitados` | Pedidos de terceiros cujas parcelas nessa fonte possuem recebimento. |
| `qtdParcelasPagas12Meses` | Parcelas pagas nos ultimos 12 meses, pela data da baixa no crediario ou recebimento em terceiros. |
| `qtdParcelasPagasComAtraso12Meses` | Parcelas desse periodo com pagamento em dia posterior ao vencimento. |
| `qtdParcelasPagasSemVencimento12Meses` | Pagamentos cujo vencimento esta ausente, impossibilitando classificar o atraso. |
| `mediaDiasAtraso12Meses` | Media de dias de atraso somente entre as parcelas pagas com atraso, com duas casas decimais. Sem pagamentos, retorna `null`; pagamentos conhecidos sem atraso retornam `0`. |
| `percentualParcelasPagasComAtraso12Meses` | `100 * atrasadas / pagas`, com duas casas decimais. Sem pagamentos ou com vencimentos ausentes, retorna `null`. |
| `diaHabitualPagamento` | Dia central da faixa habitual, ou `null` quando os dados nao sustentam um padrao. `31` tambem representa o ultimo dia de meses mais curtos. |
| `concentracaoDiaHabitualPagamento` | Percentual ponderado de pagamentos na faixa de dois dias antes/depois do dia estimado. Mede concentracao, nao probabilidade nem data de recebimento de salario. |
| `qtdDatasPagamento12Meses` | Quantidade de datas distintas de pagamento usadas para estimar o habito. Vinte parcelas pagas no mesmo dia representam uma data. |
| `qtdMesesComPagamento12Meses` | Quantidade de meses com pagamento dentro da janela analisada. |

A janela inclui a data atual do SQL Server, exclui pagamentos futuros e comeca na mesma data de 12 meses atras. Atraso usa dias de calendario; horario diferente no mesmo dia nao conta como atraso. Usa `Pago IS NOT NULL` e `Baixa` em `CReceber`, e `Recebimento` em `CReceberCob`. Conforme a regra do ERP, parcelas transferidas nao permanecem no crediario, permitindo reunir os pagamentos com `UNION ALL`. A consulta nao aplica os cortes de 70 dias de vencimento ou de 120 dias de periodo existentes em outros endpoints.

O habito considera cada data uma vez e distribui um voto mensal entre as datas daquele mes. O mes atual e os dois anteriores recebem peso 3; os tres meses anteriores a esses recebem peso 2; os demais recebem peso 1. Pagamentos no ultimo dia do mes sao representados pelo dia 31. A faixa considera a virada do mes, por exemplo dias 31 e 1. Sao exigidos pelo menos tres meses com pagamentos e concentracao de 60% na faixa de mais ou menos dois dias. Empates favorecem menor distancia ao centro, maior peso no dia exato e pagamentos mais recentes; persistindo o empate, usa o menor dia. Sem tres meses, dia e concentracao retornam `null`; com padrao disperso, apenas o dia retorna `null`.

As contagens de acordos e terceiros podem se sobrepor: um acordo `AC` enviado a terceiros aparece nas duas categorias, mas uma vez no total de encaminhamentos. Pedidos nulos ou vazios nao representam encaminhamentos identificaveis. Os totais dependem dos registros preservados no ERP; registros excluidos nao podem ser recuperados por esta consulta.

O historico e calculado em lote somente para os clientes da pagina, depois da consulta e paginacao originais. A contagem total de clientes nao executa esses novos calculos. Sao usadas tabelas temporarias da conexao; nenhuma tabela ou indice permanente e criado no ERP.

Verificacoes locais: `dotnet run --project tests/ApiGrupos.ClientesCrmHistorico/ApiGrupos.ClientesCrmHistorico.csproj -c Release`. A integracao SQL opcional requer `APIGRUPOS_TEST_SQL_CONNECTION` e usa apenas tabelas temporarias com dados sinteticos; sua ausencia e reportada como `SKIP`.

Medicao da consulta geral: `scripts/medir-clientes-crm.ps1 -Fase Antes -BaseUrl https://api.apiaob.com.br/`, antes de atualizar o servidor, e depois o mesmo comando com `-Fase Depois`. A chave e lida de `APIGRUPOS_API_KEY` no ambiente ou no `.env` local, ignorado pelo Git. O script percorre todas as paginas com `pageSize=150000`, faz um aquecimento e tres repeticoes, verifica totais e salva estatisticas em `build-check/crm-benchmark`, sem dados individuais. A fase Depois exige o objeto `historico`; a linha de base Antes nao e sobrescrita.

Comparacao concluida em 19/10/2026, antes da implementacao e apos instalar a versao 1.3.3 no mesmo ambiente: 188.274 clientes em duas paginas em todas as execucoes, com um aquecimento e tres amostras por versao. Mediana HTTP: 103,98 s antes e 98,41 s depois (-5,36%). Mediana do tempo total do script, incluindo a leitura do JSON: 176,09 s antes e 213,79 s depois (+21,41%). O JSON completo passou de 129,88 MB para 233,20 MB (+79,55%). O tempo HTTP inclui execucao, serializacao e transferencia pela internet; nao representa apenas o tempo SQL. A variacao das amostras impede atribuir a queda de HTTP a uma melhoria dos calculos. Detalhes e amostras em [DESEMPENHO_CLIENTES_CRM.md](DESEMPENHO_CLIENTES_CRM.md). Para consultas que dispensam o historico, `incluirHistorico=false` evita os novos calculos e o objeto adicional.

## Cadastros

Todos os endpoints desta secao aceitam paginacao opcional.

### `GET /api/categoria`

Lista as categorias de produtos, ordenadas pelo nome.

| Campo | Tipo | Descricao |
|---|---|---|
| `CodCategoria` | inteiro | Codigo da categoria. |
| `NomeCategoria` | texto | Nome da categoria. |

### `GET /api/classificacao-custo`

Lista as classificacoes de custo, ordenadas pela descricao.

| Campo | Tipo | Descricao |
|---|---|---|
| `codigo` | inteiro | Codigo da classificacao de custo. |
| `descricao` | texto | Descricao da classificacao de custo. |

### `GET /api/colecao`

Lista as colecoes, ordenadas pelo nome.

| Campo | Tipo | Descricao |
|---|---|---|
| `colecao` | texto | Nome da colecao. |

### `GET /api/cor`

Lista as cores, ordenadas pela descricao.

| Campo | Tipo | Descricao |
|---|---|---|
| `CodCor` | inteiro | Codigo da cor. |
| `NomeCor` | texto | Nome ou descricao da cor. |

### `GET /api/fornecedor`

Lista os fornecedores, ordenados pelo nome.

| Campo | Tipo | Descricao |
|---|---|---|
| `cod_for` | inteiro | Codigo do fornecedor. |
| `nome_for` | texto | Nome do fornecedor. |

### `GET /api/Grupos`

Lista os grupos de produtos, ordenados pelo nome.

| Campo | Tipo | Descricao |
|---|---|---|
| `id` | inteiro | Codigo do grupo. |
| `nome` | texto | Nome do grupo. |

### `GET /api/Subgrupos`

Lista todos os subgrupos, ordenados pelo nome e codigo. Aceita array completo ou envelope paginado conforme os parametros comuns.

| Campo | Tipo | Descricao |
|---|---|---|
| `id` | inteiro | Codigo do subgrupo. |
| `nome` | texto | Nome do subgrupo. |
| `grupoCodigo` | inteiro ou nulo | Codigo do grupo ao qual pertence. |
| `codNcm` | texto ou nulo | Codigo NCM associado ao subgrupo. |
| `departamento` | texto ou nulo | Nome do grupo associado ao subgrupo. |
| `departamentoCodigo` | inteiro ou nulo | Campo Subgrupos.grupo: 0 eletro, 1 moveis, 2 confeccoes. Confirmacao no esquema real pendente; nao equivale a grupoCodigo. |

As consultas paginadas qualificam as colunas com alias para evitar CodGrupo ambiguo. Contagem e itens usam o mesmo JOIN com Grupos; os quatro caminhos mapeiam o campo novo. O formato e os campos anteriores foram preservados.

### `GET /api/Subgrupos/por-grupo/{grupoCodigo}`

Lista somente os subgrupos pertencentes ao grupo informado na URL. Retorna as mesmas colunas de `/api/Subgrupos`.

| Parametro | Local | Tipo | Descricao |
|---|---|---|---|
| `grupoCodigo` | URL | inteiro | Codigo do grupo usado no filtro. |

### `GET /api/ncm`

Lista os NCMs, ordenados pelo nome. O nome retornado combina codigo e descricao.

| Campo | Tipo | Descricao |
|---|---|---|
| `CodNcm` | inteiro | Codigo NCM. |
| `NomeNcm` | texto | Codigo e nome no formato `codigo - nome`. |

### `GET /api/numeracao`

Lista numeracoes ou tamanhos, ordenados pela descricao.

| Campo | Tipo | Descricao |
|---|---|---|
| `CodNumero` | inteiro | Codigo da numeracao. |
| `Numero` | texto | Descricao da numeracao ou tamanho. |

### `GET /api/secao`

Lista as secoes de produtos, ordenadas pela descricao.

| Campo | Tipo | Descricao |
|---|---|---|
| `codigo` | inteiro | Codigo da secao. |
| `descricao` | texto | Descricao da secao. |

### `GET /api/unidade`

Lista as unidades, ordenadas pelo nome.

| Campo | Tipo | Descricao |
|---|---|---|
| `CodUnidade` | inteiro | Codigo sequencial da unidade. |
| `NomeUnidade` | texto | Nome da unidade. |

## Situacoes tributarias

Estes endpoints aceitam paginacao opcional.

### `GET /api/situacao-tributaria`

Lista todas as situacoes tributarias.

| Campo | Tipo | Descricao |
|---|---|---|
| `CodSituacaoTributaria` | inteiro | Codigo da situacao tributaria. |
| `Descricao` | texto | Descricao da situacao tributaria. |

### `GET /api/situacao-tributaria/rpa`

Lista todas as situacoes tributarias no formato usado por RPA.

| Campo | Tipo | Descricao |
|---|---|---|
| `CodSituacaoTributariaRPA` | inteiro | Codigo da situacao tributaria. |
| `SituacaoTributariaRPA` | texto | Codigo e descricao no formato `codigo - descricao`. |

### `GET /api/situacao-tributaria/simples`

Lista somente as situacoes tributarias marcadas para Simples Nacional (`SN = '1'`).

| Campo | Tipo | Descricao |
|---|---|---|
| `CodSituacaoTributariaSimples` | inteiro | Codigo da situacao tributaria. |
| `SituacaoTributariaSimples` | texto | Codigo e descricao no formato `codigo - descricao`. |

## Produtos

### `GET /api/produto-barras`

Lista variacoes de produtos e codigos de barras vinculados aos produtos cadastrados desde `2025-01-01`. Aceita paginacao opcional e ordena por barras.

Parametros de query:

| Parametro | Tipo | Descricao |
|---|---|---|
| `page` | inteiro opcional | Pagina desejada. Quando informado com `pageSize`, retorna resposta paginada. |
| `pageSize` | inteiro opcional | Quantidade de itens por pagina. Valor maximo: `150000`. |
| `referencias` | texto opcional | Lista de referencias separadas por virgula. Exemplo: `/api/produto-barras?referencias=8523.108BR,26-8523.127BR`. Quando preenchido, ignora paginacao e remove o filtro de cadastro desde `2025-01-01`, retornando todas as variacoes dessas referencias, inclusive antigas. O filtro faz match exato da referencia usando apenas `TRIM` e comparacao case-insensitive; prefixos como `26-` nao sao removidos nem normalizados. |

Sem `referencias`, mantem o comportamento padrao com filtro de cadastro desde `2025-01-01`; se `page` ou `pageSize` forem informados, retorna o envelope paginado. Com `referencias`, retorna uma lista simples de itens.

| Campo | Tipo | Descricao |
|---|---|---|
| `CodProd` | inteiro ou nulo | Codigo do produto. |
| `referencia` | texto | Referencia do produto. |
| `barras` | texto | Codigo de barras. |
| `SubGrupo` | texto | Subgrupo do produto. |
| `DescProd` | texto | Descricao do produto. |
| `Grupo` | texto | Grupo do produto. |
| `CodSecao` | inteiro ou nulo | Codigo da secao. |
| `CodClassificacao` | inteiro ou nulo | Codigo da classificacao. |
| `CodCategoria` | inteiro ou nulo | Codigo da categoria. |
| `Numero` | texto | Numeracao ou tamanho. |
| `Cor` | texto | Cor do produto. |
| `Colecao` | texto | Colecao do produto. |
| `NomeFornecedor` | texto | Nome do fornecedor. |
| `CodFornecedor` | inteiro ou nulo | Codigo do fornecedor. |
| `ValorCusto` | decimal | Valor de custo. |
| `Valor` | decimal | Valor de venda. |

## Estoque

### `GET /api/produtos/fotos`

Guia para o outro sistema: [Consulta e integracao de fotos dos produtos](INTEGRACAO_FOTOS_PRODUTOS.md).

Retorna `Produtos.codigo`, `Produtos.referencia`, `fotosprod.foto`, `ProdutoBarras.codcor` e `Cor.descricao`, usando os `LEFT JOINs` e os `CAST(... AS VARCHAR(100))` da consulta original. Exige `X-API-Key`.

| Parametro | Tipo | Descricao |
|---|---|---|
| `codigo` | inteiro opcional | Codigo exato do produto. |
| `referencia` | texto opcional | Referencia exata, com ate 100 caracteres. Remove espacos nas extremidades do parametro; comparacao conforme a collation do banco. |
| `page`, `pageSize` | inteiros opcionais | Seguem a paginacao comum dos cadastros. Os filtros continuam aplicados na consulta e na contagem. |

Sem parametros retorna um array completo, sem corte por data de cadastro. Com `page` ou `pageSize`, retorna o objeto paginado com `items`. Os filtros de codigo e referencia, quando enviados juntos, sao combinados por `AND`.

```http
GET /api/produtos/fotos?codigo=123
X-API-Key: SUA_API_KEY
```

Exemplo ilustrativo de resposta sem paginacao:

```json
[
  {
    "codigo": 123,
    "referencia": "8523.108BR",
    "foto": "https://exemplo.com/produtos/123.jpg",
    "codcor": 10,
    "cor": "PRETO"
  }
]
```

`foto` preserva o texto armazenado no banco (URL, caminho ou outro texto). Se a coluna for binaria, retorna Base64 puro, sem prefixo `data:`. A API nao carrega arquivos de caminhos armazenados nem infere o MIME da imagem. Produtos sem foto permanecem com `foto: null`; referencia, codigo da cor e descricao ausentes tambem permanecem `null`.

A consulta preserva todas as linhas, incluindo repeticoes causadas por tamanhos/barras da mesma cor ou por varias fotos do produto. `total` conta essas linhas, nao produtos distintos. A ordenacao usa codigo, cor, barras e conteudo da foto para desempatar. A foto e vinculada ao produto por codigo, enquanto a cor vem de `ProdutoBarras` por referencia; a consulta nao estabelece uma foto especifica para cada cor.

Consulta assincrona, com timeout SQL de 60 segundos (`504`) e cancelamento ao abortar a requisicao. Paginacao invalida ou referencia com mais de 100 caracteres retorna `400`; banco sem credenciais retorna `503`. O endpoint e registrado automaticamente pelos controllers e documentado no Swagger, incluindo os dois formatos de resposta `200`.

### `GET /api/estoque-matriz`

Retorna somente o estoque positivo atual da loja `5`, tratada como matriz.

| Campo | Tipo | Descricao |
|---|---|---|
| `codProd` | inteiro | Codigo do produto. |
| `codCor` | inteiro ou nulo | Codigo da cor. |
| `cor` | texto ou nulo | Descricao da cor. |
| `descProd` | texto ou nulo | Descricao do produto. |
| `barras` | texto ou nulo | Codigo de barras. |
| `grupo` | texto ou nulo | Grupo do produto. |
| `subGrupo` | texto ou nulo | Subgrupo do produto. |
| `codNumero` | texto ou nulo | Codigo da numeracao. |
| `numero` | texto ou nulo | Descricao da numeracao. |
| `referencia` | texto ou nulo | Referencia do produto. |
| `fornecedor` | texto ou nulo | Fornecedor do produto. |
| `valorCusto` | decimal | Valor de custo. |
| `valor` | decimal | Valor de venda. |
| `colecao` | texto ou nulo | Colecao do produto. |
| `quant` | inteiro | Quantidade atual positiva na loja 5. |
| `loja` | texto ou nulo | Codigo da loja, sempre `5`. |
| `categoria` | texto ou nulo | Codigo ou valor da categoria do produto. |
| `ultimaDataEntrada` | data/hora ou nulo | Data da entrada mais recente do item na loja. |

### `GET /api/estoque-lojas`

Retorna o estoque atual diferente de zero das lojas `1`, `2`, `3`, `4`, `5`, `7`, `8`, `9`, `10`, `11`, `12`, `13`, `15`, `16`, `17`, `18`, `19` e `20`. Inclui quantidades positivas e negativas. Possui timeout de 60 segundos e suporta cancelamento.

| Campo | Tipo | Descricao |
|---|---|---|
| `codProd` | inteiro | Codigo do produto. |
| `barras` | texto ou nulo | Codigo de barras. |
| `grupo` | texto ou nulo | Grupo do produto. |
| `subGrupo` | texto ou nulo | Subgrupo do produto. |
| `codNumero` | texto ou nulo | Codigo da numeracao. |
| `numero` | texto ou nulo | Descricao da numeracao. |
| `referencia` | texto ou nulo | Referencia do produto. |
| `fornecedor` | texto ou nulo | Fornecedor do produto. |
| `valorCusto` | decimal | Valor de custo. |
| `valor` | decimal | Valor de venda. |
| `colecao` | texto ou nulo | Colecao do produto. |
| `quant` | inteiro | Quantidade atual na loja. |
| `loja` | texto ou nulo | Codigo da loja. |
| `categoria` | texto ou nulo | Codigo ou valor da categoria do produto. |
| `ultimaDataEntrada` | data/hora ou nulo | Data da entrada mais recente do item na loja. |

## Transferencias

### `GET /api/transferencias-automaticas`

Lista transferencias automaticas pendentes: `Automatica = '1'`, `statusimpressao = '1'` e `DataAuto IS NULL`. Aceita paginacao opcional.

| Campo | Tipo | Descricao |
|---|---|---|
| `referencia` | texto | Referencia do produto. |
| `CodSecao` | inteiro ou nulo | Codigo da secao. |
| `DescSecao` | texto | Descricao da secao. |
| `codcor` | inteiro ou nulo | Codigo da cor. |
| `DescCor` | texto | Descricao da cor. |
| `CodNumero` | inteiro ou nulo | Codigo da numeracao. |
| `DescNumero` | texto | Descricao da numeracao. |
| `Quant` | inteiro | Quantidade a transferir. |
| `NotaFiscal` | texto | Numero da nota fiscal. |
| `Loja` | texto | Codigo da loja de destino. |

### `GET /api/transferencias-lojas-pendentes`

Lista os itens de `TransferenciaControle` com `Data` a partir de 01/06/2026 (inclusive) que ainda nao possuem um item correspondente em `Transferencia`. O limite de data e fixo, aplicado por `tc.Data >= '20260601'`, inclusive quando `notaFiscal` e informado. Quando a transferencia e efetivada, o registro de controle pode permanecer na tabela; a existencia do item em `Transferencia` e o criterio para exclui-lo do retorno.

O vinculo compara `NotaFiscal`, `Origem`, `Destino`, `Codprod`, `CodCor`, `CodNumero`, `IdEmpresa` e `IdFilial`. Valores nulos de cor, numeracao, empresa e filial sao considerados iguais entre as tabelas. `Seq`, `Codigo` e `Data` nao participam do vinculo, pois podem mudar na efetivacao. `Etiqueta` e `AtualizadoMatriz` sao retornados para consulta, mas nao determinam a pendencia.

A comparacao de `Destino` exige a mesma loja nos dois registros. A rota nao consulta um status especifico de recebimento ou aceite pela loja de destino; a existencia do item em `Transferencia` e a regra atual da API e, isoladamente, nao comprova esse recebimento.

O filtro e aplicado por item: um produto ja efetivado nao oculta outros produtos pendentes da mesma nota. Nao possui paginacao. Possui timeout de 60 segundos, suporta cancelamento e exige `X-API-Key`.

| Parametro | Tipo | Obrigatorio | Descricao |
|---|---|---|---|
| `notaFiscal` | texto | Nao | Filtra uma nota fiscal exata, mantendo apenas os itens pendentes. Espacos nas extremidades sao removidos; vazio equivale a nao filtrar. |

Exemplos:

```http
GET /api/transferencias-lojas-pendentes
GET /api/transferencias-lojas-pendentes?notaFiscal=14092026110834
GET /api/transferencias-lojas-pendentes?notaFiscal=11092026145241
```

Conforme as planilhas de referencia, o item da nota `14092026110834` (origem `3`, destino `7`) esta pendente. O item da nota `11092026145241` (origem `5`, destino `9`) ja consta em `Transferencia` e nao deve aparecer. Uma nota sem itens pendentes retorna `200 OK` com `[]`.

Retorna uma lista JSON com os 23 campos de `TransferenciaControle`, preservando seus nomes e os tipos retornados pelo SQL Server:

`Codprod`, `CodCor`, `CodFor`, `Referencia`, `Origem`, `Destino`, `Quant`, `Seq`, `CodNumero`, `NotaFiscal`, `Etiqueta`, `Impresso`, `Data`, `Codigo`, `Agrupar`, `Faturado`, `SerieNota`, `LojaNota`, `Obs`, `Usuario`, `IdEmpresa`, `IdFilial`, `AtualizadoMatriz`.

Os registros sao ordenados por `Data` decrescente, seguida de `NotaFiscal`, `Origem`, `Destino` e `Seq`.

## Controle de volumes

### `GET /api/ControleVolumes`

Retorna os registros da tabela `ControleVolumes`. Nao possui paginacao. Possui timeout de 60 segundos e suporta cancelamento.

Consulta executada:

```sql
SELECT Lote, Descricao, quant, total, data, usuario, Loja, Status
FROM ControleVolumes
```

| Campo |
|---|
| `Lote` |
| `Descricao` |
| `quant` |
| `total` |
| `data` |
| `usuario` |
| `Loja` |
| `Status` |

Os tipos JSON seguem os tipos retornados diretamente pelo SQL Server.

## Vendas

### `GET /api/consulta-vendas`

Retorna as vendas da tabela ou view `ConsultaVenda` dentro do periodo informado. Nao possui paginacao. Possui timeout de 60 segundos e suporta cancelamento.

Exemplo:

```http
GET /api/consulta-vendas?dataInicio=2022-01-01&dataFim=2022-01-31
```

| Campo | Descricao |
|---|---|
| `codcli` | Codigo do cliente. |
| `quant` | Quantidade vendida. |
| `Categoria` | Categoria do produto. |
| `pedido` | Numero ou identificador do pedido. |
| `valor` | Valor unitario registrado. |
| `ValorTotal` | Valor liquido total da linha ou venda, ja com desconto aplicado quando informado pela origem. |
| `DescUnitario` | Desconto unitario. |
| `ValorReal` | Valor informado pela origem para a linha; pode representar valor bruto antes de descontos dependendo da venda. |
| `DescontoVenda` | Desconto aplicado na venda. |
| `data` | Data da venda. |
| `Cor` | Cor do produto. |
| `Numero` | Numeracao ou tamanho. |
| `vendedor` | Vendedor responsavel. |
| `subtotal` | Subtotal da venda. |
| `total` | Total da venda. |
| `desconto` | Desconto geral. |
| `Secao` | Secao do produto. |
| `referencia` | Referencia do produto. |
| `Fornecedor` | Fornecedor do produto. |
| `Grupo` | Grupo do produto. |
| `SubGrupo` | Subgrupo do produto. |
| `loja` | Codigo da loja. |
| `ValorCusto` | Valor de custo do produto. |
| `colecao` | Colecao do produto. |
| `DtProduto` | Data relacionada ao cadastro do produto. |
| `Departamento` | Departamento do produto. |

Os tipos JSON seguem os tipos retornados diretamente pelo SQL Server.

A consulta mantem o SQL original, sem os vinculos com `Transferencia` e `ProdutoBarras`. Os campos de atendimento pelo deposito e codigo de barras estao disponiveis somente no endpoint separado abaixo, evitando esse custo extra nas consultas por periodo.

### `GET /api/consulta-vendas-transferencias-automaticas`

Consulta uma unica venda por loja e pedido e retorna o indicador geral e o atendimento de cada item. Nao exige datas e nao altera o comportamento de `/api/consulta-vendas`. Possui timeout de 60 segundos e suporta cancelamento.

Guia para integrar em outro sistema: [INTEGRACAO_TRANSFERENCIAS_AUTOMATICAS.md](INTEGRACAO_TRANSFERENCIAS_AUTOMATICAS.md).

```http
GET /api/consulta-vendas-transferencias-automaticas?loja=03&pedido=8008012-03
X-API-Key: SUA_API_KEY
```

| Parametro | Tipo | Obrigatorio | Descricao |
|---|---|---|---|
| `loja` | inteiro positivo | Sim | Loja da venda. Aceita `3` ou `03`; o retorno formata como `"03"`. |
| `pedido` | texto | Sim | Pedido completo, incluindo o sufixo. Ate 100 caracteres; espacos nas extremidades sao removidos. |

| Campo da resposta | Tipo | Descricao |
|---|---|---|
| `loja` | texto | Loja consultada, com no minimo dois digitos. |
| `pedido` | texto | Pedido consultado. |
| `TemTransferenciaAutomatica` | booleano | `true` quando pelo menos um item tem `TransferenciaAutomatica = 1`. |
| `itens` | array | Todos os itens da venda, inclusive os sem transferencia automatica. |

| Campo de cada item | Tipo | Descricao |
|---|---|---|
| `referencia` | texto ou nulo | Referencia da venda. |
| `Cor` | texto ou nulo | Cor da venda. |
| `Numero` | texto ou nulo | Numeracao ou tamanho da venda. |
| `quant` | decimal ou nulo | Quantidade original do item, sem agregacao. |
| `barras` | texto ou nulo | Codigo unico cadastrado em `ProdutoBarras` para a referencia, cor e tamanho, preservando zeros a esquerda. Nulo se ausente ou ambiguo. |
| `TransferenciaAutomatica` | inteiro | `1` quando encontrado o vinculo automatico com a Loja 5; `0` quando nao encontrado. |
| `LojaOrigemEstoque` | texto ou nulo | `"05"` quando o indicador e `1`; nulo nos demais casos. |

Uma venda existente sem itens automaticos retorna `200`, `TemTransferenciaAutomatica = false` e os itens com indicador `0`. Uma venda nao encontrada para a loja e pedido retorna `404`. Parametros ausentes ou invalidos retornam `400`; ausencia de credenciais SQL retorna `503`; timeout retorna `504`. Nao interpretar erros como ausencia de transferencia.

Verificacao local de sintaxe e funcoes para SQL Server 2005/2008: `dotnet run --project tests/ApiGrupos.SqlCompatibility/ApiGrupos.SqlCompatibility.csproj`. Essa verificacao detecta funcoes nao aprovadas para essas versoes, incluindo `TRY_CONVERT`, mas nao substitui a execucao da consulta no ERP.

O vinculo usa `Transferencia.Automatica = '1'`, `Origem = 5`, `Destino = loja`, `NotaFiscal = pedido`, `referencia`, a descricao de `Cor` e a descricao de `Numeracao`. A comparacao aceita codigos de loja sem zeros a esquerda ou formatados com no minimo dois digitos, por exemplo `3` e `03`, em colunas numericas ou textuais. A consulta usa parametros de texto e nao depende de `TRY_CONVERT`, preservando a compatibilidade com versoes antigas do SQL Server. Nao se aplicam os filtros `statusimpressao = '1'` ou `DataAuto IS NULL`: transferencias ja expedidas continuam participando enquanto seus registros permanecerem em `Transferencia`. A consulta usa existencia para o atendimento e agregacao para o codigo de barras, sem multiplicar linhas ou alterar quantidades e valores da venda.

Essa implementacao usa o historico de transferencias porque o campo persistente do item do pedido ("Sera entregue pelo deposito") ainda nao foi identificado no esquema do ERP. Se o ERP excluir a transferencia, nao e possivel recuperar esse atendimento por essa fonte. `0` significa ausencia do vinculo nessa fonte, e nao comprova que o item saiu do estoque local. Linhas repetidas com a mesma chave recebem o mesmo indicador; a chave disponivel nao distingue atendimento parcial entre essas linhas. O codigo de barras vem do cadastro atual da variante e nao comprova o codigo historico gravado no item vendido.

Casos conferidos pelos resultados de `ConsultaVenda` e `Transferencia` enviados pelo usuario: as chaves dos tres itens coincidem, com origem 5 e `Automatica = '1'`. Os indicadores abaixo sao os resultados esperados da consulta implementada; o JSON da API ainda nao foi conferido nesses resultados.

| Pedido | Produto informado | Situacao informada | `TransferenciaAutomatica` esperado |
|---|---|---|---|
| `8008331-17` | COLCHAO MOLA 174050 PANTANAL SUPER POKET | Pendente de confirmar impressao e de efetivar. | `1` |
| `8014276-11` | CELULAR 169639 POCO C85 | Impressao confirmada, pendente de efetivar. | `1` |
| `8008012-03` | LONDRES 5 PORTAS, MALBEC | Impresso e ja entregue. | `1` |

O script `scripts/conferir-transferencias-vendas.sql` consulta os itens das vendas e os registros de `Transferencia` e `TransferenciaControle` desses pedidos, sem alterar dados. Se o item existir apenas em `TransferenciaControle`, a implementacao atual nao o identifica: e necessario confirmar uma fonte que comprove o atendimento automatico nesse estagio.

O script `scripts/conferir-barras-vendas.sql` mostra o codigo que a selecao atual retornaria, a quantidade de codigos distintos da variante e os cadastros dessas referencias. Tambem consulta `ConsultaVenda.barras` quando essa coluna e visivel no esquema, permitindo comparar com uma eventual fonte direta da venda.

Nos resultados desse script enviados pelo usuario, os tres itens apresentaram `CodigosDistintos = 1` e `SituacaoBarras = CODIGO_UNICO_NO_CADASTRO`:

| Pedido | Referencia | Cor | Numero | `barras` conferido |
|---|---|---|---|---|
| `8008012-03` | `010037LP` | `MALBEC` | `0` | `0519365747` |
| `8008331-17` | `174050` | `0` | `1,58` | `0519719008` |
| `8014276-11` | `169639` | `0` | `UN` | `0519648832` |

Os outros cadastros de cor dessas referencias nao interferiram na selecao. A consulta de metadados nao identificou `barras` em `ConsultaVenda`; os codigos acima foram conferidos no cadastro atual de `ProdutoBarras`.

Exemplo de resposta da nova rota, com os valores conferidos para o pedido `8008012-03`:

```json
{
  "loja": "03",
  "pedido": "8008012-03",
  "TemTransferenciaAutomatica": true,
  "itens": [
    {
      "referencia": "010037LP",
      "Cor": "MALBEC",
      "Numero": "0",
      "barras": "0519365747",
      "quant": 1,
      "TransferenciaAutomatica": 1,
      "LojaOrigemEstoque": "05"
    }
  ]
}
```

### `GET /api/consulta-vendas-agregado`

Retorna vendas agrupadas diretamente no SQL Server a partir de `ConsultaVenda`. Esse endpoint reduz o volume de retorno para uso em analises, curva ABC e recompra. Possui timeout de 60 segundos, suporta cancelamento e aceita `dataInicio` a partir de `2024-01-01`.

Exemplo:

```http
GET /api/consulta-vendas-agregado?dataInicio=2024-01-01&dataFim=2024-01-31
```

| Campo | Tipo | Descricao |
|---|---|---|
| `data_venda` | data | Data da venda, sem horario. |
| `referencia` | texto | Referencia do produto. |
| `numero` | texto | Numeracao ou tamanho. |
| `loja` | texto | Codigo da loja. |
| `grupo` | texto | Grupo do produto. |
| `subgrupo` | texto | Subgrupo do produto. |
| `fornecedor` | texto | Fornecedor do produto. |
| `qtde_venda` | decimal | Soma da quantidade vendida no grupo, preservando o sinal original da origem. |
| `total_venda` | decimal | Soma do valor liquido da linha, preservando descontos e aplicando o sinal de `quant` quando a devolucao vier com valor positivo na origem. |
| `total_custo` | decimal | Soma do campo `ValorCusto` no grupo. |

Agrupamento aplicado: `data`, `referencia`, `Numero`, `loja`, `Grupo`, `SubGrupo` e `Fornecedor`. Registros com soma de quantidade igual a zero sao removidos. A consulta nao recalcula faturamento por preco de tabela. O faturamento usa o valor liquido da linha, primeiro `ValorTotal`, depois `valor` se `ValorTotal` estiver nulo, e por ultimo `ValorReal - DescontoVenda` se os dois primeiros nao existirem. O sinal de `total_venda` acompanha o sinal de `quant` quando a origem informa devolucao com valor positivo.

Validacao operacional:

```http
GET /api/consulta-vendas-agregado?dataInicio=2026-06-10&dataFim=2026-06-15
```

Ao filtrar o resultado por `fornecedor = TRIFIL`, a soma das linhas filtradas deve retornar:

| Metrica | Valor esperado |
|---|---:|
| `SUM(qtde_venda)` | `200` |
| `SUM(total_venda)` | `10795,12` |

Para devolucoes, `quant` deve permanecer negativo e `total_venda` deve sair negativo mesmo quando `ValorReal` vier positivo na origem. Exemplo: uma devolucao `-1 / 109,90` e uma venda `+1 / 109,90` para a mesma combinacao de agrupamento resultam em quantidade liquida `0` e nao devem inflar `total_venda`; pelo `HAVING`, grupos com quantidade liquida zero nao sao retornados.

Exemplo de desconto por venda: no pedido `8021726-08`, as linhas liquidas `210,54`, `105,27` e `184,19` somam `500,00`, enquanto o subtotal bruto `569,75` e o desconto `69,75` nao devem inflar `total_venda`.

Caso isolado usado para conferencia: fornecedor `TRIFIL`, loja `7`, data `2026-06-15`, referencia `C06244`.

| `numero` | `qtde_venda` esperada | `total_venda` esperado |
|---|---:|---:|
| `50` | `1` | `109,90` |
| `52` | `-1` | `-109,90` |

Conferencia adicional: para a referencia `C06244` no periodo `2026-06-10` a `2026-06-15`, o total esperado e `1637,05`.

## Entradas

### `GET /api/consulta-entradas`

Retorna entradas da tabela `centrada` dentro do periodo informado. A consulta relaciona numeracao, fornecedor, produto, subgrupo, grupo e produto por barras. Registros repetidos conforme a chave definida na consulta sao reduzidos ao registro mais recente.

Nao possui paginacao. Possui timeout de 60 segundos e suporta cancelamento.

Exemplo:

```http
GET /api/consulta-entradas?dataInicio=2022-01-01&dataFim=2022-01-31
```

A resposta inclui:

1. Todas as colunas existentes na tabela `centrada`, devido ao uso de `c.*`.
2. As colunas adicionais abaixo.

| Campo adicional | Descricao |
|---|---|
| `Cor` | Cor obtida de `ProdutoBarras`. |
| `Fornecedor` | Nome do fornecedor. |
| `codSubGrupo` | Codigo do subgrupo do produto. |
| `Venda` | Valor do campo `Venda` do produto. |
| `SubGrupo` | Nome do subgrupo. |
| `Grupo` | Nome do grupo. |
| `numero` | Descricao da numeracao. |
| `Colecao` | Colecao do produto. |
| `Categoria` | Categoria do produto. |
| `rn` | Posicao tecnica da deduplicacao; os registros retornados possuem valor `1`. |

Os nomes e tipos das colunas de `centrada` precisam ser obtidos diretamente do esquema do SQL Server. Os tipos JSON seguem os tipos retornados pelo banco.
Se `centrada` possuir uma coluna com exatamente o mesmo nome de uma coluna adicional, o valor da coluna adicional prevalece no JSON.

### `GET /api/consulta-entradas-agregado`

Retorna entradas agrupadas diretamente no SQL Server a partir de `centrada`, usando os mesmos relacionamentos de produto, fornecedor, grupo, subgrupo e numeracao do endpoint `/api/consulta-entradas`. Possui timeout de 60 segundos, suporta cancelamento e aceita `dataInicio` a partir de `2024-01-01`.

Exemplo:

```http
GET /api/consulta-entradas-agregado?dataInicio=2024-01-01&dataFim=2024-01-31
```

| Campo | Tipo | Descricao |
|---|---|---|
| `data_entrada` | data | Data da entrada, sem horario. |
| `referencia` | texto | Referencia do produto. |
| `numero` | texto | Numeracao ou tamanho. |
| `loja` | texto | Codigo da loja. |
| `grupo` | texto | Grupo do produto. |
| `subgrupo` | texto | Subgrupo do produto. |
| `fornecedor` | texto | Nome do fornecedor. |
| `qtde_entrada` | decimal | Soma da quantidade de entrada no grupo, preservando o sinal original da origem. |
| `valor_entrada` | decimal | Soma de `Quant * Unitario`; quando `Unitario` for nulo, usa `Valor`. Preserva o sinal original de `Quant`. |

Antes da agregacao, a consulta aplica a mesma deduplicacao por `ROW_NUMBER()` usada no endpoint detalhado de entradas. Registros com soma de quantidade igual a zero sao removidos.

## Recebimentos

### `GET /api/contas-receber/recebimentos`

Consulta incluida no instalador 1.3.10, de 17/12/2026, com `valorPagoRegistrado`, `dataRecebimento`, juros, desconto disponivel e identificacao do cliente/titulo/parcela. Requer instalar e reiniciar a API no ambiente alvo. O alias `/api/contasreceber/recebimentos` tambem e aceito. X-API-Key obrigatoria; resposta em array. [Contrato, filtros e limites](docs/CONTAS_A_RECEBER.md).

```http
GET /api/contas-receber/recebimentos?codCli=445717&fonte=creceber
GET /api/contas-receber/recebimentos?codCli=445717&fonte=creceberoff
```

`fonte=creceber` retorna os registros atuais dos titulos baixados; `fonte=creceberoff` retorna registros datados dessa tabela, inclusive com titulo ainda aberto ou nao localizado. As fontes nao sao somadas porque a sobreposicao dos valores nao foi confirmada. Nulos e sinais originais sao preservados. Off nao informa desconto nem forma de baixa: retornam null. Nao e um historico imutavel de todos os eventos nem uma apuracao de estornos. As tabelas EXC sao de auditoria, sem comprovar devolucao financeira. Os titulos receberam o campo adicional `seq` para vinculo a `seqTitulo` dos recebimentos.

### `GET /api/recebimentos/crediarista/capitalizacao`

Tambem disponivel em `GET /api/dashboard/capitalizacao`. Retorna a capitalizacao, sem corte de 70 dias: recebimentos por `Baixa` e CHEQUE PRE por `DtPedido`, mesmo sem baixa. Cheques exigem venda pelo par pedido/loja e nao sao somados novamente quando baixados. [Contrato e exemplos completos](docs/CAPITALIZACAO.md).

As 19 formas de pagamento da regra atual sao:

```text
PIX, CHEQUE A VISTA,  DINHEIRO, MAQ STONE 02-06X,
MAQ STONE 07-12X, MAQ STONE 02-06X ELO, MAQ STONE CRED ELO,
MAQ STONE CREDITO, MAQ STONE DEBITO, MAQ STONE DEBITO ELO,
ENTRADA, CARTAO ECOMMERCE, CONVENIOS CARD, MAQ STONE 07-12X ELO,
VALECON, SOROCRED 01-07X, CHEQUE PRÉ, MAQ STONE PIX, RV CARDS
```

Formas CIELO e registros com `Pedido = REC AG.` sao excluidos. Pedidos nulos dos recebimentos sao mantidos; cheques exigem vinculo com venda.

Parametros:

| Parametro | Obrigatorio | Descricao |
|---|---|---|
| `dataInicio` | sim | Primeiro dia de capitalizacao incluido, no formato `YYYY-MM-DD`. |
| `dataFim` | sim | Ultimo dia de capitalizacao incluido, no formato `YYYY-MM-DD`. Maximo de 120 dias. |
| `loja` | nao | Empresa nas duas origens. |
| `lojaRecebimento` | nao | EmpresaRec dos recebimentos; exclui cheques da fonte CReceber. Para o total da loja, usar apenas loja. |
| `codCli` | nao | CodCli nas duas origens. |

Exemplo para janeiro de 2026:

```http
GET /api/recebimentos/crediarista/capitalizacao?dataInicio=2026-01-01&dataFim=2026-01-31
```

Para o indicador de capitalizacao, some `valorCapitalizacao` e use `dataCapitalizacao` no calendario. `vlpago` permanece como alias de compatibilidade nesta rota, inclusive para cheques ainda nao recebidos. A regra ja e aplicada no servidor; nao reaplicar a lista antiga do DAX.

Campos retornados:

| Campo | Descricao |
|---|---|
| `codFormaPagamento` | Codigo da forma de pagamento. |
| `formaPagamento` | Nome da forma de pagamento. |
| `tipo` | Tipo da forma de pagamento. |
| `operador` | Operador do recebimento; nulo nos cheques. |
| `valor` | Valor original do recebimento/titulo. |
| `vlpago` | Alias do valor de capitalizacao nesta rota; nao comprova baixa de cheque. |
| `valorCapitalizacao` | Valor a somar no indicador. |
| `dataCapitalizacao` | Baixa dos recebimentos ou DtPedido dos cheques. |
| `origemCapitalizacao` | recebimento ou cheque-pre. |
| `baixa` | Baixa real, inclusive nula ou fora do periodo. |
| `loja` | Empresa do titulo. |
| `lojaRecebimento` | Empresa onde o recebimento foi registrado; nula nos cheques. |
| `vencimento` | Data de vencimento. |
| `pedido` | Pedido relacionado. |

### `GET /api/recebimentos/crediarista/titulos`

Retorna os titulos de `CReceber` no periodo de vencimento informado, enriquecidos com dados basicos do cliente, cidade e forma de pagamento.

Este endpoint foi pensado para a cobranca de crediaristas/central. Por isso, ele nao retorna titulos com mais de 70 dias de atraso; esses devem ser tratados no fluxo CSC.

Parametros:

| Parametro | Obrigatorio | Descricao |
|---|---|---|
| `dataInicio` | sim | Primeiro vencimento incluido, no formato `YYYY-MM-DD`. |
| `dataFim` | sim | Ultimo vencimento incluido, no formato `YYYY-MM-DD`. |
| `tipoData` | nao | Campo de data usado no filtro. Padrao `vencimento`. Aceita `vencimento`, `baixa`, `dtbaixa`, `pagamento`, `quitacao` ou `pedido`. Para quitacao de carne, use `tipoData=baixa`. |
| `loja` | nao | Filtra por `CReceber.Empresa`. |
| `codCli` | nao | Filtra um cliente especifico por `CReceber.CodCli`. |
| `somenteEmAberto` | nao | Padrao `true`. Quando `true`, aplica `c.Pago IS NULL`. |
| `somentePagos` | nao | Padrao `false`. Quando `true`, aplica `c.Pago IS NOT NULL` e tem prioridade sobre `somenteEmAberto`. |

O periodo maximo permitido e de 120 dias por requisicao.

Exemplo:

```http
GET /api/recebimentos/crediarista/titulos?dataInicio=2026-08-01&dataFim=2026-08-20&somenteEmAberto=true
```

Exemplo para quitacoes/baixas no periodo:

```http
GET /api/recebimentos/crediarista/titulos?dataInicio=2026-07-01&dataFim=2026-07-31&tipoData=baixa&somentePagos=true
```

Exemplo para consultar quitacoes/baixas de um cliente especifico:

```http
GET /api/recebimentos/crediarista/titulos?dataInicio=2026-07-01&dataFim=2026-07-31&tipoData=baixa&somentePagos=true&codCli=2656405
```

Campos principais:

| Campo | Descricao |
|---|---|
| `dtVencimento` | Data de vencimento do titulo. |
| `valor` | Valor da parcela. |
| `codCli` | Codigo do cliente. |
| `nomeCliente` | Nome do cliente. |
| `bairro` | Bairro do cliente. |
| `nomeCidade` | Cidade do cliente. |
| `dtNascimento` | Data de nascimento. |
| `sexo` | Homem, Mulher ou Nao informado. |
| `codGrupo` | Grupo do cliente. |
| `limite` | Limite cadastrado. |
| `renda` | Renda cadastrada. |
| `idade` | Idade cadastrada. |
| `lojaCadastro` | Loja do cadastro do cliente. |
| `fone` | Telefone principal. |
| `foneReferencia1` | Telefone de referencia 1. |
| `foneReferencia2` | Telefone de referencia 2. |
| `pedido` | Pedido vinculado. Retornado como texto, pois alguns pedidos podem ser alfanumericos. |
| `dtPedido` | Data do pedido. |
| `parcela` | Numero da parcela. |
| `nParcelas` | Quantidade total de parcelas. |
| `loja` | Loja/empresa do titulo. |
| `pago` | Status do campo `Pago`, retornado como booleano quando preenchido. |
| `dtBaixa` | Data de baixa. |
| `codFormaPgt` | Codigo da forma de pagamento. |
| `formaPagamento` | Descricao da forma de pagamento. |

O CRM deve calcular localmente informacoes visuais como dias para vencer, dias em atraso, status `a vencer`, `vence hoje`, `em atraso` e faixas de atraso.

### `GET /api/recebimentos/crediarista/clientes-resumo`

Retorna uma linha por cliente no periodo informado, consolidando os titulos retornaveis pela mesma regra do endpoint de titulos.

Aceita os mesmos filtros de data, cliente e pagamento do endpoint de titulos, incluindo `tipoData=baixa`, `somentePagos=true` e `codCli` para campanhas de clientes que quitaram/baixaram carne no periodo.

Exemplo:

```http
GET /api/recebimentos/crediarista/clientes-resumo?dataInicio=2026-08-01&dataFim=2026-08-20&somenteEmAberto=true
```

Exemplo para resumo de quitacoes/baixas no periodo:

```http
GET /api/recebimentos/crediarista/clientes-resumo?dataInicio=2026-07-01&dataFim=2026-07-31&tipoData=baixa&somentePagos=true
```

Exemplo para resumo de quitacoes/baixas de um cliente especifico:

```http
GET /api/recebimentos/crediarista/clientes-resumo?dataInicio=2026-07-01&dataFim=2026-07-31&tipoData=baixa&somentePagos=true&codCli=2656405
```

Campos principais:

| Campo | Descricao |
|---|---|
| `codCli` | Codigo do cliente. |
| `nomeCliente` | Nome do cliente. |
| `qtdeTitulos` | Quantidade de titulos no periodo. |
| `valorTotal` | Soma dos valores dos titulos. |
| `limite` | Limite cadastrado do cliente. |
| `limiteDisponivel` | `limite - valorTotal`. |
| `primeiroVencimento` | Menor vencimento encontrado. |
| `ultimoVencimento` | Maior vencimento encontrado. |
| `ultimaCompra` | Maior `DtPedido` encontrada. |
| `lojas` | Loja principal encontrada no periodo. |

Para campanha de quitacao de carne, o CRM deve buscar os clientes com `tipoData=baixa&somentePagos=true`, depois calcular separadamente se o cliente ainda possui parcelas em aberto antes de aplicar filtros como "sem parcelas em aberto" e limite disponivel.

### `GET /api/contasreceberterceiros/titulos`

Retorna os titulos da tabela `CReceberCob`, que reune registros de cobranca externa e acordos. `Status = 0` classifica cobranca externa (como CSC e outras empresas); `Status = 1` classifica acordo. Essa classificacao e por registro e nao indica pagamento ou quitacao. O valor retornado e o valor original do titulo, sem calculo de juros.

Para reproduzir a tela **Enviados para Cobranca Externa**, combinar `status=0&enviado=true`: exige `DtEnvio IS NOT NULL`. `enviado=false` seleciona DtEnvio nula; omitido preserva o comportamento anterior, sem filtrar envio. Esse filtro foi acrescentado ao codigo em 17/12/2026 e tambem esta em `clientes-resumo` e `/api/dashboard/terceiros`; requer atualizar a API no ambiente alvo. A validacao SQL informada pelo operador, loja 11 e todo o historico, encontrou 1.851 clientes distintos, 22.551 parcelas e R$ 2.131.245,40 com envio registrado, coincidindo com parcelas e valor do ERP. Sem filtrar DtEnvio eram 23.172 parcelas e R$ 2.195.047,44.

Os registros enviados para cobranca externa nao possuem valores pagos nesta fonte. Nao usar `valor`, `recebimento`, `dtRetorno` ou a existencia do titulo para inferir um recebimento efetivo. Sem filtro `status`, a consulta pode retornar tipos diferentes; para distingui-los, consultar `status=0` e `status=1` separadamente ou classificar cada titulo pelo seu status. Para incluir todo o historico do tipo, informar `somenteEmAberto=false`.

Tambem existe o alias:

```http
GET /api/contas-receber-terceiros/titulos
```

Parametros:

| Parametro | Obrigatorio | Descricao |
|---|---|---|
| `dataInicio` | condicional | Primeiro dia incluido no filtro de data. Obrigatorio quando `codCli` nao for informado. |
| `dataFim` | condicional | Ultimo dia incluido no filtro de data. Obrigatorio quando `codCli` nao for informado. |
| `tipoData` | nao | Campo de data usado no filtro. Padrao `vencimento`. Aceita `vencimento`, `envio`, `retorno`, `pedido`, `cadastro`, `dtcadastro`, `cadastro-terceiros`, `data-limite`, `limite`, `devolucao` ou `retirada`. |
| `codCli` | nao | Filtra um cliente especifico. Quando informado, permite consultar sem periodo. |
| `loja` | nao | Filtra por `CReceberCob.Empresa`. |
| `codCobranca` | nao | Filtra por `CReceberCob.CodCobranca`, identificando a cobranca externa/terceiro. |
| `status` | nao | Filtra por `CReceberCob.Status`: `0` = cobranca externa; `1` = acordo. Omitido: nao filtra por tipo. Para enviados da tela do ERP, combinar `status=0&enviado=true`. Nao representa situacao de pagamento. |
| `enviado` | nao | `true`: DtEnvio IS NOT NULL; `false`: DtEnvio IS NULL; omitido: nao filtra envio. Para o recorte da tela de enviados externos, combinar `status=0&enviado=true`. |
| `somenteEmAberto` | nao | Padrao `true`. Quando `true`, aplica `CReceberCob.Recebimento IS NULL`. |

O periodo maximo permitido e de 730 dias por requisicao. Para consultar todas as parcelas de um cliente especifico, use `codCli` sem periodo.

Exemplos:

```http
GET /api/contasreceberterceiros/titulos?codCli=479410&somenteEmAberto=true
```

```http
GET /api/contasreceberterceiros/titulos?dataInicio=2026-06-01&dataFim=2026-06-30&tipoData=vencimento&loja=10&codCobranca=401&somenteEmAberto=true
```

Campos principais:

| Campo | Descricao |
|---|---|
| `codCli` | Codigo do cliente. |
| `nomeCliente` | Nome do cliente, quando encontrado no cadastro. |
| `cpf` | CPF registrado em `CReceberCob`. |
| `fone` | Telefone registrado em `CReceberCob`. |
| `foneCadastro` | Telefone principal do cadastro do cliente. |
| `dtVencimento` | Vencimento da parcela. |
| `valor` | Valor original da parcela, sem juros. |
| `pedido` | Pedido vinculado. Retornado como texto. |
| `parcela` | Numero da parcela. |
| `nParcelas` | Quantidade total de parcelas. |
| `loja` | Loja/empresa do titulo (`CReceberCob.Empresa`). |
| `codCobranca` | Codigo da cobranca externa/terceiro. |
| `dtEnvio` | Data de envio para cobranca externa. |
| `dtRetorno` | Data de retorno, quando houver. |
| `status` | Tipo registrado em `CReceberCob`: `0` = cobranca externa; `1` = acordo. O recorte de enviados do ERP exige tambem DtEnvio preenchida. |
| `recebimento` | Data registrada em `CReceberCob`, quando houver. Isoladamente nao comprova valor efetivamente recebido. |
| `seq` | Sequencial do registro em `CReceberCob`. |
| `cReceber` | Sequencial/vinculo com a origem do titulo. |
| `observacao` | Observacao da origem, por exemplo venda a carne. |

### `GET /api/contasreceberterceiros/clientes-resumo`

Retorna uma linha por cliente e por `codCobranca`, consolidando os titulos de `CReceberCob`. Aceita os mesmos filtros de titulos: usar `status=0` para cobranca externa e `status=1` para acordos. Sem esse filtro, o resumo pode reunir os dois tipos. `valorTotalSemJuros` e soma nominal; `qtdeComRecebimento` e `qtdeComRetorno` contam datas preenchidas, sem apurar ou comprovar valores pagos.

Tambem existe o alias:

```http
GET /api/contas-receber-terceiros/clientes-resumo
```

Aceita os mesmos parametros do endpoint de titulos.

Exemplo:

```http
GET /api/contasreceberterceiros/clientes-resumo?codCli=479410&somenteEmAberto=true
```

Campos principais:

| Campo | Descricao |
|---|---|
| `codCli` | Codigo do cliente. |
| `nomeCliente` | Nome do cliente. |
| `cpf` | CPF encontrado em `CReceberCob`. |
| `fone` | Telefone do cadastro ou telefone encontrado em `CReceberCob`. |
| `codCobranca` | Codigo da cobranca externa/terceiro. |
| `lojaPrincipal` | Menor loja encontrada nos titulos do grupo. |
| `qtdeLojas` | Quantidade de lojas diferentes nos titulos. |
| `qtdeTitulos` | Quantidade de parcelas/titulos. |
| `qtdePedidos` | Quantidade de pedidos diferentes. |
| `valorTotalSemJuros` | Soma de `CReceberCob.Valor`, sem juros. |
| `limite` | Limite cadastrado do cliente. |
| `limiteDisponivel` | `limite - valorTotalSemJuros`, considerando somente os titulos retornados por este endpoint. |
| `primeiroVencimento` | Menor vencimento encontrado. |
| `ultimoVencimento` | Maior vencimento encontrado. |
| `primeiroEnvio` | Menor data de envio para cobranca externa. |
| `ultimoEnvio` | Maior data de envio para cobranca externa. |
| `ultimaCompra` | Maior `DtPedido` encontrada. |
| `qtdeComRecebimento` | Quantidade de titulos com `Recebimento` preenchido. |
| `qtdeComRetorno` | Quantidade de titulos com `DtRetorno` preenchido. |

Para limite disponivel global do CRM, some os abertos de `CReceber` e `CReceberCob` antes de subtrair do limite do cliente.

## Observacoes tecnicas

- `/api/consulta-vendas`, `/api/consulta-entradas`, `/api/estoque-lojas` e `/api/ControleVolumes` carregam todos os registros retornados em memoria antes de responder.
- `/api/consulta-vendas-agregado` e `/api/consulta-entradas-agregado` retornam dados ja agrupados no SQL Server, reduzindo o payload.
- O cancelamento desses endpoints ocorre quando o cliente aborta a requisicao HTTP.
- `/api/estoque-matriz` nao possui timeout explicito de 60 segundos nem cancelamento propagado.
- Os endpoints sem paginacao opcional podem retornar volumes grandes de dados.
- Os endpoints novos de agregacao executam apenas `SELECT`; nao fazem `INSERT`, `UPDATE`, `DELETE`, `ALTER` ou qualquer alteracao no schema.
