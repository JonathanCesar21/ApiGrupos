"""Executa o SQL de producao em dados sinteticos, sem acessar o ERP."""
import json
import pathlib
import sqlite3

root = pathlib.Path(__file__).resolve().parents[2]
plans = json.loads((root / "build-check/recebimentos-planos.json").read_text(encoding="utf-8-sig"))
db = sqlite3.connect(":memory:")
db.row_factory = sqlite3.Row
db.executescript("""
CREATE TABLE CReceber (Seq int PRIMARY KEY, CodCli int, Pedido text, Parcela int, NParcelas int,
 Empresa int, EmpresaRec int, Vencimento text, Valor numeric, vlpago numeric,
 Juros numeric, Desconto numeric, Baixa text, Pago int, FormaPGBaixa int, FormaPagto int, Operador text);
CREATE TABLE CReceberOff (Seq int PRIMARY KEY, SeqReceber int, CodCli int, EmpresaRec int,
 Vencimento text, Valor numeric, VlPago numeric, Juros numeric, Baixa text, Usuario text);
CREATE TABLE FormaPG (codforma int, Forma text);
INSERT INTO FormaPG VALUES (907,'CARTAO A'),(907,'CARTAO Z'),(2337,'PIX');
INSERT INTO CReceber VALUES
 (1,10,'VENDA A',1,2,1,3,'2026-12-01',100,80,5,25,'2026-12-17T09:00:00',0,907,2337,'OPER'),
 (2,10,'VENDA B',1,1,1,3,'2026-12-01',100,NULL,NULL,NULL,NULL,NULL,NULL,2337,'OPER'),
 (3,10,'ANTIGO',1,1,2,4,'1997-01-01',100,99,0,1,'1997-01-02T10:00:00',1,999,2337,'OPER'),
 (4,10,'BAIXA SEM PAGO',1,1,1,3,'2026-12-01',100,100,0,0,'2026-12-17T10:00:00',NULL,2337,2337,'OPER'),
 (5,11,'OUTRO CLIENTE',1,1,1,3,'2026-12-01',100,100,0,0,'2026-12-17T10:00:00',1,2337,2337,'OPER'),
 (6,10,'NEGATIVO',1,1,1,3,'2026-12-01',30,-30,0,0,'2026-12-17T10:00:00',1,2337,2337,'OPER'),
 (7,10,'VALOR NULO',1,1,1,3,'2026-12-01',30,NULL,NULL,NULL,'2026-12-17T10:00:00',1,NULL,2337,'OPER'),
 (8,10,'ZERO',1,1,1,3,'2026-12-01',30,0,0,30,'2026-12-17T10:00:00',1,2337,2337,'OPER'),
 (9,10,'SEM FORMA',1,1,1,3,'2026-12-01',50,50,0,0,'2026-12-17T10:00:00',1,999,2337,'OPER'),
 (10,10,'DIA SEGUINTE',1,1,1,3,'2026-12-01',60,60,0,0,'2026-12-18T00:00:00',1,2337,2337,'OPER');
INSERT INTO CReceberOff VALUES
 (101,2,10,3,'2026-12-01',20,25,5,'2026-12-17T09:00:00','OPER'),
 (102,2,10,4,'2026-12-01',30,20,0,'2026-12-17T23:59:59','OPER'),
 (103,999,10,4,'2026-12-01',15,0,NULL,'2026-12-17T10:00:00','OPER'),
 (104,1,11,4,'2026-12-01',20,20,0,'2026-12-17T10:00:00','OPER'),
 (105,2,NULL,3,'2026-12-01',10,10,0,'2026-12-17T10:00:00','OPER'),
 (106,2,10,3,'2026-12-01',10,10,0,NULL,'OPER'),
 (107,2,10,3,'2026-12-01',10,10,0,'2026-12-18T00:00:00','OPER'),
 (108,1,10,3,'2026-12-01',-5,-5,0,'2026-12-17T10:00:00','OPER'),
 (109,888,NULL,3,'2026-12-01',10,10,0,'2026-12-17T10:00:00','OPER'),
 (110,2,10,3,'2026-12-01',10,NULL,NULL,'2026-12-17T10:00:00','OPER');
""")


def query(name):
    plan = plans[name]
    params = {k.lstrip("@"): v for k, v in plan["parameters"].items()}
    return [dict(r) for r in db.execute(plan["sql"], params)]


main = query("titulos")
assert {r["SeqRegistro"] for r in main} == {1, 3, 6, 7, 8, 9, 10}
assert all(r["Fonte"] == "CReceber" and r["CodCli"] == 10 for r in main)
first = next(r for r in main if r["SeqRegistro"] == 1)
assert first["Valor"] == 100 and first["ValorPagoRegistrado"] == 80
assert first["Juros"] == 5 and first["Desconto"] == 25
assert first["CodFormaPgtBaixa"] == 907 and first["FormaPagamentoBaixa"] == "CARTAO Z"
assert next(r for r in main if r["SeqRegistro"] == 3)["DataRecebimento"].startswith("1997")
assert next(r for r in main if r["SeqRegistro"] == 6)["ValorPagoRegistrado"] == -30
assert next(r for r in main if r["SeqRegistro"] == 7)["ValorPagoRegistrado"] is None
assert next(r for r in main if r["SeqRegistro"] == 8)["ValorPagoRegistrado"] == 0
assert next(r for r in main if r["SeqRegistro"] == 9)["FormaPagamentoBaixa"] is None

off = query("off")
assert {r["SeqRegistro"] for r in off} == {101, 102, 103, 105, 107, 108, 110}
assert all(r["Fonte"] == "CReceberOff" for r in off)
assert all(r["Desconto"] is None and r["CodFormaPgtBaixa"] is None and r["FormaPagamentoBaixa"] is None for r in off)
orphan = next(r for r in off if r["SeqRegistro"] == 103)
assert orphan["SeqTitulo"] == 999 and orphan["TituloLocalizado"] == 0
assert orphan["Pedido"] is None and orphan["Parcela"] is None and orphan["Loja"] is None
assert next(r for r in off if r["SeqRegistro"] == 105)["CodCli"] == 10
assert next(r for r in off if r["SeqRegistro"] == 108)["ValorPagoRegistrado"] == -5
assert {r["SeqRegistro"] for r in query("titulo")} == {101, 102, 105, 107, 110}
assert {r["SeqRegistro"] for r in query("loja")} == {101, 102, 105, 107, 108, 110}
assert {r["SeqRegistro"] for r in query("loja-recebimento")} == {102, 103}
assert {r["SeqRegistro"] for r in query("dia")} == {101, 102, 103, 105, 108, 110}
assert {r["SeqRegistro"] for r in query("dia-titulos")} == {1, 5, 6, 7, 8, 9}
mismatch = query("outro-cliente")
assert len(mismatch) == 1 and mismatch[0]["SeqRegistro"] == 104
assert mismatch[0]["TituloLocalizado"] == 0 and mismatch[0]["Pedido"] is None
assert any(r["SeqRegistro"] == 109 and r["CodCli"] is None for r in query("geral"))
assert query("vazio") == [] and query("historico") == main
print("PASS: recebimentos - 11 cenarios SQL; fontes separadas, Pago=false, titulo aberto, orfaos, isolamento de clientes, datas, valores negativos/nulos e forma real da baixa.")
