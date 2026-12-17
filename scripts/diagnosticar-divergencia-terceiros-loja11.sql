-- SOMENTE LEITURA. Compara regras candidatas com o resultado informado do ERP.
-- SQL: 23.172 parcelas / 1.899 clientes distintos / R$ 2.195.047,44.
-- ERP: 22.551 parcelas / R$ 2.131.245,40.
-- Nenhuma regra abaixo e presumida como regra da tela: testar as hipoteses.
-- Um unico resultado, incluindo as definicoes das views candidatas.
-- Compativel com SQL Server 2005/2008. Nao muda a API ou o banco.

DECLARE @Loja int;
DECLARE @Status int;
DECLARE @ParcelasERP int;
DECLARE @ValorERP decimal(19,2);
SET @Loja = 11;
SET @Status = 0;
SET @ParcelasERP = 22551;
SET @ValorERP = 2131245.40;

;WITH Base AS
(
    SELECT c.Codcli, c.Valor, c.FormaPagto, c.CodCobranca,
           c.DtEnvio, c.DtRetorno, c.DtRetirada
    FROM dbo.CReceberCob c
    WHERE c.Empresa = @Loja AND c.[Status] = @Status
),
Vinculos AS
(
    SELECT b.*,
           CASE WHEN EXISTS (SELECT 1 FROM dbo.Clientes cli WHERE cli.Codigo = b.Codcli)
                THEN 1 ELSE 0 END AS ComCliente,
           CASE WHEN EXISTS
                (SELECT 1 FROM dbo.Clientes cli INNER JOIN dbo.Cidades cid ON cid.Seq = cli.Cidade
                 WHERE cli.Codigo = b.Codcli)
                THEN 1 ELSE 0 END AS ComClienteCidade,
           CASE WHEN EXISTS (SELECT 1 FROM dbo.FormaPG fp WHERE fp.codforma = b.FormaPagto)
                THEN 1 ELSE 0 END AS ComFormaPG,
           CASE WHEN EXISTS (SELECT 1 FROM dbo.FormaPagto fp WHERE fp.codforma = b.FormaPagto)
                THEN 1 ELSE 0 END AS ComFormaPagto,
           CASE WHEN EXISTS (SELECT 1 FROM dbo.CobrancaTerceiros ct WHERE ct.Codigo = b.CodCobranca)
                THEN 1 ELSE 0 END AS ComCobranca
    FROM Base b
),
Comparacoes AS
(
    SELECT CAST('00_BASE_SEM_OUTRAS_RESTRICOES' AS varchar(200)) AS Caso,
           COUNT(DISTINCT Codcli) AS ClientesDistintos, COUNT(*) AS Parcelas,
           COALESCE(SUM(Valor), 0) AS ValorNominalTotal
    FROM Vinculos
    UNION ALL
    SELECT '01_COM_CADASTRO_CLIENTE', COUNT(DISTINCT Codcli), COUNT(*), COALESCE(SUM(Valor), 0)
    FROM Vinculos WHERE ComCliente = 1
    UNION ALL
    SELECT '02_COM_CLIENTE_E_CIDADE', COUNT(DISTINCT Codcli), COUNT(*), COALESCE(SUM(Valor), 0)
    FROM Vinculos WHERE ComClienteCidade = 1
    UNION ALL
    SELECT '03_COM_CLIENTE_E_FORMA_PG', COUNT(DISTINCT Codcli), COUNT(*), COALESCE(SUM(Valor), 0)
    FROM Vinculos WHERE ComCliente = 1 AND ComFormaPG = 1
    UNION ALL
    SELECT '04_COM_CLIENTE_E_FORMA_PAGTO', COUNT(DISTINCT Codcli), COUNT(*), COALESCE(SUM(Valor), 0)
    FROM Vinculos WHERE ComCliente = 1 AND ComFormaPagto = 1
    UNION ALL
    SELECT '05_COM_CLIENTE_E_COBRANCA', COUNT(DISTINCT Codcli), COUNT(*), COALESCE(SUM(Valor), 0)
    FROM Vinculos WHERE ComCliente = 1 AND ComCobranca = 1
    UNION ALL
    SELECT '06_COM_CLIENTE_CIDADE_FORMA_PG_COBRANCA', COUNT(DISTINCT Codcli), COUNT(*), COALESCE(SUM(Valor), 0)
    FROM Vinculos WHERE ComClienteCidade = 1 AND ComFormaPG = 1 AND ComCobranca = 1
    UNION ALL
    SELECT '07_COM_DATA_ENVIO', COUNT(DISTINCT Codcli), COUNT(*), COALESCE(SUM(Valor), 0)
    FROM Vinculos WHERE DtEnvio IS NOT NULL
    UNION ALL
    SELECT '08_SEM_DATA_RETORNO', COUNT(DISTINCT Codcli), COUNT(*), COALESCE(SUM(Valor), 0)
    FROM Vinculos WHERE DtRetorno IS NULL
    UNION ALL
    SELECT '09_SEM_DATA_RETIRADA', COUNT(DISTINCT Codcli), COUNT(*), COALESCE(SUM(Valor), 0)
    FROM Vinculos WHERE DtRetirada IS NULL
    UNION ALL
    SELECT '10_VIEW_RECEBERCOB', COUNT(DISTINCT codigo), COUNT(*), COALESCE(SUM(valor), 0)
    FROM dbo.ReceberCob WHERE Loja = @Loja AND [status] = @Status
    UNION ALL
    SELECT 'COBRANCA_CODIGO_' + COALESCE(CONVERT(varchar(20), CodCobranca), 'NULL'),
           COUNT(DISTINCT Codcli), COUNT(*), COALESCE(SUM(Valor), 0)
    FROM Vinculos GROUP BY CodCobranca
)
SELECT Caso, ClientesDistintos, Parcelas, ValorNominalTotal,
       Parcelas - @ParcelasERP AS DiferencaParcelas,
       ValorNominalTotal - @ValorERP AS DiferencaValor,
       CASE WHEN Parcelas = @ParcelasERP AND ValorNominalTotal = @ValorERP
            THEN 1 ELSE 0 END AS CoincideComERP,
       CAST(NULL AS nvarchar(max)) AS DefinicaoView
FROM Comparacoes
UNION ALL
SELECT 'DEFINICAO_' + QUOTENAME(s.name) + '.' + QUOTENAME(o.name),
       NULL, NULL, NULL, NULL, NULL, NULL,
       COALESCE(m.definition, N'Definicao indisponivel: verificar permissao VIEW DEFINITION ou criptografia.')
FROM sys.objects o
INNER JOIN sys.schemas s ON s.schema_id = o.schema_id
LEFT JOIN sys.sql_modules m ON m.object_id = o.object_id
WHERE o.type = 'V' AND o.name IN ('ReceberCob', 'ReceberCob2', 'FormaPG')
ORDER BY Caso;
