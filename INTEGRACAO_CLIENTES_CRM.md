# Atualizacao da integracao de clientes CRM

Pacote 1.3.9, de 14/12/2026. Adiciona consultas de titulos e resumo de CReceber por cliente, independentes do dashboard. Preserva o campo `celular` da versao 1.3.5, os indicadores da versao 1.3.3, a data de cadastro e os resultados historicos da medicao de desempenho.

Para cadastro e indicadores, o endpoint continua sendo `GET https://api.apiaob.com.br/api/clientes/crm`, com header `X-API-Key` e resposta paginada (`page`, `pageSize`, `total`, `totalPages`, `items`). As novas rotas de titulos retornam um array completo, e a de resumo retorna um objeto.

## Migracao de fetchTitulos para a versao 1.3.9

No CRM informado pelo operador, `src/lib/apigrupos.server.ts`, funcao `fetchTitulos`, chama `GET /api/recebimentos/crediarista/titulos`. Recomenda-se migrar historico, pagos e abertos por cliente para `GET /api/contas-receber/titulos`. Para cartoes de totais, usar `GET /api/contas-receber/resumo`, com os mesmos filtros. Esse arquivo TypeScript pertence ao CRM consumidor e nao esta neste repositorio da API.

A rota antiga exclui titulos com mais de **70 dias de atraso em relacao ao dia atual do banco**, mesmo ao filtrar baixa ou pedido. A nova consulta todo o historico preservado de CReceber por cliente e filtra `codCli` no SQL. Nao e necessario buscar todos os clientes pelo dashboard para filtrar localmente. A melhora esperada e na completude e no volume transferido para consultas individuais; nao foi medido ganho de latencia em producao.

**Antes de ativar a migracao, instalar a ApiGrupos 1.3.9 no servidor e reiniciar a API.** Gerar o instalador e fazer push nao atualizam o servidor automaticamente. Confirmar acesso autenticado as rotas no ambiente alvo. Nao usar fallback silencioso para a rota antiga quando a nova falhar, pois isso produziria historico parcial.

| Necessidade | Request novo |
|---|---|
| Historico completo do cliente | `/api/contas-receber/titulos?codCli=445717&situacao=todos` |
| Todas as parcelas pagas | `/api/contas-receber/titulos?codCli=445717&situacao=pagos` |
| Todos os abertos, incluindo antigos | `/api/contas-receber/titulos?codCli=445717&situacao=abertos` |
| Quantidades e valores nominais de pagos e abertos | `/api/contas-receber/resumo?codCli=445717&situacao=todos` |
| Resumo apenas da forma Cartao Ao Barulho | `/api/contas-receber/resumo?codCli=445717&codFormaPgt=907` |

Com `codCli`, omitir ambas as datas para todo o historico; se enviar periodo, nao ha limite de duracao para esse cliente. Sem `codCli`, enviar ambas as datas, com no maximo 120 dias inclusivos. Nao criar uma data inicial artificial para o historico individual. `loja` e `codFormaPgt` sao opcionais; `907` so deve restringir funcionalidades que pedem exclusivamente Cartao Ao Barulho, sem excluir as outras formas do historico geral.

### Traducao dos parametros antigos

| Filtro anterior | Filtro novo |
|---|---|
| `codCli`, `loja` | Manter os mesmos valores. |
| `somentePagos=true` | `situacao=pagos`, com prioridade sobre somenteEmAberto. |
| `somenteEmAberto=true`, sem somentePagos | `situacao=abertos`. |
| Ambos falsos | `situacao=todos`. |
| Ambos omitidos na chamada legada | Preservar a intencao anterior com `situacao=abertos`; a rota antiga tinha somenteEmAberto=true por padrao. Para uma tela de historico completo, definir todos explicitamente. |
| `tipoData=vencimento` ou omitido | `tipoData=vencimento` (padrao). |
| `tipoData=pedido` | `tipoData=pedido`. |
| `tipoData=baixa`, `dtbaixa`, `pagamento` ou `quitacao` | `tipoData=baixa`. |
| `dataInicio`, `dataFim` | Enviar juntas se o usuario escolher um periodo; dataFim e inclusiva. |
| `page`, `pageSize` | Remover das novas rotas; ambas rejeitam paginacao com HTTP 400. |

Nao enviar `somentePagos` nem `somenteEmAberto` nas novas rotas: pertencem ao contrato antigo e nao definem a situacao nova. O novo padrao e `situacao=todos`; trocar apenas a URL mudaria as chamadas que dependiam do padrao de abertos.

