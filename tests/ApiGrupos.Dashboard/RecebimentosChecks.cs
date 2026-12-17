using System.Data;
using System.Net;
using System.Text.Json;
using ApiGrupos.Controllers;
using ApiGrupos.Models;
using ApiGrupos.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.SqlServer.TransactSql.ScriptDom;

internal static class RecebimentosChecks
{
    internal static async Task RunAsync(Action<bool, string> check, Action<Action, string> invalid)
    {
        var cases = new Dictionary<string, ContasReceberRecebimentosQuery>
        {
            ["titulos"] = new() { CodCli = 10 },
            ["off"] = new() { CodCli = 10, Fonte = "creceberoff" },
            ["titulo"] = new() { SeqTitulo = 2, Fonte = "creceberoff" },
            ["loja"] = new() { CodCli = 10, Fonte = "creceberoff", Loja = 1 },
            ["loja-recebimento"] = new() { CodCli = 10, Fonte = "creceberoff", LojaRecebimento = 4 },
            ["dia"] = new() { CodCli = 10, Fonte = "creceberoff", DataInicio = new(2026, 12, 17), DataFim = new(2026, 12, 17) },
            ["dia-titulos"] = new() { DataInicio = new(2026, 12, 17), DataFim = new(2026, 12, 17) },
            ["outro-cliente"] = new() { CodCli = 11, Fonte = "creceberoff" },
            ["geral"] = new() { Fonte = "creceberoff", DataInicio = new(2026, 12, 17), DataFim = new(2026, 12, 17) },
            ["vazio"] = new() { CodCli = 999 },
            ["historico"] = new() { CodCli = 10, DataInicio = new(1990, 1, 1), DataFim = new(2026, 12, 31) }
        };
        var plans = new Dictionary<string, object>();
        foreach (var (name, query) in cases)
        {
            var plan = ContasReceberRecebimentosSql.Build(query);
            foreach (var parser in new TSqlParser[] { new TSql90Parser(true), new TSql100Parser(true) })
            {
                parser.Parse(new StringReader(plan.Sql), out var errors);
                check(errors.Count == 0, "Recebimentos: sintaxe SQL legada: " + string.Join("; ", errors.Select(e => e.Message)));
            }
            check(!plan.Sql.Contains("UNION", StringComparison.OrdinalIgnoreCase), "Recebimentos: fontes sem conciliacao nao podem ser reunidas.");
            plans[name] = new { sql = plan.Sql, parameters = plan.Parameters.ToDictionary(p => p.ParameterName, p => p.Value) };
        }
        await File.WriteAllTextAsync(Path.Combine(HttpSmoke.Root, "build-check", "recebimentos-planos.json"), JsonSerializer.Serialize(plans));

        foreach (var query in new ContasReceberRecebimentosQuery[]
        {
            new(), new() { CodCli = 0 }, new() { SeqTitulo = 0 }, new() { CodCli = 10, Loja = -1 },
            new() { CodCli = 10, LojaRecebimento = -1 }, new() { CodCli = 10, Fonte = "todos" },
            new() { CodCli = 10, Fonte = "creceber; DROP TABLE x" }, new() { CodCli = 10, Fonte = "" },
            new() { CodCli = 10, DataInicio = new(2026, 1, 1) },
            new() { CodCli = 10, DataInicio = new(2026, 2, 1), DataFim = new(2026, 1, 1) },
            new() { CodCli = 10, DataInicio = DateTime.MinValue, DataFim = new(2026, 1, 1) },
            new() { CodCli = 10, DataInicio = new(2026, 1, 1), DataFim = DateTime.MaxValue },
            new() { DataInicio = new(2026, 1, 1), DataFim = new(2026, 5, 1) }
        }) invalid(() => ContasReceberRecebimentosSql.Build(query), "Recebimentos: filtro invalido aceito.");
        check(ContasReceberRecebimentosSql.Build(new() { SeqTitulo = 1, DataInicio = new(1990, 1, 1), DataFim = new(2026, 12, 31) }).Parameters.Count == 3,
            "Recebimentos: historico por titulo nao deve receber limite geral de 120 dias.");

        using var table = new DataTable();
        foreach (var field in new[] { "Fonte", "SeqRegistro", "SeqTitulo", "CodCli", "Pedido", "Parcela", "NParcelas", "Loja", "LojaRecebimento", "DtVencimento", "Valor", "ValorPagoRegistrado", "Juros", "Desconto", "DataRecebimento", "CodFormaPgtBaixa", "FormaPagamentoBaixa", "Operador", "TituloLocalizado" })
            table.Columns.Add(field, typeof(object));
        var date = new DateTime(2026, 12, 17, 15, 30, 0, DateTimeKind.Utc);
        table.Rows.Add("CReceberOff", 1001L, 42L, 10, DBNull.Value, DBNull.Value, DBNull.Value,
            DBNull.Value, 4, date, 100.987m, -4.125m, 1.125m, DBNull.Value, date, DBNull.Value, DBNull.Value, "OPER", false);
        using var reader = table.CreateDataReader(); reader.Read();
        var row = ContasReceberReader.Recebimento(reader);
        check(row is { Fonte: "CReceberOff", SeqRegistro: 1001L, SeqTitulo: 42L, ValorPagoRegistrado: -4.125m,
            Desconto: null, CodFormaPgtBaixa: null, Pedido: null, TituloLocalizado: false } && row.DataRecebimento!.Value.Kind == DateTimeKind.Unspecified,
            "Recebimentos: preservar sinais, decimais, nulos e vinculo ausente sem inventar dados.");
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(row, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        check(json.RootElement.GetProperty("desconto").ValueKind == JsonValueKind.Null &&
            !json.RootElement.GetProperty("dataRecebimento").GetString()!.EndsWith('Z'), "Recebimentos: JSON conserva nulos e horario de negocio.");

        var controller = new ContasReceberController(new ConnectionStringProvider(null), NullLogger<ContasReceberController>.Instance);
        check(await controller.Recebimentos(new()) is BadRequestObjectResult, "Recebimentos: validar antes de conectar.");
        check(await controller.Recebimentos(new() { CodCli = 10 }) is ObjectResult { StatusCode: 503 }, "Recebimentos: banco ausente nao equivale a array vazio.");
        using var canceled = new CancellationTokenSource(); canceled.Cancel();
        check(await controller.Recebimentos(new() { CodCli = 10 }, canceled.Token) is EmptyResult, "Recebimentos: cancelamento nao vira 500.");
        controller.ControllerContext = new() { HttpContext = new DefaultHttpContext() };
        controller.Request.QueryString = new QueryString("?codCli=10&situacao=pagos");
        check(await controller.Recebimentos(new() { CodCli = 10 }) is BadRequestObjectResult, "Recebimentos: nao ignorar filtros de outra consulta.");
    }

    internal static async Task HttpAsync(HttpClient client, Action<bool, string> check)
    {
        using var anonymous = new HttpClient { BaseAddress = client.BaseAddress };
        foreach (var root in new[] { "contas-receber", "contasreceber" })
        {
            var route = $"/api/{root}/recebimentos";
            using (var response = await anonymous.GetAsync(route + "?codCli=10"))
                check(response.StatusCode == HttpStatusCode.Unauthorized, "Recebimentos: autenticacao obrigatoria.");
            foreach (var filter in new[] { "codCli=10", "seqTitulo=2&fonte=creceberoff", "codCli=10&fonte=creceberoff&lojaRecebimento=4", "dataInicio=2026-12-17&dataFim=2026-12-17" })
            {
                using var response = await client.GetAsync(route + "?" + filter);
                check(response.StatusCode == HttpStatusCode.ServiceUnavailable, "Recebimentos: rota/filtros validos indisponiveis: " + filter);
            }
            foreach (var filter in new[] { "", "codCli=0", "seqTitulo=abc", "codCli=10&fonte=todos", "codCli=10&fonte=", "codCli=10&tipoData=vencimento", "codCli=10&page=1", "codCli=10&dataInicio=2026-12-17", "dataInicio=2026-01-01&dataFim=2026-05-01" })
            {
                using var response = await client.GetAsync(route + "?" + filter);
                check(response.StatusCode == HttpStatusCode.BadRequest, "Recebimentos: validacao HTTP incorreta: " + filter);
            }
        }
    }

    internal static void OpenApi(JsonElement document, Action<bool, string> check)
    {
        foreach (var root in new[] { "contas-receber", "contasreceber" })
        {
            var operation = document.GetProperty("paths").GetProperty($"/api/{root}/recebimentos").GetProperty("get");
            var fonte = operation.GetProperty("parameters").EnumerateArray().Single(p => p.GetProperty("name").GetString() == "fonte");
            check(fonte.GetProperty("schema").GetProperty("enum").GetArrayLength() == 2 &&
                operation.GetProperty("description").GetString()!.Contains("nao devem ser somados"), "Recebimentos: fontes e limite de conciliacao no Swagger.");
        }
        var properties = document.GetProperty("components").GetProperty("schemas").GetProperty("ContaReceberRecebimento").GetProperty("properties");
        check(properties.GetProperty("desconto").GetProperty("nullable").GetBoolean() &&
            properties.GetProperty("seqRegistro").GetProperty("format").GetString() == "int64", "Recebimentos: tipos e nulos no contrato.");
    }
}
