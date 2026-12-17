-- SOMENTE LEITURA: retorna metadados, sem dados de clientes ou pagamentos.
-- Execute no banco do ERP para identificar a origem dos movimentos recebidos.
-- Compativel com SQL Server 2005/2008.

SELECT s.name AS schemaNome, o.name AS objeto, o.type_desc,
       c.column_id, c.name AS coluna, t.name AS tipo,
       c.max_length, c.precision, c.scale, c.is_nullable
FROM sys.objects o
INNER JOIN sys.schemas s ON s.schema_id = o.schema_id
INNER JOIN sys.columns c ON c.object_id = o.object_id
INNER JOIN sys.types t ON t.user_type_id = c.user_type_id
WHERE o.type IN ('U', 'V')
  AND (o.name LIKE '%Receb%' OR o.name LIKE '%Cobr%'
       OR o.name LIKE '%Estorn%' OR o.name LIKE '%Baixa%'
       OR o.name LIKE '%Pagamen%' OR o.name LIKE '%Moviment%'
       OR o.name IN ('CCliente', 'Clientes', 'Profissao'))
ORDER BY s.name, o.name, c.column_id;

SELECT fk.name AS vinculo,
       OBJECT_SCHEMA_NAME(fkc.parent_object_id) AS schemaOrigem,
       OBJECT_NAME(fkc.parent_object_id) AS tabelaOrigem,
       origem.name AS colunaOrigem,
       OBJECT_SCHEMA_NAME(fkc.referenced_object_id) AS schemaDestino,
       OBJECT_NAME(fkc.referenced_object_id) AS tabelaDestino,
       destino.name AS colunaDestino
FROM sys.foreign_key_columns fkc
INNER JOIN sys.foreign_keys fk ON fk.object_id = fkc.constraint_object_id
INNER JOIN sys.columns origem
    ON origem.object_id = fkc.parent_object_id AND origem.column_id = fkc.parent_column_id
INNER JOIN sys.columns destino
    ON destino.object_id = fkc.referenced_object_id AND destino.column_id = fkc.referenced_column_id
WHERE OBJECT_NAME(fkc.parent_object_id) LIKE '%Receb%'
   OR OBJECT_NAME(fkc.referenced_object_id) LIKE '%Receb%'
   OR OBJECT_NAME(fkc.parent_object_id) LIKE '%Cobr%'
   OR OBJECT_NAME(fkc.referenced_object_id) LIKE '%Cobr%'
ORDER BY tabelaOrigem, vinculo, fkc.constraint_column_id;

-- Se ContaReceber for uma view, sua definicao mostra as tabelas de origem.
SELECT s.name AS schemaNome, o.name AS objeto, m.definition AS definicao
FROM sys.objects o
INNER JOIN sys.schemas s ON s.schema_id = o.schema_id
INNER JOIN sys.sql_modules m ON m.object_id = o.object_id
WHERE o.name IN ('ContaReceber', 'CReceber', 'CReceberCob', 'Clientes');
