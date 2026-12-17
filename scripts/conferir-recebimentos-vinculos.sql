-- SOMENTE LEITURA: definicoes e chaves, sem valores de clientes/pagamentos.
-- Complemento de conferir-recebimentos-esquema.sql.
-- Retorna UM unico resultado para que a exportacao inclua todas as secoes.
-- Compativel com SQL Server 2005/2008.
-- A lista de colunas, sozinha, nao confirma eventos, parciais ou estornos.

SELECT CAST(N'DEFINICAO' AS nvarchar(30)) AS Categoria,
       CAST(QUOTENAME(s.name) + N'.' + QUOTENAME(o.name) AS nvarchar(517)) AS Objeto,
       CAST(COALESCE(m.definition,
           N'Definicao indisponivel: verificar permissao VIEW DEFINITION ou objeto criptografado.') AS nvarchar(max)) AS Detalhe
FROM sys.objects o
INNER JOIN sys.schemas s ON s.schema_id = o.schema_id
LEFT JOIN sys.sql_modules m ON m.object_id = o.object_id
WHERE o.type = 'V'
  AND o.name IN ('ContaReceber', 'CCliente', 'CRecebidoDiario', 'CRecebidoDiario2',
                 'CreceberCreceberCob', 'vItemReceber')

UNION ALL

SELECT N'INDICE',
       CAST(QUOTENAME(s.name) + N'.' + QUOTENAME(o.name) AS nvarchar(517)),
       CAST(N'Indice=' + QUOTENAME(i.name)
            + N'; PK=' + CONVERT(nvarchar(1), i.is_primary_key)
            + N'; unico=' + CONVERT(nvarchar(1), i.is_unique)
            + N'; ordem=' + CONVERT(nvarchar(10), ic.key_ordinal)
            + N'; coluna=' + QUOTENAME(c.name) AS nvarchar(max))
FROM sys.objects o
INNER JOIN sys.schemas s ON s.schema_id = o.schema_id
INNER JOIN sys.indexes i ON i.object_id = o.object_id
INNER JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE o.name IN ('CReceber', 'CReceberOff', 'CreceberBaixa', 'ItemReceber',
                 'ItemReceberEXC', 'CReceberExc', 'CReceberCob', 'Clientes', 'Profissao')
  AND ic.key_ordinal > 0

UNION ALL

SELECT N'VINCULO',
       CAST(QUOTENAME(OBJECT_SCHEMA_NAME(fkc.parent_object_id)) + N'.'
            + QUOTENAME(OBJECT_NAME(fkc.parent_object_id)) AS nvarchar(517)),
       CAST(QUOTENAME(fk.name) + N': ' + QUOTENAME(origem.name) + N' -> '
            + QUOTENAME(OBJECT_SCHEMA_NAME(fkc.referenced_object_id)) + N'.'
            + QUOTENAME(OBJECT_NAME(fkc.referenced_object_id)) + N'.'
            + QUOTENAME(destino.name) AS nvarchar(max))
FROM sys.foreign_key_columns fkc
INNER JOIN sys.foreign_keys fk ON fk.object_id = fkc.constraint_object_id
INNER JOIN sys.columns origem
    ON origem.object_id = fkc.parent_object_id AND origem.column_id = fkc.parent_column_id
INNER JOIN sys.columns destino
    ON destino.object_id = fkc.referenced_object_id AND destino.column_id = fkc.referenced_column_id
WHERE OBJECT_NAME(fkc.parent_object_id) IN ('CReceber', 'CReceberOff', 'CreceberBaixa',
      'ItemReceber', 'ItemReceberEXC', 'CReceberExc', 'CReceberCob')
   OR OBJECT_NAME(fkc.referenced_object_id) IN ('CReceber', 'CReceberOff', 'CreceberBaixa',
      'ItemReceber', 'ItemReceberEXC', 'CReceberExc', 'CReceberCob')

UNION ALL

SELECT N'TRIGGER',
       CAST(QUOTENAME(OBJECT_SCHEMA_NAME(tr.parent_id)) + N'.'
            + QUOTENAME(OBJECT_NAME(tr.parent_id)) + N' / ' + QUOTENAME(tr.name) AS nvarchar(517)),
       CAST(COALESCE(m.definition,
           N'Definicao indisponivel: verificar permissao VIEW DEFINITION ou objeto criptografado.') AS nvarchar(max))
FROM sys.triggers tr
LEFT JOIN sys.sql_modules m ON m.object_id = tr.object_id
WHERE tr.parent_class = 1
  AND OBJECT_NAME(tr.parent_id) IN ('CReceber', 'CReceberOff', 'CreceberBaixa',
      'ItemReceber', 'ItemReceberEXC', 'CReceberExc', 'CReceberCob')

ORDER BY Categoria, Objeto;
