"""Executa o SQL gerado pela API contra dados sinteticos em SQLite em memoria.

Complementa o parser SQL Server 2005/2008. Nao substitui homologacao no ERP.
Execute a suite Dashboard antes para exportar os planos efetivos.
"""
import json
import sqlite3
from decimal import Decimal
from pathlib import Path

root = Path(__file__).resolve().parents[2]
plans = json.loads((root / "build-check/capitalizacao-planos.json").read_text(encoding="utf-8"))
db = sqlite3.connect(":memory:")
db.row_factory = sqlite3.Row
db.executescript("""
CREATE TABLE FormaPG (codforma int, Forma varchar(100), Tipo varchar(20));
CREATE TABLE ContaReceber (FormaPagto int, Operador varchar(30), Valor decimal(18,2), vlpago decimal(18,2), Baixa datetime, Empresa int, EmpresaRec int, Vencimento datetime, Pedido varchar(50), CodCli int);
CREATE TABLE CReceber (FormaPagto int, Valor decimal(18,2), Baixa datetime, Empresa int, Vencimento datetime, Pedido varchar(50), DtPedido datetime, CodCli int);
CREATE TABLE ConsultaVenda (Pedido varchar(50), Loja int);
""")
db.executemany("INSERT INTO FormaPG VALUES (?,?,?)", [
    (1, " DINHEIRO", "Dinheiro"), (2, "CHEQUE PRÉ", "Cheque"),
    (3, "MAQ STONE PIX", "Cartão"), (4, "RV CARDS", "Cartão"),
    (5, "MAQ CIELO CREDITO", "Cartão"), (6, "MAQ CIELO  2-10X", "Cartão"),
    (7, "CARTÃO AO BARULHO", "Crediário"),
])
nov = "2026-11-04T00:00:00"
dec = "2026-12-25T00:00:00"
receipts = [
    (1, 80, 75, nov, 4, 4, "DIN", 10),
    (3, 100, 100, nov, 4, 4, "PIX", 10),
    (4, 200, 200, nov, 4, 4, "RV", 11),
    (5, 900, 900, nov, 4, 4, "CIELO", 10),
    (6, 900, 900, nov, 4, 4, "CIELO2", 10),
    (7, 900, 900, nov, 4, 4, "CREDIARIO", 10),
    (4, 900, 900, nov, 4, 4, "REC AG.", 10),
    (4, 5, 5, nov, 4, 4, None, 10),
    (4, 15, 15, "2026-11-30T23:59:59.997", 4, 4, "FIM", 10),
    (4, 900, 900, "2026-12-01T00:00:00", 4, 4, "FORA", 10),
    (4, 50, 50, nov, 3, 3, "OUTRA-LOJA", 10),
    (2, 40, 40, nov, 4, 4, "CHEQUE-ANTIGO", 10),
    (2, 60, 60, dec, 4, 4, "CHEQUE-PAGO", 10),
]
db.executemany("INSERT INTO ContaReceber VALUES (?, 'TESTE', ?, ?, ?, ?, ?, '2026-12-25', ?, ?)", receipts)
db.executemany("INSERT INTO CReceber VALUES (?, ?, ?, ?, '2026-12-25', ?, ?, ?)", [
    (2, 5999.60, None, 4, "CHEQUE-ABERTO", nov, 10),
    (2, 60, dec, 4, "CHEQUE-PAGO", nov, 10),
    (2, 40, nov, 4, "CHEQUE-ANTIGO", "2026-10-04T00:00:00", 10),
    (2, 900, None, 4, "SEM-VENDA", nov, 10),
    (2, 900, None, 4, "LOJA-ERRADA", nov, 10),
    (2, 900, None, 4, "REC AG.", nov, 10),
    (2, 900, None, 4, "FORA", "2026-12-01T00:00:00", 10),
])
db.executemany("INSERT INTO ConsultaVenda VALUES (?,?)", [
    ("CHEQUE-ABERTO", 4), ("CHEQUE-ABERTO", 4),
    ("CHEQUE-PAGO", 4), ("CHEQUE-ANTIGO", 4),
    ("LOJA-ERRADA", 3), ("REC AG.", 4),
])
results = {p["nome"]: list(db.execute(p["sql"], p["parametros"])) for p in plans}
total = lambda rows: sum((Decimal(str(r["vlpago"])) for r in rows), Decimal(0))
assert total(results["novembro"]) == Decimal("6454.60")
assert total(results["dezembro"]) == Decimal("900")  # Baixa nao repete o cheque da venda de novembro.
assert total(results["recebimento"]) == Decimal("395")
assert total(results["cliente"]) == Decimal("6254.60")
assert total(results["todas-lojas"]) == Decimal("6504.60")
assert len([r for r in results["novembro"] if r["Pedido"] == "CHEQUE-ABERTO"]) == 1
cheque = next(r for r in results["novembro"] if r["Pedido"] == "CHEQUE-ABERTO")
assert cheque["Baixa"] is None and cheque["LojaRecebimento"] is None
assert cheque["DataCapitalizacao"] == nov and cheque["OrigemCapitalizacao"] == "cheque-pre"
assert all("CIELO" not in r["FormaPagamento"] for r in results["novembro"])
print("PASS: 9 regressões executando o SQL real gerado, com cheques sem/pagos, baixa posterior, duplicidade de itens, lojas, cliente, formas e limites do mês.")
