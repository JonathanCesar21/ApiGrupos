"""Executa os planos SQL de producao em dados sinteticos, sem acessar o ERP."""
import json
import pathlib
import sqlite3

root = pathlib.Path(__file__).resolve().parents[2]
plans = json.loads((root / "build-check/acordos-historico-planos.json").read_text(encoding="utf-8-sig"))
db = sqlite3.connect(":memory:")
db.row_factory = sqlite3.Row
db.executescript("""
CREATE TABLE CReceberArq (CodCli int, Vencimento text, Valor numeric, Parcela int,
 NParcelas int, Pedido text, DtPedido text, Empresa int, Acordo text);
INSERT INTO CReceberArq VALUES
 (10,'1997-01-01T00:00:00',12.3456,1,5,'000456','1996-12-01T10:00:00',1,'AC000123'),
 (10,'2026-12-19T23:59:59',-20,2,5,'000456','2026-12-01T10:00:00',1,'AC000123'),
 (10,'2026-12-20T00:00:00',30,3,5,'000456','2026-12-19T23:59:59',2,'AC000123'),
 (11,'2026-12-19T00:00:00',40,1,1,'000999','2026-12-19T00:00:00',1,'AC000123'),
 (10,NULL,NULL,NULL,NULL,NULL,NULL,1,NULL),
 (10,'2026-12-19T10:00:00',0,1,1,'OUTRO','2026-12-20T00:00:00',1,'000007'),
 (10,'2026-12-19T23:59:59',-20,2,5,'000456','2026-12-01T10:00:00',1,'AC000123');
""")


def query(name):
    plan = plans[name]
    params = {k.lstrip("@"): v for k, v in plan["parameters"].items()}
    return [dict(r) for r in db.execute(plan["sql"], params)]


assert len(query("todos")) == 7
client = query("cliente")
assert len(client) == 6 and all(r["CodCli"] == 10 for r in client)
assert len(query("acordo")) == 5
combined = query("combinado")
assert len(combined) == 3 and all(r["Empresa"] == 1 and r["CodCli"] == 10 for r in combined)
assert len(query("pedido")) == 3 and all(r["Pedido"] == "000456" for r in query("pedido"))
assert len(query("empresa")) == 1 and query("empresa")[0]["Empresa"] == 2
due = query("vencimento")
assert len(due) == 4 and all(r["Vencimento"].startswith("2026-12-19") for r in due)
ordered = query("data-pedido")
assert len(ordered) == 2 and all(r["DtPedido"].startswith("2026-12-19") for r in ordered)
assert len(query("historico")) == 5 and any(r["Vencimento"].startswith("1997") for r in query("historico"))
assert query("vazio") == [] and query("literal") == []
assert any(r["Acordo"] is None and r["Valor"] is None for r in client)
assert any(r["Acordo"] == "000007" and r["Valor"] == 0 for r in client)
assert combined[0]["Valor"] == 12.3456 and combined[0]["Total_parcelas"] == 5
assert sum(r["Valor"] == -20 for r in combined) == 2  # Preserva duplicidades.
print("PASS: historico acordos - 11 cenarios SQL; arquivo completo, filtros combinados, codigos, datas antigas/limites, nulos, negativos, precisao e duplicidades.")