### Contrato e dados complementares

A listagem retorna diretamente um array com `codCli`, `pedido`, `parcela`, `nParcelas`, `loja`, `valor`, `dtVencimento`, `dtPedido`, `pago`, `dtBaixa`, `codFormaPgt` e `formaPagamento`, todos permitindo `null`. Nao esperar `items`. Preservar linhas repetidas da origem; pedido/parcela/loja nao sao uma chave unica confirmada.

Nome do cliente, bairro, cidade, nascimento, sexo, grupo, limite, renda, idade, loja de cadastro e telefones nao fazem parte do titulo novo. Quando necessarios, usar o cadastro ja carregado ou `/api/clientes/crm?codCli=445717&incluirHistorico=false`. Em um adaptador de compatibilidade, mapear `codigo` para `codCli`, `nome` para `nomeCliente` e `loja` do cadastro para `lojaCadastro`. A `loja` do titulo e a empresa do titulo. Nao inventar dados cadastrais para preencher campos ausentes.

O resumo retorna `qtdTitulos`, `qtdPagos`, `qtdEmAberto`, `qtdTitulosSemValor`, `valorNominalTotal`, `valorNominalPago`, `valorNominalEmAberto`, `primeiroVencimento`, `ultimoVencimento` e `ultimaBaixa`. Para comparar pagos e abertos, usar `situacao=todos` e os mesmos filtros de cliente, loja, forma e periodo da tela. Se qtdTitulosSemValor > 0, as somas abrangem apenas valores conhecidos: sinalizar total parcial.

Aberto significa `Pago IS NULL`; pago significa `Pago IS NOT NULL`, incluindo `false`, conforme o ERP. Apos validar o contrato, classificar em TypeScript com `titulo.pago !== null`, sem truthiness. `dtBaixa` isoladamente nao define a situacao. Datas de negocio ISO preservam o dia/horario original, sem conversao UTC.

Os valores sao nominais, sem apurar juros, descontos ou pagamentos parciais; nao rotular como valor efetivamente recebido. Limites/saldos globais continuam em `/api/clientes/crm`, que tambem considera CReceberCob. As novas rotas abrangem somente CReceber e nao substituem terceiros, historico comportamental ou indicadores de caixa/capitalizacao do dashboard.

### Cache, erros e verificacao

Manter X-API-Key e requests a ApiGrupos no servidor, inclusive em `apigrupos.server.ts`. Versionar ou invalidar caches antigos. A chave nova deve incluir cliente, situacao, loja, forma, tipoData e datas, distinguindo historico integral de periodo.

Uma listagem vazia e valida. Erros HTTP 400/401/403/404/500/503/504 sao falhas de consulta, nao [] nem resumo zerado. Em sincronizacoes, substituir o conjunto consultado somente apos resposta completa e valida; por periodo, substituir apenas aquela particao. Preservar o dado anterior em caso de erro.

Validar: historico antigo, abertos com mais de 70 dias, periodo maior que 120 dias de um cliente, pagos, Pago=false, nulos, vazio, erros HTTP, traducao de booleanos/aliases, cadastro complementar e cache por cliente/filtros. Com filtros iguais e qtdTitulosSemValor=0, conferir contagens e somas da lista contra o resumo com aritmetica decimal/centavos. Usar fixtures sinteticas para expectativas fixas de testes; uma consulta a um cliente real e uma fotografia que pode mudar com novas compras, baixas e correcoes no ERP.

Contrato completo: [docs/CONTAS_A_RECEBER.md](docs/CONTAS_A_RECEBER.md). Prompt para CRM e outros consumidores: [docs/PROMPT_MIGRACAO_CRM_CRECEBER.md](docs/PROMPT_MIGRACAO_CRM_CRECEBER.md).

## Mudancas para o CRM

