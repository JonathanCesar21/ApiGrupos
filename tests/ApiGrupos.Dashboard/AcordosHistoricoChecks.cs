using System.Data;
using System.Net;
using System.Text.Json;
using ApiGrupos.Controllers;
using ApiGrupos.Models;
using ApiGrupos.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.SqlServer.TransactSql.ScriptDom;

internal static class AcordosHistoricoChecks
{
    internal static async Task RunAsync(Action<bool, string> check, Action<Action, string> invalid)
    {
        var cases = new Dictionary<string, AcordosHistoricoQuery>
        {
            ["todos"] = new(), ["cliente"] = new() { CodCli = 10 },
            ["acordo"] = new() { Acordo = "AC000123" },
            ["combinado"] = new() { CodCli = 10, Acordo = "AC000123", Empresa = 1 },
            ["pedido"] = new() { Pedido = "000456", Empresa = 1 },
            ["empresa"] = new() { Empresa = 2 },
            ["vencimento"] = new() { DataInicio = new(2026, 12, 19), DataFim = new(2026, 12, 19) },
            ["data-pedido"] = new() { TipoData = "pedido", DataInicio = new(2026, 12, 19), DataFim = new(2026, 12, 19) },
            ["historico"] = new() { CodCli = 10, DataInicio = new(1990, 1, 1), DataFim = new(2026, 12, 31) },
            ["vazio"] = new() { CodCli = 999 },
            ["literal"] = new() { Acordo = "x' OR 1=1 --" }
        };
        var plans = new Dictionary<string, object>();
        foreach (var (name, query) in cases)
        {
            var plan = AcordosHistoricoSql.Build(query);
            foreach (var parser in new TSqlParser[] { new TSql90Parser(true), new TSql100Parser(true) })
            {
                parser.Parse(new StringReader(plan.Sql), out var errors);
                check(errors.Count == 0, "Historico acordos: SQL legado: " + string.Join("; ", errors.Select(e => e.Message)));
            }
            plans[name] = new { sql = plan.Sql, parameters = plan.Parameters.ToDictionary(p => p.ParameterName, p => p.Value) };
        }
        await File.WriteAllTextAsync(Path.Combine(HttpSmoke.Root, "build-check", "acordos-historico-planos.json"), JsonSerializer.Serialize(plans));
        var literal = AcordosHistoricoSql.Build(cases["literal"]);
        check(!literal.Sql.Contains(cases["literal"].Acordo!) && literal.Parameters.Single().Value.Equals(cases["literal"].Acordo),
            "Historico acordos: identificador deve ser parametro, sem concatenar no SQL.");
        foreach (var query in new AcordosHistoricoQuery[]
        {
            new() { CodCli = 0 }, new() { Empresa = -1 }, new() { Acordo = "" }, new() { Pedido = " " },
            new() { Acordo = new string('a', 201) }, new() { TipoData = "baixa" }, new() { TipoData = "" },
            new() { DataInicio = new(2026, 12, 19) }, new() { DataFim = new(2026, 12, 19) },
            new() { DataInicio = new(2026, 12, 20), DataFim = new(2026, 12, 19) },
            new() { DataInicio = DateTime.MinValue, DataFim = new(2026, 12, 19) },
            new() { DataInicio = new(2026, 12, 19), DataFim = DateTime.MaxValue }
        }) invalid(() => AcordosHistoricoSql.Build(query), "Historico acordos: filtro invalido aceito.");

        using var table = new DataTable();
        foreach (var field in new[] { "CodCli", "Vencimento", "Valor", "Parcela", "Total_parcelas", "Pedido", "DtPedido", "Empresa", "Acordo" })
            table.Columns.Add(field, typeof(object));
        var date = new DateTime(1997, 1, 2, 15, 30, 0, DateTimeKind.Utc);
        table.Rows.Add(10, date, -12.3456m, 2, 5, "000456", date, 1, "AC000123");
        table.Rows.Add(Enumerable.Repeat<object>(DBNull.Value, 9).ToArray());
        using var reader = table.CreateDataReader(); reader.Read();
        var row = ContasReceberReader.HistoricoAcordo(reader);
        check(row is { CodCli: 10, Valor: -12.3456m, Parcela: 2, TotalParcelas: 5, Pedido: "000456", Empresa: 1, Acordo: "AC000123" } &&
            row.Vencimento!.Value.Kind == DateTimeKind.Unspecified && row.DtPedido == row.Vencimento,
            "Historico acordos: preservar codigos, parcelas, precisao, sinal e horario do banco.");
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(row, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        check(json.RootElement.EnumerateObject().Count() == 9 && json.RootElement.GetProperty("total_parcelas").GetInt32() == 5 &&
            !json.RootElement.GetProperty("vencimento").GetString()!.EndsWith('Z'), "Historico acordos: nove campos, alias e datas sem UTC.");
        reader.Read();
        using var nulls = JsonDocument.Parse(JsonSerializer.Serialize(ContasReceberReader.HistoricoAcordo(reader), new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        check(nulls.RootElement.EnumerateObject().All(p => p.Value.ValueKind == JsonValueKind.Null), "Historico acordos: todos os NULL preservados.");
        var controller = new ContasReceberController(new ConnectionStringProvider(null), NullLogger<ContasReceberController>.Instance);
        check(await controller.HistoricoAcordos(new()) is ObjectResult { StatusCode: 503 }, "Historico acordos: banco ausente nao equivale a [] nem exige filtros.");
        using var canceled = new CancellationTokenSource(); canceled.Cancel();
        check(await controller.HistoricoAcordos(new(), canceled.Token) is EmptyResult, "Historico acordos: cancelamento nao vira 500.");
    }

    internal static async Task HttpAsync(HttpClient client, Action<bool, string> check)
    {
        using var anonymous = new HttpClient { BaseAddress = client.BaseAddress };
        foreach (var root in new[] { "contas-receber", "contasreceber" })
        {
            var route = $"/api/{root}/acordos/historico";
            using (var response = await anonymous.GetAsync(route))
                check(response.StatusCode == HttpStatusCode.Unauthorized, "Historico acordos: X-API-Key obrigatoria.");
            foreach (var filters in new[] { "", "codCli=10", "acordo=AC000123&empresa=1", "pedido=000456", "dataInicio=1990-01-01&dataFim=2026-12-19&tipoData=pedido" })
            {
                using var response = await client.GetAsync(route + "?" + filters);
                check(response.StatusCode == HttpStatusCode.ServiceUnavailable, "Historico acordos: rota/filtros validos: " + filters);
            }
            foreach (var filters in new[] { "codCli=0", "empresa=-1", "codCli=abc", "acordo=", "pedido=%20", "acordo=" + new string('x', 201), "tipoData=baixa", "tipoData=", "dataInicio=2026-12-19", "dataInicio=2026-12-20&dataFim=2026-12-19", "page=1", "pageSize=10", "situacao=pagos", "loja=1" })
            {
                using var response = await client.GetAsync(route + "?" + filters);
                check(response.StatusCode == HttpStatusCode.BadRequest, "Historico acordos: validacao HTTP: " + filters);
            }
        }
    }

    internal static void OpenApi(JsonElement document, Action<bool, string> check)
    {
        foreach (var root in new[] { "contas-receber", "contasreceber" })
        {
            var operation = document.GetProperty("paths").GetProperty($"/api/{root}/acordos/historico").GetProperty("get");
            check(operation.GetProperty("parameters").GetArrayLength() == 7 && operation.GetProperty("description").GetString()!.Contains("CReceberArq"),
                "Historico acordos: fonte e filtros documentados.");
            check(operation.GetProperty("responses").GetProperty("200").GetProperty("content").GetProperty("application/json").GetProperty("schema").GetProperty("type").GetString() == "array",
                "Historico acordos: resposta documentada como array.");
        }
        var properties = document.GetProperty("components").GetProperty("schemas").GetProperty("AcordoHistoricoItem").GetProperty("properties");
        check(properties.EnumerateObject().Count() == 9 && properties.TryGetProperty("total_parcelas", out _) &&
            properties.EnumerateObject().All(p => p.Value.GetProperty("nullable").GetBoolean() && p.Value.GetProperty("description").GetString()!.Length > 0),
            "Historico acordos: nove campos, alias, NULL e descricoes no Swagger.");
    }
}
