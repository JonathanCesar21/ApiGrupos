# RH — cadastro e indicadores

Implementacao de 23/12/2026, instalador 1.3.16, baseada nas consultas SQL, medidas DAX e relacionamentos de `RH.pbix`, com inclusao de `Clientes.CPF` conforme a origem informada no ERP. Consulta o SQL Server diretamente; o arquivo Power BI nao e uma dependencia de execucao. As seis rotas exigem `X-API-Key`.

| GET | Retorno | Filtros |
|---|---|---|
| `/api/rh/funcionarios` | Array de cadastros, ordenado por nome/codigo | codigo, loja, codCargo, nome, situacao, dataReferencia |
| `/api/rh/cargos` | Array de cargos, ordenado por descricao/codigo | Nenhum |
| `/api/rh/lojas` | Array de lojas, ordenado por codigo | Nenhum |
| `/api/rh/aniversariantes` | Array com codigo, nome, dia, mes, idade, loja, cargo e whatsapp, ordenado por dia/nome/codigo | codigo, loja, codCargo, nome, situacao, mes, dataReferencia |
| `/api/rh/movimentacoes` | Array de eventos com tipo, data, codigo, nome, loja e cargo | codigo, loja, codCargo, nome, dataInicio, dataFim, tipo |
| `/api/rh/resumo` | Objeto com quadro cadastral, distribuicoes, movimentacoes e salarios cadastrados | codigo, loja, codCargo, nome, dataInicio, dataFim, dataReferencia |

Pagamentos nao fazem parte deste modulo: nao existe `/api/rh/pagamentos` e nenhuma consulta de RH acessa `CPagar`.

## Origens e relacionamentos

Todas as consultas de funcionarios exigem `Fornecedor.Ckfuncionario = 1` no SQL. Esse criterio tambem e obrigatorio para movimentacoes e resumo. Nao se trata de `Ckfuncionario IS NOT NULL`, que incluiria valores false.

| Informacao | Origem |
|---|---|
| Codigo/nome | `Fornecedor.cod_for`, `Fornecedor.nome_for` |
| Situacao | `Fornecedor.Inativo`; `ativo` e seu inverso, preservando NULL |
| Codigo do cliente | `Fornecedor.codcli` |
| CPF | `Clientes.CPF`, pelo vinculo `Fornecedor.codcli = Clientes.Codigo` |
| Cargo | `Fornecedor.Cargo = PremioFuncionario.Codigo`; descricao de `PremioFuncionario.Descricao` |
| Loja | `Fornecedor.Loja = Empresas.Codigo`; nome de `Empresas.Fantasia`, ou `Empresa` se Fantasia for NULL |
| Salario cadastrado | `Fornecedor.Salario`, convertido para decimal no JSON |
| Admissao/demissao | `Fornecedor.DtAdmissao`, `Fornecedor.DtDemissao` |
| Nascimento, sexo, WhatsApp | `Fornecedor.codcli = Clientes.Codigo`; `Clientes.DtNascimento`, `Sexo`, `Fwhats` |

Os relacionamentos usam `LEFT JOIN`: um funcionario sem cliente, cargo ou loja existente continua no resultado. Codigos de loja numericos armazenados como texto sao normalizados sem conversao insegura de textos livres, incluindo `5`, `05` e espacos externos. Codigo de loja vazio, nao numerico ou com mais de dez caracteres numericos resulta em `loja: null`. Um codigo numerico sem cadastro em Empresas permanece com `codigo` preenchido e `nome: null`. A mesma regra de preservar codigo sem descricao se aplica ao cargo.

Os cadastros de cargos e lojas retornam todos os registros dessas tabelas, inclusive os que nao possuem funcionarios vinculados.

## Filtros

- `codigo`, `loja`, `codCargo`: inteiros nao negativos, comparacao exata, combinados por AND.
- `nome`: trecho literal com 1 a 200 caracteres. Remove espacos externos e rejeita texto em branco. `%`, `_`, `[` e `~` nao ampliam a busca como curingas. A comparacao de maiusculas/acentos segue a collation do banco.
- `situacao`: `todos`, `ativos` ou `inativos`, sem distinguir maiusculas. Padrao `todos` em funcionarios e `ativos` em aniversariantes. `todos` inclui Inativo NULL; esses registros nao sao classificados como ativos nem inativos.
- `dataReferencia`: `YYYY-MM-DD`, por padrao a data atual em `America/Sao_Paulo`. Serve para calcular idade e definir o mes padrao dos aniversariantes; nao reconstrui uma fotografia historica do quadro.
- `mes`: inteiro de 1 a 12; por padrao o mes da dataReferencia.
- `dataInicio`, `dataFim`: `YYYY-MM-DD`, informadas juntas e inclusivas, entre 1753-01-01 e 9999-12-30, sem limite de duracao. Obrigatorias em movimentacoes; opcionais no resumo.
- `tipo`: `todos`, `admissao` ou `desligamento`, sem distinguir maiusculas. Padrao `todos`.

Todas as listas retornam arrays completos e `[]` quando nao existem registros. `page` ou `pageSize` retornam 400, inclusive nos cadastros de cargos/lojas e no resumo.

## Cadastro de funcionario

Exemplo ficticio do contrato:

```json
{
  "codigo": 42,
  "nome": "FUNCIONARIO EXEMPLO",
  "codCliente": 100,
  "cpf": "001.234.567-89",
  "ativo": true,
  "loja": { "codigo": 5, "nome": "CENTRO ADMINISTRATIVO" },
  "cargo": { "codigo": 4305, "descricao": "TI" },
  "salario": 3500.00,
  "dataAdmissao": "2020-12-11",
  "dataDemissao": null,
  "dataNascimento": "2001-04-09",
  "idade": 25,
  "sexo": "masculino",
  "whatsapp": null
}
```