1. Ler `items[].dtCadastro` como texto no formato `DD/MM/AAAA`, por exemplo `19/10/2026`. A data e do cadastro do cliente, sem horario, e pode ser `null`. Interpretar dia, mes e ano explicitamente; esse campo nao e uma data ISO.
2. Ler os novos indicadores em `items[].historico`. Os totais atuais de parcelas em aberto, como `qtdEmAbertoTerceiros` e `totalEmAbertoTerceiros`, permanecem no objeto principal do cliente.
3. Usar o novo parametro opcional `incluirHistorico`. O padrao e `true`; com `false`, o objeto `historico` e omitido e os novos calculos nao sao executados.
4. Tratar valores `null` como informacao indisponivel ou insuficiente. O percentual e informado na escala de 0 a 100: `25` representa 25%, nao 0,25.
5. Ler `items[].celular` como texto ou `null`, diretamente de `Clientes.celular`. O campo e retornado com ou sem historico e participa da busca por telefone, por exemplo `?busca=17999990000`.

Consulta de um cliente com historico:

```http
GET https://api.apiaob.com.br/api/clientes/crm?codCli=2021001&incluirHistorico=true&page=1&pageSize=100
X-API-Key: SUA_API_KEY
Accept: application/json
```

Consulta do mesmo cliente sem os novos calculos:

```http
GET https://api.apiaob.com.br/api/clientes/crm?codCli=2021001&incluirHistorico=false
X-API-Key: SUA_API_KEY
Accept: application/json
```

Sem `codCli`, a consulta retorna os clientes conforme os demais filtros. Para sincronizar a base, percorrer as paginas ate `totalPages`. O `pageSize` padrao e 100 e o maximo e 150000.

## Campos de historico

Todos os nomes abaixo sao relativos a `items[].historico`. As quantidades sao numeros inteiros. Medias e percentuais sao numeros JSON, com arredondamento a duas casas decimais; a formatacao visual fica a cargo do CRM.

| Campo | Tipo | Interpretacao |
|---|---|---|
| `qtdEncaminhamentosHistorico` | inteiro | Total de pedidos distintos de acordo ou terceiros por cliente. |
| `qtdAcordosHistorico` | inteiro | Pedidos distintos iniciados por `AC`, pagos ou em aberto. |
| `qtdAcordosEmAberto` | inteiro | Acordos com pelo menos uma parcela em aberto. |
| `qtdAcordosQuitados` | inteiro | Acordos sem parcelas em aberto nas fontes consultadas. |
| `qtdEncaminhamentosTerceirosHistorico` | inteiro | Pedidos distintos que constam em terceiros, pagos ou em aberto. |
| `qtdEncaminhamentosTerceirosEmAberto` | inteiro | Pedidos de terceiros com pelo menos uma parcela sem recebimento. |
| `qtdEncaminhamentosTerceirosQuitados` | inteiro | Pedidos de terceiros com todas as parcelas dessa fonte recebidas. |
| `qtdParcelasPagas12Meses` | inteiro | Quantidade de parcelas pagas dentro da janela dos ultimos 12 meses. |
| `qtdParcelasPagasComAtraso12Meses` | inteiro | Quantidade dessas parcelas paga em dia posterior ao vencimento. |
| `qtdParcelasPagasSemVencimento12Meses` | inteiro | Pagamentos sem vencimento informado, cujo atraso nao pode ser classificado. |
| `mediaDiasAtraso12Meses` | numero ou `null` | Media dos dias de atraso somente entre as parcelas pagas com atraso. |
| `percentualParcelasPagasComAtraso12Meses` | numero ou `null` | `100 * parcelas pagas com atraso / parcelas pagas`. |
| `diaHabitualPagamento` | inteiro de 1 a 31 ou `null` | Dia central da faixa em que o cliente costuma pagar. |
| `concentracaoDiaHabitualPagamento` | numero ou `null` | Percentual ponderado de pagamentos na faixa de dois dias antes/depois do dia estimado. |
| `qtdDatasPagamento12Meses` | inteiro | Quantidade de datas distintas usadas na estimativa do habito. |
| `qtdMesesComPagamento12Meses` | inteiro | Quantidade de meses com pagamento dentro da janela analisada. |

## Regras para exibir e usar os indicadores

Encaminhamentos sao contados por pedido, nao por parcela, considerando todo o historico preservado no banco. Pedidos iniciados por `AC` representam acordos. Acordos antigos ja pagos e acordos ainda em aberto entram nas contagens. Um acordo que tambem esta em terceiros aparece nas duas categorias, mas uma vez no total de encaminhamentos; portanto, nao somar `qtdAcordosHistorico` e `qtdEncaminhamentosTerceirosHistorico` para obter o total.

