using System.Net;
using System.Reflection;
using System.Text.Json;
using ApiGrupos.Controllers;
using ApiGrupos.Services;
using Microsoft.SqlServer.TransactSql.ScriptDom;

internal static class TerceirosEnvioChecks
{
    internal static async Task RunAsync(Action<bool, string> check)
    {
        var controller = typeof(ContasReceberTerceirosController);
        var filterType = controller.GetNestedType("TerceirosFiltros", BindingFlags.NonPublic)!;
        var filtros = Activator.CreateInstance(filterType, nonPublic: true)!;
        var build = controller.GetMethod("BuildWhere", BindingFlags.NonPublic | BindingFlags.Static)!;
        var plans = new Dictionary<string, object>();
        foreach (var (name, enviado, status, aberto) in new (string, bool?, int, bool)[]
        {
            ("todos", null, 0, false), ("enviados", true, 0, false), ("sem-envio", false, 0, false),
            ("enviados-abertos", true, 0, true), ("acordos", null, 1, false), ("acordos-enviados", true, 1, false)
        })
        {
            var where = (string)build.Invoke(null, [filtros, 10, 11, null, status, aberto, enviado])!;
            var sql = "SELECT c.Seq, c.Codcli, c.Valor FROM CReceberCob c " + where;
            foreach (var parser in new TSqlParser[] { new TSql90Parser(true), new TSql100Parser(true) })
            {
                parser.Parse(new StringReader(sql), out var errors);
                check(errors.Count == 0, "Terceiros: sintaxe de envio compativel com SQL legado.");
            }
            check(enviado is null ? !where.Contains("DtEnvio") : where.Contains(enviado.Value ? "c.DtEnvio IS NOT NULL" : "c.DtEnvio IS NULL"),
                "Terceiros: filtro opcional deve distinguir data preenchida, nula e ausencia de filtro.");
            plans[name] = new { sql, parameters = new { CodCli = 10, Loja = 11, Status = status } };
        }
        foreach (var (name, enviado) in new (string, bool?)[] { ("dashboard-todos", null), ("dashboard-enviados", true), ("dashboard-sem-envio", false) })
        {
            var plan = DashboardSql.Terceiros(new() { Loja = 11, Status = 0, Enviado = enviado, DataInicio = new(2026, 12, 1), DataFim = new(2026, 12, 17) });
            check(enviado is null ? !plan.Sql.Contains("DtEnvio") : plan.Sql.Contains(enviado.Value ? "cr.DtEnvio IS NOT NULL" : "cr.DtEnvio IS NULL"),
                "Dashboard: enviado omitido deve preservar o universo original.");
            plans[name] = new { sql = plan.Sql, parameters = plan.Parameters.ToDictionary(p => p.ParameterName.TrimStart('@'), p => p.Value) };
        }
        await File.WriteAllTextAsync(Path.Combine(HttpSmoke.Root, "build-check", "terceiros-envio-planos.json"), JsonSerializer.Serialize(plans));
    }

    internal static async Task HttpAsync(HttpClient client, Action<bool, string> check)
    {
        foreach (var root in new[] { "contas-receber-terceiros", "contasreceberterceiros" })
        foreach (var action in new[] { "titulos", "clientes-resumo" })
        {
            var route = $"/api/{root}/{action}?codCli=10&status=0&somenteEmAberto=false";
            foreach (var enviado in new[] { "", "&enviado=true", "&enviado=false" })
            {
                using var response = await client.GetAsync(route + enviado);
                check(response.StatusCode == HttpStatusCode.ServiceUnavailable, "Terceiros: enviado opcional deve ser aceito nas duas consultas e aliases.");
            }
            using var invalid = await client.GetAsync(route + "&enviado=incorreto");
            check(invalid.StatusCode == HttpStatusCode.BadRequest, "Terceiros: enviado invalido nao pode ser ignorado.");
        }
        foreach (var enviado in new[] { "true", "false" })
        {
            using var response = await client.GetAsync("/api/dashboard/terceiros?loja=11&status=0&dataInicio=2026-12-01&dataFim=2026-12-17&enviado=" + enviado);
            check(response.StatusCode == HttpStatusCode.ServiceUnavailable, "Dashboard: enviado deve ser aceito.");
        }
    }

    internal static void OpenApi(JsonElement document, Action<bool, string> check)
    {
        foreach (var root in new[] { "contas-receber-terceiros", "contasreceberterceiros" })
        foreach (var action in new[] { "titulos", "clientes-resumo" })
        {
            var op = document.GetProperty("paths").GetProperty($"/api/{root}/{action}").GetProperty("get");
            var parameter = op.GetProperty("parameters").EnumerateArray().Single(p => p.GetProperty("name").GetString() == "enviado");
            check(parameter.GetProperty("schema").GetProperty("type").GetString() == "boolean" &&
                parameter.GetProperty("description").GetString()!.Contains("DtEnvio IS NOT NULL"), "Terceiros: significado de enviado deve constar no Swagger.");
        }
    }
}
