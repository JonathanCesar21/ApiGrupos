-- SOMENTE LEITURA: metadados e totais, sem modificar dados/estrutura do ERP.
-- Confirmar tipos, precisao/escala, nulos, chaves e cardinalidade antes de implantar.
SELECT s.name AS esquema, o.name AS objeto, c.name AS coluna, t.name AS tipo,
       c.max_length, c.precision, c.scale, c.is_nullable
FROM sys.objects o
INNER JOIN sys.schemas s ON s.schema_id = o.schema_id
INNER JOIN sys.columns c ON c.object_id = o.object_id
INNER JOIN sys.types t ON t.user_type_id = c.user_type_id
WHERE o.name IN ('CPagar','ItemPrevisao','CentroCusto','GrupoCentroCusto','Fornecedor','FormaPG')
ORDER BY s.name, o.name, c.column_id;

SELECT s.name AS esquema, o.name AS objeto, i.name AS indice,
       i.is_primary_key, i.is_unique, ic.key_ordinal, c.name AS coluna
FROM sys.objects o
INNER JOIN sys.schemas s ON s.schema_id = o.schema_id
INNER JOIN sys.indexes i ON i.object_id = o.object_id
INNER JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE o.name IN ('CPagar','ItemPrevisao','CentroCusto','GrupoCentroCusto','Fornecedor','FormaPG')
  AND ic.key_ordinal > 0
ORDER BY s.name, o.name, i.name, ic.key_ordinal;
-- Em >= 2008 conferir has_filter/filter_definition antes de assumir unicidade global.
SELECT 'CentroCusto.Codigo' AS vinculo, COUNT_BIG(*) AS codigosRepetidos
FROM (SELECT Codigo FROM CentroCusto GROUP BY Codigo HAVING COUNT_BIG(*) > 1) d
UNION ALL SELECT 'GrupoCentroCusto.Codigo', COUNT_BIG(*)
FROM (SELECT Codigo FROM GrupoCentroCusto GROUP BY Codigo HAVING COUNT_BIG(*) > 1) d
UNION ALL SELECT 'Fornecedor.cod_for', COUNT_BIG(*)
FROM (SELECT cod_for FROM Fornecedor GROUP BY cod_for HAVING COUNT_BIG(*) > 1) d
UNION ALL SELECT 'FormaPG.codforma', COUNT_BIG(*)
FROM (SELECT codforma FROM FormaPG GROUP BY codforma HAVING COUNT_BIG(*) > 1) d;

-- Janela e loja comuns para comparar com os SQLs originais e a fotografia Power BI.
DECLARE @Inicio datetime, @FimExclusivo datetime, @Loja int;
SET @Inicio = '20261101';
SET @FimExclusivo = '20261201';
SET @Loja = 1;
SELECT COUNT_BIG(*) AS linhasOrigem
FROM CPagar c WHERE c.Vencimento >= '20170101'
AND EXISTS (SELECT 1 FROM GrupoCentroCusto gcc WHERE c.CodGrupo = gcc.Codigo AND LOWER(gcc.Nome) = 'fornecedores')
AND c.Vencimento >= @Inicio AND c.Vencimento < @FimExclusivo AND c.Empresa = @Loja;
SELECT COUNT_BIG(*) AS linhasComJoin, SUM(c.Valor) AS valor, SUM(c.Vlpago) AS valorPago,
       SUM(c.Valor) - SUM(c.Vlpago) AS residual
FROM CPagar c
INNER JOIN CentroCusto cc ON c.CentroCusto = cc.Codigo
INNER JOIN GrupoCentroCusto gcc ON c.CodGrupo = gcc.Codigo
INNER JOIN Fornecedor f ON c.CodFor = f.cod_for
INNER JOIN FormaPG fpg ON c.FormaPagto = fpg.codforma
WHERE c.Vencimento >= '20170101'
AND LOWER(gcc.Nome) = 'fornecedores'
AND c.Vencimento >= @Inicio AND c.Vencimento < @FimExclusivo AND c.Empresa = @Loja;
SELECT c.Pago, COUNT_BIG(*) AS linhas, SUM(c.Valor) AS valor, SUM(c.Vlpago) AS valorPago
FROM CPagar c WHERE c.Vencimento >= '20170101'
AND EXISTS (SELECT 1 FROM GrupoCentroCusto gcc WHERE c.CodGrupo = gcc.Codigo AND LOWER(gcc.Nome) = 'fornecedores')
AND c.Vencimento >= @Inicio AND c.Vencimento < @FimExclusivo AND c.Empresa = @Loja
GROUP BY c.Pago;
SELECT COUNT_BIG(*) AS linhasOrigem
FROM ItemPrevisao ip WHERE ip.Vencimento >= '20230101'
AND EXISTS (SELECT 1 FROM GrupoCentroCusto gcc WHERE ip.Codgrupo = gcc.Codigo AND LOWER(gcc.Nome) = 'fornecedores')
AND ip.Vencimento >= @Inicio AND ip.Vencimento < @FimExclusivo AND ip.Empresa = @Loja;
SELECT ip.Previsao AS tipoFisico, COUNT_BIG(*) AS linhasComJoin, SUM(ip.Valor) AS valor
FROM ItemPrevisao ip
INNER JOIN GrupoCentroCusto gcc ON ip.Codgrupo = gcc.Codigo
INNER JOIN CentroCusto cc ON ip.CentroCusto = cc.Codigo
WHERE ip.Vencimento >= '20230101'
AND LOWER(gcc.Nome) = 'fornecedores'
AND ip.Vencimento >= @Inicio AND ip.Vencimento < @FimExclusivo AND ip.Empresa = @Loja
GROUP BY ip.Previsao;