Os indicadores de pagamento usam a data da baixa no crediario e a data de recebimento em terceiros para selecionar os ultimos 12 meses, incluindo o dia atual do SQL Server. Atraso compara essa data com o vencimento em dias de calendario. Pagamento no mesmo dia do vencimento conta como pontual, independentemente do horario. Conforme a regra do ERP, as parcelas transferidas nao permanecem no crediario e podem ser reunidas sem duplicar parcelas entre as duas fontes.

Por exemplo, 20 parcelas pagas, sendo cinco com atraso e 90 dias de atraso somados, produzem media de 18 dias e percentual de 25%. Sem pagamentos no periodo, media e percentual sao `null`. Com pagamentos conhecidos e nenhum atraso, ambos sao zero. Havendo vencimentos ausentes, o percentual e `null`; a media continua considerando os atrasos conhecidos, quando existirem. A quantidade sem vencimento permite identificar essa situacao no CRM.

O dia habitual considera cada data de pagamento uma vez, equilibra o peso dos meses e da mais peso aos meses recentes. Sao exigidos pelo menos tres meses com pagamentos e concentracao de 60% na faixa de mais ou menos dois dias. Se o padrao estiver disperso, `diaHabitualPagamento` sera `null`. Se houver menos de tres meses, dia e concentracao serao `null`. A concentracao descreve o habito observado, sem comprovar a data de recebimento de salario.

O dia 31 tambem representa pagamentos no ultimo dia de meses mais curtos. Ao montar uma data para contato, usar `min(diaHabitualPagamento, quantidadeDeDiasDoMes)`. A estimativa considera a proximidade entre o fim e o inicio do mes.

Na sincronizacao, a ausencia de `historico` com `incluirHistorico=false` significa que ele nao foi consultado. Nessa situacao, nao substituir um historico previamente armazenado por zeros. Quando o objeto vier incluido, atualizar os valores recebidos, inclusive zeros e `null`, para nao conservar indicadores antigos fora da janela atual. Na interface, valores `null` podem ser exibidos como "Sem dados suficientes", em vez de zero.

## Exemplo de contrato

Exemplo ficticio e parcial de uma resposta, apenas para orientar a integracao. Os valores abaixo nao correspondem ao cliente 2021001.

```json
{
  "page": 1,
  "pageSize": 100,
  "total": 1,
  "totalPages": 1,
  "items": [
    {
      "codigo": 12345,
      "nome": "Cliente de exemplo",
      "dtCadastro": "19/10/2026",
      "celular": "17999990000",
      "qtdEmAbertoTerceiros": 4,
      "totalEmAbertoTerceiros": 800.00,
      "historico": {
        "qtdEncaminhamentosHistorico": 6,
        "qtdAcordosHistorico": 3,
        "qtdAcordosEmAberto": 1,
        "qtdAcordosQuitados": 2,
        "qtdEncaminhamentosTerceirosHistorico": 4,
        "qtdEncaminhamentosTerceirosEmAberto": 1,
        "qtdEncaminhamentosTerceirosQuitados": 3,
        "qtdParcelasPagas12Meses": 20,
        "qtdParcelasPagasComAtraso12Meses": 5,
        "qtdParcelasPagasSemVencimento12Meses": 0,
        "mediaDiasAtraso12Meses": 18.00,
        "percentualParcelasPagasComAtraso12Meses": 25.00,
        "diaHabitualPagamento": 10,
        "concentracaoDiaHabitualPagamento": 80.00,
        "qtdDatasPagamento12Meses": 12,
        "qtdMesesComPagamento12Meses": 8
      }
    }
  ]
}
```

## Desempenho validado

Em 19/10/2026, a consulta completa de 188.274 clientes, em duas paginas, teve mediana HTTP de 103,98 s antes e 98,41 s depois da inclusao do historico. O JSON passou de 129,88 MB para 233,20 MB, e a mediana do script incluindo a leitura do JSON passou de 176,09 s para 213,79 s. A medicao HTTP inclui rede e transferencia, sem isolar o tempo SQL.

O CRM pode solicitar `incluirHistorico=false` quando precisar apenas dos dados basicos e saldos atuais. Para carregar os indicadores comportamentais, solicitar o historico e tratar o maior volume de dados por paginacao.

Contrato completo em [DOCUMENTACAO_API.md](DOCUMENTACAO_API.md). Regras e amostras da medicao em [DESEMPENHO_CLIENTES_CRM.md](DESEMPENHO_CLIENTES_CRM.md). O instalador 1.3.9 inclui esses documentos, o contrato de CReceber e o prompt de migracao.
