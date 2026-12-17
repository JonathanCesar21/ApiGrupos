"""Executa os SELECTs gerados pelo C# em fixtures locais; nao acessa o ERP."""
import json
import pathlib
import sqlite3

root = pathlib.Path(__file__).resolve().parents[2]
plans = json.loads((root / "build-check/contas-receber-planos.json").read_text(encoding="utf-8-sig"))
db = sqlite3.connect(":memory:")
db.row_factory = sqlite3.Row
db.executescript("""
CREATE TABLE CReceber (CodCli int, Pedido text, Parcela int, NParcelas int, Empresa int,
    Valor numeric, Vencimento text, DtPedido text, Pago int, Baixa text, FormaPagto int, Seq int);
CREATE TABLE FormaPG (codforma int, Forma text);
INSERT INTO FormaPG VALUES (907, 'Cartao A'), (907, 'Cartao Z'), (2337, 'PIX');
INSERT INTO CReceber (CodCli,Pedido,Parcela,NParcelas,Empresa,Valor,Vencimento,DtPedido,Pago,Baixa,FormaPagto) VALUES
 (445717, 'antigo', 1, 1, 2, 100.125, '1997-01-01T00:00:00', '1996-12-01T00:00:00', 1, '1997-01-02T00:00:00', 907),
 (445717, 'pago-false', 1, 1, 1, 40.5, '2026-01-01T00:00:00', '2026-11-13T09:00:00', 0, '2026-11-13T23:59:59', 907),
 (445717, 'aberto-com-baixa', 1, 1, 2, 20, '2020-01-01T00:00:00', '2019-12-01T00:00:00', NULL, '2026-11-13T12:00:00', 999),
 (445717, 'aberto-sem-valor', 1, 1, 1, NULL, '2025-01-01T00:00:00', '2024-12-01T00:00:00', NULL, NULL, NULL),
 (445717, 'pix', 1, 1, 1, 10, '2026-11-13T15:00:00', '2026-11-13T15:00:00', 1, '2026-11-13T15:00:00', 2337),
 (445717, 'duplicado', 1, 1, 1, 5, '2003-01-01T00:00:00', '2002-12-01T00:00:00', 1, '2003-01-01T00:00:00', 907),
 (445717, 'duplicado', 1, 1, 1, 5, '2003-01-01T00:00:00', '2002-12-01T00:00:00', 1, '2003-01-01T00:00:00', 907),
 (111, 'outro-cliente', 1, 1, 1, 999, '2026-11-13T15:00:00', '2026-11-13T15:00:00', 1, '2026-11-13T15:00:00', 907);
UPDATE CReceber SET Seq = rowid;
""")


def query(name, kind):
    plan = plans[name]
    parameters = {key.lstrip("@"): value for key, value in plan["parameters"].items()}
    return [dict(row) for row in db.execute(plan[kind], parameters)]


for name, expected_count in {
    "todos": 7, "pagos": 5, "abertos": 2, "forma": 4, "loja": 2,
    "historico": 7, "baixa": 3, "geral": 3, "sem-resultados": 0,
}.items():
    titles = query(name, "titulos")
    summary = query(name, "resumo")[0]
    assert len(titles) == expected_count, (name, titles)
    assert summary["QtdTitulos"] == len(titles), (name, summary)
    assert summary["QtdPagos"] == sum(row["Pago"] is not None for row in titles)
    assert summary["QtdEmAberto"] == sum(row["Pago"] is None for row in titles)
    assert summary["QtdTitulosSemValor"] == sum(row["Valor"] is None for row in titles)
    assert summary["ValorNominalTotal"] == sum(row["Valor"] or 0 for row in titles)
    assert summary["ValorNominalPago"] == sum(row["Valor"] or 0 for row in titles if row["Pago"] is not None)
    assert summary["ValorNominalEmAberto"] == sum(row["Valor"] or 0 for row in titles if row["Pago"] is None)

all_titles = query("todos", "titulos")
assert all(row["CodCli"] == 445717 for row in all_titles)
assert any(row["DtVencimento"].startswith("1997") for row in all_titles)
assert sum(row["Pedido"] == "duplicado" for row in all_titles) == 2
assert any(row["CodFormaPgt"] == 999 and row["FormaPagamento"] is None for row in all_titles)
assert next(row for row in all_titles if row["Pedido"] == "pago-false")["Pago"] == 0
summary = query("todos", "resumo")[0]
assert summary["ValorNominalTotal"] == 180.625
assert summary["ValorNominalPago"] == 160.625
assert summary["ValorNominalEmAberto"] == 20
assert summary["UltimaBaixa"] == "2026-11-13T23:59:59"
empty = query("sem-resultados", "resumo")[0]
assert empty["QtdTitulos"] == 0 and empty["ValorNominalTotal"] == 0
assert empty["PrimeiroVencimento"] is None and empty["UltimoVencimento"] is None and empty["UltimaBaixa"] is None
print("PASS: CReceber - 9 cenarios SQL; cliente, pagos/abertos, historico, totais, nulos, duplicatas e ultimo dia inclusivo.")
