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

internal static class ContasReceberChecks
{
    internal static async Task RunAsync(Action<bool, string> check, Action<Action, string> invalid)
    {
        ContasReceberQuery Cliente(string situacao = "todos") => new() { CodCli = 445717, Situacao = situacao };
        var cases = new Dictionary<string, ContasReceberQuery>
        {
            ["todos"] = Cliente(), ["pagos"] = Cliente("pagos"), ["abertos"] = Cliente("abertos"),
            ["forma"] = new() { CodCli = 445717, CodFormaPgt = 907 },
            ["loja"] = new() { CodCli = 445717, Loja = 2 },
            ["historico"] = new() { CodCli = 445717, DataInicio = new(1990, 1, 1), DataFim = new(2026, 12, 31) },
            ["baixa"] = new() { CodCli = 445717, TipoData = "baixa", DataInicio = new(2026, 11, 13), DataFim = new(2026, 11, 13) },
            ["geral"] = new() { TipoData = "pedido", DataInicio = new(2026, 11, 13), DataFim = new(2026, 11, 13) },
            ["sem-resultados"] = new() { CodCli = 999999 }
        };
        var exported = new Dictionary<string, object>();
        foreach (var (name, query) in cases)
        {
            var titulos = ContasReceberSql.Titulos(query);
            var resumo = ContasReceberSql.Resumo(query);
            foreach (var plan in new[] { titulos, resumo })
            foreach (var parser in new TSqlParser[] { new TSql90Parser(true), new TSql100Parser(true) })
            {
                parser.Parse(new StringReader(plan.Sql), out var errors);
                check(errors.Count == 0, "CReceber: SQL compativel: " + string.Join("; ", errors.Select(e => e.Message)));
            }
            exported[name] = new
            {
                titulos = titulos.Sql, resumo = resumo.Sql,
                parameters = titulos.Parameters.ToDictionary(p => p.ParameterName, p => p.Value)
            };
        }
        var output = Path.Combine(HttpSmoke.Root, "build-check", "contas-receber-planos.json");
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        await File.WriteAllTextAsync(output, JsonSerializer.Serialize(exported));

        foreach (var query in new ContasReceberQuery[]
        {
            new(), new() { Loja = 1 }, new() { CodCli = 0 }, new() { CodCli = 445717, Loja = -1 },
            new() { CodCli = 445717, CodFormaPgt = -1 }, new() { CodCli = 445717, TipoData = "baixa; DROP TABLE x" },
            new() { CodCli = 445717, Situacao = "Pago=1" }, new() { CodCli = 445717, Situacao = "" },
            new() { CodCli = 445717, DataInicio = new(2026, 1, 1) },
            new() { CodCli = 445717, DataInicio = new(2026, 2, 1), DataFim = new(2026, 1, 1) },
            new() { CodCli = 445717, DataInicio = DateTime.MinValue, DataFim = new(2026, 1, 1) },
            new() { CodCli = 445717, DataInicio = new(2026, 1, 1), DataFim = DateTime.MaxValue },
            new() { DataInicio = new(2026, 1, 1), DataFim = new(2026, 5, 1) }
        })
        {
            invalid(() => ContasReceberSql.Titulos(query), "CReceber: filtro invalido aceito.");
            invalid(() => ContasReceberSql.Resumo(query), "CReceber: resumo aceitou filtro invalido.");
        }
        // O mesmo limite geral permite exatamente 120 dias, mas nao limita um cliente.
        check(ContasReceberSql.Titulos(new() { DataInicio = new(2026, 1, 1), DataFim = new(2026, 4, 30) }).Parameters.Count == 2,
            "CReceber: 120 dias inclusivos devem ser aceitos sem cliente.");
        using var table = new DataTable();
        foreach (var name in new[] { "CodCli", "Pedido", "Parcela", "NParcelas", "Loja", "Valor", "DtVencimento", "DtPedido", "Pago", "DtBaixa", "CodFormaPgt", "FormaPagamento", "Seq" })
            table.Columns.Add(name, typeof(object));
        var date = new DateTime(2000, 1, 1, 15, 30, 0, DateTimeKind.Utc);
        table.Rows.Add(445717, DBNull.Value, 1, 2, 1, 12.3456m, date, date, false, DBNull.Value, DBNull.Value, DBNull.Value, 123L);
        using var reader = table.CreateDataReader(); reader.Read();
        var row = ContasReceberReader.Titulo(reader);
        check(row is { Seq: 123L, Pago: false, Valor: 12.3456m, Pedido: null, DtBaixa: null, CodFormaPgt: null, FormaPagamento: null } && row.DtVencimento!.Value.Kind == DateTimeKind.Unspecified,
            "CReceber: mapear false, nulos, precisao e datas sem UTC.");
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(row, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        check(json.RootElement.GetProperty("pago").ValueKind == JsonValueKind.False && json.RootElement.GetProperty("dtBaixa").ValueKind == JsonValueKind.Null,
            "CReceber: JSON preserva false e null.");

        using var totals = new DataTable();
        foreach (var name in new[] { "QtdTitulos", "QtdPagos", "QtdEmAberto", "QtdTitulosSemValor", "ValorNominalTotal", "ValorNominalPago", "ValorNominalEmAberto", "PrimeiroVencimento", "UltimoVencimento", "UltimaBaixa" })
            totals.Columns.Add(name, typeof(object));
        totals.Rows.Add(7, 5, 2, 1, 180.625m, 160.625m, 20m, date, date, DBNull.Value);
        using var totalsReader = totals.CreateDataReader(); totalsReader.Read();
        var summary = ContasReceberReader.Resumo(totalsReader);
        check(summary is { QtdTitulos: 7, QtdPagos: 5, QtdEmAberto: 2, QtdTitulosSemValor: 1,
                ValorNominalTotal: 180.625m, ValorNominalPago: 160.625m, ValorNominalEmAberto: 20m, UltimaBaixa: null } &&
            summary.PrimeiroVencimento!.Value.Kind == DateTimeKind.Unspecified,
            "CReceber: resumo preserva contagens, decimais e datas nulas sem converter para UTC.");

        var controller = new ContasReceberController(new ConnectionStringProvider(null), NullLogger<ContasReceberController>.Instance);
        check(await controller.Titulos(new()) is BadRequestObjectResult, "CReceber: validar escopo antes do banco.");
        check(await controller.Resumo(Cliente()) is ObjectResult { StatusCode: 503 }, "CReceber: banco ausente nao pode virar resumo zerado.");
        using var canceled = new CancellationTokenSource(); canceled.Cancel();
        check(await controller.Titulos(Cliente(), canceled.Token) is EmptyResult, "CReceber: cancelamento nao vira erro.");
        controller.ControllerContext = new() { HttpContext = new DefaultHttpContext() };
        controller.Request.QueryString = new QueryString("?page=1");
        check(await controller.Titulos(Cliente()) is BadRequestObjectResult, "CReceber: nao ignorar paginacao.");
    }

    internal static async Task HttpAsync(HttpClient client, Action<bool, string> check)
    {
        using var anonymous = new HttpClient { BaseAddress = client.BaseAddress, Timeout = client.Timeout };
        foreach (var root in new[] { "contas-receber", "contasreceber" })
        foreach (var action in new[] { "titulos", "resumo" })
        {
            var route = $"/api/{root}/{action}";
            using (var unauthorized = await anonymous.GetAsync(route + "?codCli=445717"))
                check(unauthorized.StatusCode == HttpStatusCode.Unauthorized, "CReceber: X-API-Key deve ser obrigatoria.");
            foreach (var filter in new[] { "codCli=445717", "codCli=445717&situacao=pagos", "codCli=445717&situacao=abertos&codFormaPgt=907&loja=1", "codCli=445717&dataInicio=1990-01-01&dataFim=2026-12-31" })
            {
                using var response = await client.GetAsync(route + "?" + filter);
                check(response.StatusCode == HttpStatusCode.ServiceUnavailable, "CReceber: rota/filtros validos nao registrados: " + route);
            }
            foreach (var filter in new[] { "", "loja=1", "codCli=0", "codCli=abc", "codCli=445717&situacao=", "codCli=445717&situacao=incorreta", "codCli=445717&tipoData=", "codCli=445717&dataInicio=2026-01-01", "codCli=445717&page=1", "codCli=445717&pageSize=10", "dataInicio=2026-01-01&dataFim=2026-05-01" })
            {
                using var response = await client.GetAsync(route + "?" + filter);
                check(response.StatusCode == HttpStatusCode.BadRequest, "CReceber: validacao HTTP incorreta: " + route + "?" + filter);
            }
        }
    }

    internal static void OpenApi(JsonElement document, Action<bool, string> check)
    {
        foreach (var root in new[] { "contas-receber", "contasreceber" })
        foreach (var action in new[] { "titulos", "resumo" })
        {
            var operation = document.GetProperty("paths").GetProperty($"/api/{root}/{action}").GetProperty("get");
            var parameters = operation.GetProperty("parameters").EnumerateArray().ToArray();
            check(parameters.Any(p => p.GetProperty("name").GetString() == "codCli"), "CReceber: Swagger deve mostrar codCli.");
            check(parameters.Single(p => p.GetProperty("name").GetString() == "situacao").GetProperty("schema").GetProperty("default").GetString() == "todos",
                "CReceber: Swagger deve documentar situacao padrao.");
            var schema = operation.GetProperty("responses").GetProperty("200").GetProperty("content").GetProperty("application/json").GetProperty("schema");
            check(action == "titulos" ? schema.GetProperty("type").GetString() == "array" : schema.GetProperty("$ref").GetString()!.EndsWith("/ContasReceberResumo"),
                "CReceber: schema de lista/resumo incorreto.");
        }
    }
}
