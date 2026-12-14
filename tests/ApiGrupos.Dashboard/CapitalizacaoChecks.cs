using System.Data;
using System.Text.Json;
using ApiGrupos.Models;
using ApiGrupos.Services;
using Microsoft.SqlServer.TransactSql.ScriptDom;

internal static class CapitalizacaoChecks
{
    public static void Run(Action<bool, string> check)
    {
        check(CapitalizacaoSql.Formas.Contains("RV CARDS") && CapitalizacaoSql.Formas.Contains("MAQ STONE PIX") &&
            CapitalizacaoSql.Formas.Contains("CHEQUE PRÉ") && !CapitalizacaoSql.Formas.Any(f => f.Contains("CIELO")),
            "Capitalizacao: RV CARDS, STONE PIX e CHEQUE PRE incluidos; CIELO excluido.");
        var inicio = new DateTime(2026, 11, 1);
        var planos = new[]
        {
            ("novembro", CapitalizacaoSql.Build(inicio, inicio.AddMonths(1), loja: 4)),
            ("dezembro", CapitalizacaoSql.Build(inicio.AddMonths(1), inicio.AddMonths(2), loja: 4)),
            ("recebimento", CapitalizacaoSql.Build(inicio, inicio.AddMonths(1), loja: 4, lojaRecebimento: 4)),
            ("cliente", CapitalizacaoSql.Build(inicio, inicio.AddMonths(1), loja: 4, codCli: 10)),
            ("todas-lojas", CapitalizacaoSql.Build(inicio, inicio.AddMonths(1)))
        };
        foreach (var (nome, plano) in planos)
        foreach (var parser in new TSqlParser[] { new TSql90Parser(true), new TSql100Parser(true) })
        {
            parser.Parse(new StringReader(plano.Sql), out var errors);
            check(errors.Count == 0, $"Capitalizacao SQL {nome}: {string.Join("; ", errors.Select(e => e.Message))}");
        }
        var table = new DataTable();
        table.Columns.Add("Vlpago", typeof(decimal));
        table.Columns.Add("Baixa", typeof(DateTime));
        table.Columns.Add("LojaRecebimento", typeof(int));
        table.Columns.Add("DataCapitalizacao", typeof(DateTime));
        table.Columns.Add("OrigemCapitalizacao", typeof(string));
        table.Rows.Add(5999.60m, DBNull.Value, DBNull.Value, inicio.AddDays(3), "cheque-pre");
        using var reader = table.CreateDataReader();
        reader.Read();
        var cheque = DashboardReader.Read<CapitalizacaoItem>(reader);
        check(cheque.ValorCapitalizacao == 5999.60m && cheque.Baixa is null && cheque.LojaRecebimento is null &&
            cheque.DataCapitalizacao == inicio.AddDays(3), "Cheque sem baixa deve manter valor e data de capitalizacao sem inventar recebimento.");
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(cheque));
        check(json.RootElement.GetProperty("valorCapitalizacao").GetDecimal() == 5999.60m &&
            json.RootElement.GetProperty("baixa").ValueKind == JsonValueKind.Null,
            "JSON deve distinguir valor de capitalizacao de baixa real.");
        // Exporta somente SQL parametrizado e filtros sinteticos para a regressao
        // executavel em SQLite; nao usa credenciais nem dados de producao.
        var output = Path.Combine(HttpSmoke.Root, "build-check", "capitalizacao-planos.json");
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        File.WriteAllText(output, JsonSerializer.Serialize(planos.Select(p => new
        {
            nome = p.Item1, sql = p.Item2.Sql,
            parametros = p.Item2.Parameters.ToDictionary(v => v.ParameterName.TrimStart('@'), v => v.Value)
        }), new JsonSerializerOptions { WriteIndented = true }));
    }
}
