"""Confere o filtro de envio com o SQL gerado pelo C#, sem dados reais."""
import json
import pathlib
import sqlite3

root = pathlib.Path(__file__).resolve().parents[2]
plans = json.loads((root / 'build-check/terceiros-envio-planos.json').read_text(encoding='utf-8-sig'))
db = sqlite3.connect(':memory:')
db.row_factory = sqlite3.Row
db.executescript('''
CREATE TABLE CReceberCob(Seq int,Codcli int,Valor numeric,Empresa int,Status int,Recebimento text,DtEnvio text,
 Vencimento text,Pedido text,DtPedido text,Parcela int,NParcelas int,CodCobranca int);
CREATE TABLE CobrancaTerceiros(Codigo int,Nome text);
INSERT INTO CobrancaTerceiros VALUES(401,'Cobranca teste');
INSERT INTO CReceberCob VALUES
(1,10,100,11,0,NULL,'2026-12-05','2026-12-10T00:00:00','V1',NULL,1,1,401),
(2,10,20,11,0,NULL,NULL,'2026-12-10T00:00:00','V2',NULL,1,1,401),
(3,20,50,11,0,NULL,'2026-12-05','2026-12-10T00:00:00','V3',NULL,1,1,401),
(4,10,80,11,1,NULL,NULL,'2026-12-10T00:00:00','V4',NULL,1,1,401),
(5,10,999,12,0,NULL,'2026-12-05','2026-12-10T00:00:00','V5',NULL,1,1,401),
(6,10,30,11,0,'2026-12-15','2026-12-05','2026-12-10T00:00:00','V6',NULL,1,1,401),
(7,10,NULL,11,0,NULL,NULL,'2026-12-10T00:00:00','V7',NULL,1,1,401),
(8,10,40,11,1,NULL,'2026-12-05','2026-12-10T00:00:00','V8',NULL,1,1,401);
''')


def query(name):
    plan = plans[name]
    return [dict(row) for row in db.execute(plan['sql'], plan['parameters'])]


assert {r['Seq'] for r in query('todos')} == {1, 2, 6, 7}
assert {r['Seq'] for r in query('enviados')} == {1, 6}
assert {r['Seq'] for r in query('sem-envio')} == {2, 7}
assert {r['Seq'] for r in query('enviados-abertos')} == {1}
assert {r['Seq'] for r in query('acordos')} == {4, 8}
assert {r['Seq'] for r in query('acordos-enviados')} == {8}
assert len(query('dashboard-todos')) == 5
assert len(query('dashboard-enviados')) == 3
assert len(query('dashboard-sem-envio')) == 2
assert sum(r['Valor'] or 0 for r in query('dashboard-todos')) == 200
assert sum(r['Valor'] or 0 for r in query('dashboard-enviados')) == 180
assert sum(r['Valor'] or 0 for r in query('dashboard-sem-envio')) == 20
assert {r['Codcli'] for r in query('dashboard-enviados')} == {10, 20}
print('PASS: terceiros - 9 cenarios SQL; envio preenchido/nulo/omitido, status, cliente, loja e recebimento independentes, valores nulos preservados.')
