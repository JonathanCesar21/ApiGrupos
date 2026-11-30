-- Dados sinteticos; somente #temporarias. Nunca cria/altera objetos do ERP.
CREATE TABLE #CentroCusto (Codigo nvarchar(20), Nome nvarchar(60));
CREATE TABLE #GrupoCentroCusto (Codigo nvarchar(20), Nome nvarchar(60));
INSERT INTO #CentroCusto SELECT '1', 'Financeiro' UNION ALL SELECT '001', 'Estoque' UNION ALL SELECT 'A10', 'Compras';
INSERT INTO #GrupoCentroCusto SELECT '2', 'Fornecedores' UNION ALL SELECT 'G01', 'FORNECEDORES'
UNION ALL SELECT '3', 'Juros' UNION ALL SELECT 'G02', 'Salarios';
CREATE TABLE #CPagar (
    Vencimento datetime, CentroCusto nvarchar(20), FormaPagto int, CodGrupo nvarchar(20),
    Valor decimal(20,6), Vlpago decimal(20,6), Operador varchar(30), Cadastro datetime,
    Empresa int, CodFor int, Observacao varchar(100), Pago bit);
INSERT INTO #CPagar
SELECT '20261130 23:59:59.997','1',1,'2',100.123456,120.987654,NULL,'20261101 09:45',1,1,NULL,0
UNION ALL SELECT '20261115','1',1,'2',50,20,'TESTE','20261101',1,1,'pago',1
UNION ALL SELECT '20261101','1',1,'2',NULL,NULL,NULL,'20261101',1,1,'nulo',NULL
UNION ALL SELECT '20161231','1',1,'2',900,900,NULL,'20261101',1,1,'antes do corte',1
UNION ALL SELECT '20170101','1',1,'2',10,1,NULL,'20261101',1,1,'corte incluso',0
UNION ALL SELECT '20261201','1',1,'2',900,900,NULL,'20261101',1,1,'apos o fim',1
UNION ALL SELECT '20261115','1',1,'2',900,900,NULL,'20261101',2,1,'outra loja',1
UNION ALL SELECT '20261115','1',1,'2',900,900,NULL,'20261101',1,999,'fornecedor orfao',1
UNION ALL SELECT '20261115','1',999,'2',900,900,NULL,'20261101',1,1,'forma orfa',1
UNION ALL SELECT '20261115','999',1,'2',900,900,NULL,'20261101',1,1,'centro orfao',1
UNION ALL SELECT '20261115','1',1,'999',900,900,NULL,'20261101',1,1,'grupo orfao',1
UNION ALL SELECT '20261115','1',1,'3',9000,9000,NULL,'20261101',1,1,'grupo nao permitido',1;
CREATE TABLE #ItemPrevisao (
    Vencimento datetime, Valor decimal(20,6), Empresa int, Previsao nvarchar(10),
    CodFor int, Codgrupo nvarchar(20), CentroCusto nvarchar(20), DtCadastro datetime);
INSERT INTO #ItemPrevisao
SELECT '20261130 23:59:59.997',10.123456,1,'true',1,'G01','001','20261101 09:45'
UNION ALL SELECT '20261115',20.654321,1,'false',1,'G01','A10','20261101 10:30'
UNION ALL SELECT '20261101',NULL,1,NULL,NULL,'G01','001',NULL
UNION ALL SELECT '20261120',3,1,'1',1,'G01','001','20261101'
UNION ALL SELECT '20261120',4,1,'0',1,'G01','001','20261101'
UNION ALL SELECT '20221130',900,1,'true',1,'G01','001','20261101'
UNION ALL SELECT '20230101',5,1,'true',1,'G01','001','20261101'
UNION ALL SELECT '20261201',900,1,'true',1,'G01','001','20261101'
UNION ALL SELECT '20261115',900,2,'true',1,'G01','001','20261101'
UNION ALL SELECT '20261115',900,1,'false',1,'999','001','20261101'
UNION ALL SELECT '20261115',900,1,'false',1,'G01','999','20261101'
UNION ALL SELECT '20261115',9000,1,'true',1,'G02','001','20261101';
