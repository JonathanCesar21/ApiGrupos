-- SOMENTE LEITURA. Conferencia de clientes, parcelas e valor nominal.
-- Loja e a Empresa do titulo em CReceberCob.
-- Status 0 = cobranca externa; status 1 = acordo.
-- Recorte Enviados da tela do ERP: status 0 e DtEnvio preenchida.
-- Nao interpreta o status nem Recebimento como comprovante de valor pago.
-- Retorna um unico resultado. Compativel com SQL Server 2005/2008.

DECLARE @Loja int;
DECLARE @Status int;
DECLARE @DataInicio datetime;
DECLARE @DataFimExclusivo datetime;
SET @Loja = 11;
SET @Status = 0;

-- NULL nas duas datas consulta todo o historico, inclusive vencimento nulo.
-- Para um periodo, informar ambas; o fim abaixo e EXCLUSIVO.
-- Exemplo: de 01/12/2026 a 17/12/2026 inclui o dia 17 inteiro.
SET @DataInicio = NULL;             -- Exemplo: '20261201'
SET @DataFimExclusivo = NULL;       -- Exemplo: '20261218'

;WITH Base AS
(
    SELECT c.Codcli, c.Valor, c.Recebimento, c.DtEnvio
    FROM dbo.CReceberCob c
    WHERE c.Empresa = @Loja
      AND c.[Status] = @Status
      AND (@DataInicio IS NULL OR c.Vencimento >= @DataInicio)
      AND (@DataFimExclusivo IS NULL OR c.Vencimento < @DataFimExclusivo)
)
SELECT @Loja AS LojaTitulo, @Status AS StatusCobranca,
       'TODOS' AS Recorte,
       COUNT(DISTINCT Codcli) AS ClientesDistintos,
       COUNT(*) AS Parcelas,
       COALESCE(SUM(Valor), 0) AS ValorNominalTotal,
       COUNT(CASE WHEN Valor IS NULL THEN 1 END) AS ParcelasSemValor,
       COUNT(CASE WHEN Codcli IS NULL THEN 1 END) AS ParcelasSemCodigoCliente
FROM Base
UNION ALL
SELECT @Loja, @Status,
       'RECEBIMENTO_NULO',
       COUNT(DISTINCT Codcli),
       COUNT(*),
       COALESCE(SUM(Valor), 0),
       COUNT(CASE WHEN Valor IS NULL THEN 1 END),
       COUNT(CASE WHEN Codcli IS NULL THEN 1 END)
FROM Base
WHERE Recebimento IS NULL
UNION ALL
SELECT @Loja, @Status,
       'COM_DATA_ENVIO',
       COUNT(DISTINCT Codcli),
       COUNT(*),
       COALESCE(SUM(Valor), 0),
       COUNT(CASE WHEN Valor IS NULL THEN 1 END),
       COUNT(CASE WHEN Codcli IS NULL THEN 1 END)
FROM Base
WHERE DtEnvio IS NOT NULL
UNION ALL
SELECT @Loja, @Status,
       'SEM_DATA_ENVIO',
       COUNT(DISTINCT Codcli),
       COUNT(*),
       COALESCE(SUM(Valor), 0),
       COUNT(CASE WHEN Valor IS NULL THEN 1 END),
       COUNT(CASE WHEN Codcli IS NULL THEN 1 END)
FROM Base
WHERE DtEnvio IS NULL;

-- Para validar acordos separadamente, executar novamente com @Status = 1.
-- A API atual exige codCli ou um periodo de ate 730 dias nessas rotas.
-- Sem codCli, nao omitir as datas na requisicao HTTP, mesmo ao filtrar loja.
-- Exemplo equivalente por vencimento para o periodo acima:
-- /api/contas-receber-terceiros/clientes-resumo?loja=11&status=0&tipoData=vencimento&dataInicio=2026-12-01&dataFim=2026-12-17&somenteEmAberto=false
-- Usar somenteEmAberto=true para comparar o recorte RECEBIMENTO_NULO.
-- Na API atualizada, enviado=true reproduz COM_DATA_ENVIO; enviado=false,
-- SEM_DATA_ENVIO. Manter somenteEmAberto=false para estes dois recortes.
-- No JSON: contar codCli distintos; somar qtdeTitulos e valorTotalSemJuros.
-- Nao contar linhas do resumo como clientes: ele agrupa por cliente/cobranca.
-- Guardar os mesmos filtros de periodo, status e loja ao comparar com o ERP.
