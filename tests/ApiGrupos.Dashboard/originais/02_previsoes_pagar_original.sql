-- REFERENCIA EXTRAIDA DO PBIX; NAO EXECUTADO.
select ip.Vencimento,
Ip.Valor,
ip.Empresa as Loja,
ip.Previsao as tipo,
ip.CodFor,
ip.Codgrupo as CodGrupoCentroCusto,
ip.CentroCusto as CodCentroCusto,
ip.DtCadastro,
gcc.Nome as GrupoCentorCusto,
cc.Nome as CentroCusto
from ItemPrevisao Ip
join GrupoCentroCusto gcc on Ip.Codgrupo = gcc.Codigo
join CentroCusto cc on Ip.CentroCusto = cc.Codigo
where Vencimento >= '01-01-2023'
