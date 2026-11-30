-- REFERENCIA EXTRAIDA DO PBIX; NAO EXECUTADO.
select Vencimento,
       CentroCusto as codCentroCusto,
       gcc.Nome as GrupoCentroCusto,
       cc.Nome as CentroCusto,
       c.FormaPagto,
       fpg.Forma,
       c.CodGrupo,
       c.Valor,
       Vlpago,
       Operador,
       Cadastro,
       Empresa as Loja,
       c.CodFor,
       f.nome_for as Fornecedor,
       Observacao,
       c.Pago

 from CPagar c
 
 join CentroCusto cc on c.CentroCusto = cc.Codigo
 
 join GrupoCentroCusto gcc on c.CodGrupo = gcc.Codigo
 
 join Fornecedor f on c.CodFor = f.cod_for
 
 join FormaPG fpg on c.FormaPagto = fpg.codforma
 
 where Vencimento >= '01-01-2017'