Datas retornam apenas `YYYY-MM-DD`, sem horario ou conversao de fuso, como as transformacoes do Power Query. Idade usa anos completos na referencia; nao reutiliza a idade armazenada no PBIX. Nascimento ausente ou posterior a referencia resulta em idade NULL. Para nascimento em 29/02, o aniversario para calculo de idade e 28/02 nos anos nao bissextos. A listagem de aniversariantes continua no mes 2 e exibe dia 29.

`Sexo = false` corresponde a `masculino`; `true`, a `feminino`; NULL permanece NULL. WhatsApp permanece como cadastrado, sem acrescentar pais, remover zeros ou presumir numero valido. Salario ausente continua NULL e difere de salario zero.

O campo `cpf` e texto, preservando zeros a esquerda e a formatacao original. Sem cliente vinculado ou com `Clientes.CPF` NULL, retorna `cpf: null`, mantendo o funcionario na listagem. O CPF foi acrescentado na versao 1.3.16; nao estava na consulta original do RH.pbix. O exemplo acima e ficticio e nao valida digitos verificadores.

`GET /api/rh/lojas` retorna `codigo`, `empresa`, `cidade`, `fantasia`, `cep`. `GET /api/rh/cargos` retorna `codigo`, `descricao`.

## Movimentacoes

Uma linha de Fornecedor pode produzir um evento de admissao e um de desligamento no mesmo periodo. Cada evento informa `tipo`, `data`, `codigo`, `nome`, `loja` e `cargo`. Funcionarios ativos e inativos participam; nao ha filtro automatico de situacao. O SQL inclui o ultimo dia inteiro usando limite exclusivo no dia seguinte; a projecao publica remove o horario.

Loja e cargo sao os cadastrais atuais. Esta origem nao fornece historico de transferencias nem multiplos contratos/admissoes da mesma pessoa. A resposta representa as datas atualmente gravadas em Fornecedor.

## Resumo

| Campo | Regra |
|---|---|
| dataReferencia | Referencia usada para as idades |
| periodo | Objeto dataInicio/dataFim ou NULL quando omitido |
| total | Todos os funcionarios no recorte de codigo/loja/cargo/nome |
| ativos / inativos | Contagem por Inativo false / true |
| situacaoNaoInformada | Contagem de Inativo NULL |
| admitidos / desligados | Datas dentro do periodo; NULL se periodo omitido, zero se informado e sem eventos |
| ativosComSalario | Ativos com salario nao nulo, incluindo zero |
| salarioTotalAtivos | Soma dos salarios cadastrados conhecidos dos ativos; NULL quando nenhum informado |
| salarioMedioAtivos | Media desses mesmos salarios, duas casas decimais; NULL quando nenhum informado |
| porLoja / porCargo | Arrays com codigo, descricao, total, ativos, inativos, situacaoNaoInformada; incluem registros sem dimensao |
| porSexo | Arrays descricao/quantidade, somente ativos: masculino, feminino, nao-informado |
| porFaixaEtaria | Arrays descricao/quantidade, somente ativos: <18, 18-25, 26-35, 36-45, 46-55, 56+, nao-informada |

O periodo afeta apenas admitidos/desligados. Ativos/inativos refletem a situacao cadastral atual, inclusive quando dataReferencia esta no passado. Os indicadores salariais usam o salario atual do cadastro, sem pagamentos, proventos, encargos ou folha realizada.

## Exemplos

```http
GET /api/rh/funcionarios?loja=5&situacao=ativos
GET /api/rh/funcionarios?codigo=42&dataReferencia=2026-12-23
GET /api/rh/funcionarios?nome=TEIXEIRA
GET /api/rh/cargos
GET /api/rh/lojas
GET /api/rh/aniversariantes?mes=4&loja=5
GET /api/rh/movimentacoes?dataInicio=2026-01-01&dataFim=2026-12-31&tipo=admissao
GET /api/rh/resumo?loja=5&dataInicio=2026-12-01&dataFim=2026-12-31
```

## Erros e validacao

400 para filtros invalidos, periodo parcial/invertido, datas fora do intervalo ou paginacao. 401 para chave ausente/invalida. 503 se o banco ou a API key nao estiver configurado. 504 para timeout SQL de 60 segundos. 500 para falha da origem, sem devolver SQL, credenciais ou dados pessoais na mensagem. Cancelamento da requisicao e propagado ao SQL.

Validacao local aprovada: 853 verificacoes da API, incluindo contratos JSON, CPF como texto e NULL, preservacao de zeros/formatacao e decimais, idades e aniversarios bissextos, limites de faixas etarias, movimentacoes inclusivas, quadro/resumo, autenticacao/validacao HTTP isolada, Swagger e parsers SQL Server 2005/2008. O OpenAPI inclui as seis rotas e dez schemas de RH; RhFuncionario recebe o campo adicional cpf. Executar:

```powershell
dotnet build ApiGrupos.csproj -c Release
dotnet run --project tests/ApiGrupos.Dashboard/ApiGrupos.Dashboard.csproj -c Release -- --export-openapi
```

Conexao SQL de testes nao configurada: tipos fisicos, cardinalidade dos JOINs, sucesso HTTP 200 com dados reais e reconciliacao com o ERP ainda dependem de homologacao. O instalador 1.3.16 inclui a API, o painel, este contrato e o OpenAPI atualizados. Aplicar o instalador e reiniciar a API no servidor para disponibilizar as rotas e o campo CPF.
