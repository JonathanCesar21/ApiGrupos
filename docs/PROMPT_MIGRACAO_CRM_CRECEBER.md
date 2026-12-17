# Prompt para migrar CRM e outros consumidores de CReceber

ApiGrupos 1.3.10, 17/12/2026. Copie o texto abaixo no agente que trabalha no CRM ou no outro sistema consumidor. Forneca tambem `INTEGRACAO_CLIENTES_CRM.md`, `docs/CONTAS_A_RECEBER.md` e `docs/ATUALIZACAO_1.3.10.md`, incluidos no instalador. Este prompt nao altera automaticamente outro repositorio.

```text
Atualize este sistema para consumir as consultas independentes de CReceber da ApiGrupos 1.3.10. Implemente a migracao e execute os testes do projeto.

No CRM, a funcao fetchTitulos em src/lib/apigrupos.server.ts hoje chama GET /api/recebimentos/crediarista/titulos. Em outros sistemas, localize o adaptador equivalente. Leia INTEGRACAO_CLIENTES_CRM.md e docs/CONTAS_A_RECEBER.md. Identifique chamadores, tipos, caches, sincronizacoes e telas afetados antes de mudar o contrato.

Mantenha a URL base e X-API-Key ja configuradas no servidor. A ApiGrupos 1.3.10 precisa estar instalada e reiniciada no ambiente alvo antes da ativacao. Confirme acesso autenticado as novas rotas. Se indisponiveis, deixe a ativacao pendente e informe a dependencia; nao use fallback silencioso para a rota antiga, que exclui titulos com mais de 70 dias de atraso.

Novas consultas GET:
- /api/contas-receber/titulos?codCli=445717&situacao=todos
- /api/contas-receber/titulos?codCli=445717&situacao=pagos
- /api/contas-receber/titulos?codCli=445717&situacao=abertos
- /api/contas-receber/resumo?codCli=445717&situacao=todos
- /api/contas-receber/resumo?codCli=445717&codFormaPgt=907

445717 e exemplo: usar o cliente selecionado. Filtrar codCli na request, sem buscar todos os clientes pelo dashboard para filtrar localmente. Com codCli, omitir dataInicio/dataFim para todo o historico; um periodo informado pode ter qualquer duracao. Sem codCli, ambas as datas sao obrigatorias, com ate 120 dias inclusivos. Nao adicionar data inicial artificial, corte de 70 dias ou limite global de 120 dias ao historico individual. Filtros opcionais: loja, codFormaPgt e tipoData=vencimento/pedido/baixa. dataFim inclui o dia inteiro.

Preserve a intencao dos chamadores legados:
- somentePagos=true vira situacao=pagos, com prioridade sobre somenteEmAberto.
- somenteEmAberto=true, sem somentePagos, vira situacao=abertos.
- Ambos falsos viram situacao=todos.
- Ambos omitidos antes significavam abertos; traduza explicitamente, exceto quando a funcionalidade pedir historico completo, onde deve ser todos.
- tipoData=dtbaixa/pagamento/quitacao vira baixa; pedido e vencimento permanecem.
- Remova somentePagos, somenteEmAberto, page e pageSize das novas requests. O novo padrao e todos; paginacao retorna 400.
- Use codFormaPgt=907 apenas para funcionalidades exclusivas de Cartao Ao Barulho, sem excluir outras formas do historico geral.

A listagem retorna array direto, sem items, com campos nullable:
codCli, pedido, parcela, nParcelas, loja, valor, dtVencimento, dtPedido, pago, dtBaixa, codFormaPgt, formaPagamento. O codigo atualizado em 17/12/2026 acrescenta seq (CReceber.Seq), cuja chave primaria foi confirmada no esquema.
Atualize os tipos e os chamadores; nao troque apenas a URL. Preserve linhas repetidas: pedido/parcela/loja nao sao chave unica confirmada.

Dados cadastrais embutidos na rota antiga nao vem no titulo novo. Reutilize o cadastro carregado ou consulte /api/clientes/crm?codCli=<codigo>&incluirHistorico=false, que continua paginado. Em um adaptador, codigo -> codCli, nome -> nomeCliente e loja do cadastro -> lojaCadastro. Loja do titulo continua sendo a empresa do titulo. Nao invente dados ausentes.

Para cartoes de totais, crie fetchResumoTitulos ou equivalente e use o resumo no servidor. Retorno em objeto:
qtdTitulos, qtdPagos, qtdEmAberto, qtdTitulosSemValor, valorNominalTotal, valorNominalPago, valorNominalEmAberto, primeiroVencimento, ultimoVencimento, ultimaBaixa.
Use situacao=todos para comparar pagos e abertos, com os demais filtros iguais aos da tela. qtdTitulosSemValor > 0 indica soma apenas dos valores conhecidos: sinalize total parcial. Sem resultados, contagens e somas sao zero, datas sao null.

Aberto e Pago IS NULL. Pago e Pago IS NOT NULL, inclusive false, conforme o ERP. Apos validar o payload, classifique com pago !== null, sem truthiness. Baixa isolada nao define a situacao. Preserve datas de negocio ISO sem deslocar dia/horario para UTC. Valores sao nominais, sem apurar juros/descontos/pagamentos parciais: nao rotule como valor efetivamente recebido.

Mantenha cadastro, limites globais, historico comportamental de 12 meses e terceiros nas fontes proprias. O resumo cobre so CReceber e nao substitui saldos que incluem CReceberCob. Preserve as consultas analiticas do dashboard e de capitalizacao, com seus universos e regras. Nao substitua endpoints globalmente por texto.

Correcao de negocio confirmada em 17/12/2026: em CReceberCob, status=0 classifica cobranca externa; status=1 classifica acordo. Status classifica o tipo do registro, nao pagamento ou quitacao. As rotas /api/contas-receber-terceiros/titulos e /clientes-resumo ja aceitam status; use consultas separadas por tipo. Para todo o historico do cliente, combine codCli, status e somenteEmAberto=false. Sem status, os tipos podem se misturar, inclusive no resumo.

A conferencia com a tela do ERP esclareceu uma condicao adicional: o recorte Enviados para Cobranca Externa usa Status=0 e DtEnvio IS NOT NULL. A API atualizada aceita enviado=true para esse recorte e enviado=false para DtEnvio nula; omitido continua sem filtrar envio. O parametro esta nas duas rotas de terceiros e em /api/dashboard/terceiros. Para mostrar envios externos registrados, combine status=0&enviado=true; mantenha somenteEmAberto conforme a intencao da tela e respeite os filtros de cliente/periodo obrigatorios de cada endpoint. Inclua enviado na chave de cache. Os agregados legados do CRM nao aplicam essa restricao. Nao presuma que o filtro novo ja esta publicado. A validacao informada da loja 11, sem periodo, foi 1.851 clientes distintos, 22.551 parcelas e R$ 2.131.245,40 nesse recorte. Sem exigir DtEnvio, eram 23.172 parcelas e R$ 2.195.047,44. Esses numeros sao uma conferencia pontual, nao dados fixos para testes. Nao conte as linhas do resumo como clientes distintos, pois o resumo agrupa por cliente/cobranca.

Envios para cobranca externa nao possuem valores pagos nessa fonte. valor e valorTotalSemJuros sao nominais. Recebimento, DtRetorno, qtdeComRecebimento, qtdeComRetorno e existencia do titulo nao comprovam valor recebido. Nao transforme ausencia do dado em zero nem copie o nominal para um campo de valor pago. Acordo tambem nao significa pagamento efetuado. A chave de cache deve incluir status e somenteEmAberto.

Os agregados legados qtdEmAbertoTerceiros/totalEmAbertoTerceiros e os filtros comTerceiros/semTerceiros abrangem CReceberCob sem separar status. O historico legado classifica acordos pelo prefixo AC e trata registros de CReceberCob como terceiros; nao use esses agregados como prova da classificacao por status nem de recebimento efetivo. Para distinguir os tipos, use os titulos com status explicito.

O campo profissao foi adicionado ao codigo da API em /api/clientes, /api/clientes/{codigo} e /api/clientes/crm (com ou sem historico), como texto ou null, por Clientes.Profissao -> Profissao.Codigo. A API usa Clientes diretamente, pois CCliente tambem inclui empresas e pode repetir codigos; descricoes de profissao sao agregadas por codigo para nao duplicar clientes. Essa inclusao esta no instalador 1.3.10 e requer atualizar o ambiente da API. Confirme sua disponibilidade antes de ativar no consumidor.

O codigo atualizado tambem disponibiliza GET /api/contas-receber/recebimentos?codCli=<codigo>&fonte=creceber e a fonte alternativa fonte=creceberoff. Leia o contrato em docs/CONTAS_A_RECEBER.md. Cada consulta retorna um array de uma unica fonte, com valorPagoRegistrado, dataRecebimento, juros, desconto disponivel e seqTitulo (que corresponde ao seq de /titulos). CReceber e o registro atual do titulo baixado; Off preserva os registros datados, inclusive sem titulo localizado. Desconto e forma da baixa de Off sao null. Os valores sao os originais, sem recalculo ou alteracao de sinal. Sem confirmar a sobreposicao entre CReceber.vlpago e CReceberOff, nao some as fontes como recebimento consolidado. Identifique registros atuais por fonte + seqRegistro e atualize-os nas sincronizacoes; nao acrescente o mesmo valor a cada leitura. A chave de cache deve incluir fonte, cliente/titulo, lojas e periodo. Datas filtram Baixa; page/pageSize, situacao, tipoData e status nao sao aceitos nessa rota. Nao classifique negativos automaticamente como estornos nem subtraia tabelas EXC: elas guardam auditoria de alteracoes/exclusoes. O historico financeiro completo de parciais e estornos ainda nao esta comprovado. Essa rota esta no instalador 1.3.10 e requer instalar e reiniciar a API no ambiente alvo; nao esta disponivel na versao 1.3.9.

Guarde a X-API-Key no servidor. Invalide ou versione caches antigos, incluindo cliente, situacao, loja, forma, tipoData e periodo na chave nova. Distinga historico integral de periodo. Nao transforme erros HTTP em [] ou resumo zerado. Atualize uma particao/cache sincronizado so apos resposta completa e valida; preserve o dado anterior em caso de erro.

Teste traducao de parametros antigos, historico anterior a 70 dias e maior que 120 dias para um cliente, pagos/abertos/todos, Pago=false, nulos, vazio, erros HTTP, cache por cliente/filtros, cadastro complementar e ausencia de duplicacao/truncamento. Com filtros iguais e qtdTitulosSemValor=0, confira contagens e somas da listagem contra o resumo usando decimal/centavos. Nao fixe dados de cliente real como expectativa permanente de teste.

Ao concluir, liste arquivos, telas e sincronizacoes migradas, testes executados e dependencias de instalacao. Informe se o ambiente ainda precisa receber a ApiGrupos 1.3.10. Nao declare a migracao ativa em producao apenas porque alterou o codigo.
```
