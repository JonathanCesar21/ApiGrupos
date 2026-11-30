using System.Data;
using System.Text.Json;
using ApiGrupos.Controllers;
using ApiGrupos.Models;
using ApiGrupos.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.SqlServer.TransactSql.ScriptDom;

internal static class PagarChecks
{
    internal static async Task RunAsync(Action<bool, string> check, Action<Action, string> invalid)
    {
        var inicio = new DateTime(2026, 11, 1);
        var fim = new DateTime(2026, 11, 30);
        var contas = DashboardSql.ContasPagar(new());
        var previsoes = DashboardSql.PrevisoesPagar(new());
        foreach (var original in new[] { await PagarSqlIntegration.Original(true, inicio, fim), await PagarSqlIntegration.Original(false, inicio, fim) })
        foreach (var parser in new TSqlParser[] { new TSql90Parser(true), new TSql100Parser(true) })
        {
            parser.Parse(new StringReader(original.Sql), out var errors);
            check(errors.Count == 0, "Pagar: SQLs originais com aliases externos e filtros devem ser validos.");
        }
        check(contas.Parameters.Count == 0 && previsoes.Parameters.Count == 0, "Pagar: nenhuma restricao automatica de periodo, loja, pagamento ou tipo.");
        check(contas.Sql.Contains("c.Vencimento >= '20170101'") && previsoes.Sql.Contains("ip.Vencimento >= '20230101'"), "Pagar: cortes historicos independentes de idioma.");
        foreach (var plan in new[] { contas, previsoes,
            DashboardSql.ContasPagar(new() { CodGrupoCentroCusto = 3, Pago = "true", TipoData = "cadastro", DataInicio = inicio, DataFim = fim }),
            DashboardSql.PrevisoesPagar(new() { CodGrupoCentroCusto = "G02", Tipo = "false", TipoData = "cadastro", DataInicio = inicio, DataFim = fim }) })
            check(plan.Sql.Contains("AND LOWER(gcc.Nome) = 'fornecedores'") && !plan.Sql.Contains(" OR "), "Seguranca: ambas as fontes sao restritas a fornecedores, inclusive com filtros de outro grupo/cadastro/pago/tipo.");
        check(contas.Sql.Split("INNER JOIN").Length == 5 && previsoes.Sql.Split("INNER JOIN").Length == 3 &&
            !contas.Sql.Contains("LEFT JOIN") && !previsoes.Sql.Contains("Fornecedor f"), "Pagar: mesmos JOINs do Power BI.");
        foreach (var plan in new[] { contas, previsoes })
            check(!plan.Sql.Contains("DISTINCT") && !plan.Sql.Contains("GROUP BY") && !plan.Sql.Contains("TOP ") && !plan.Sql.Contains("Pago ="), "Pagar: detalhe completo, sem agrupamento, truncamento ou filtro presumido.");
        var filtros = DashboardSql.ContasPagar(new() { DataInicio = inicio, DataFim = fim, Loja = 1, CodFornecedor = 10, CodCentroCusto = 20, CodGrupoCentroCusto = 30, CodFormaPagamento = 2 });
        check(filtros.Sql.Contains("c.Vencimento >= @DataInicio AND c.Vencimento < @DataFimExclusivo") &&
            filtros.Parameters.Single(p => p.ParameterName == "@DataFimExclusivo").Value.Equals(fim.AddDays(1)), "Pagar: inclui horario do ultimo dia com limite exclusivo.");
        check(filtros.Parameters.Count == 7 && filtros.Parameters.Where(p => !p.ParameterName.StartsWith("@Data")).All(p => p.SqlDbType == SqlDbType.Int), "Pagar: todos os filtros de codigo usam parametros inteiros tipados.");
        foreach (var pago in new[] { "true", "false" })
        {
            var plan = DashboardSql.ContasPagar(new() { Pago = pago });
            check(plan.Sql.Contains("c.Pago = @Pago") && plan.Parameters.Single().SqlDbType == SqlDbType.Bit &&
                plan.Parameters.Single().Value.Equals(pago == "true"), "Pagar: bool exato parametrizado.");
        }
        check(DashboardSql.ContasPagar(new() { Pago = "nulo" }).Sql.Contains("c.Pago IS NULL"), "Pagar: null nao e false.");
        foreach (var tipo in new[] { "true", "false" })
        {
            var plan = DashboardSql.PrevisoesPagar(new() { Tipo = tipo });
            check(plan.Parameters.Single(p => p.ParameterName == "@Tipo").Value.Equals(tipo) &&
                plan.Parameters.Single(p => p.ParameterName == "@TipoBit").Value.Equals(tipo == "true" ? "1" : "0"), "Pagar: filtro tipo usa as mesmas equivalencias do retorno.");
            foreach (var parser in new TSqlParser[] { new TSql90Parser(true), new TSql100Parser(true) })
            {
                parser.Parse(new StringReader(plan.Sql), out var errors);
                check(errors.Count == 0, "Pagar: SQL filtrado compativel com parsers 2005/2008.");
            }
        }
        var cadastro = DashboardSql.ContasPagar(new() { DataInicio = inicio, DataFim = fim, TipoData = "cadastro" });
        var dtCadastro = DashboardSql.PrevisoesPagar(new() { DataInicio = inicio, DataFim = fim, TipoData = "cadastro" });
        check(cadastro.Sql.Contains("c.Cadastro >= @DataInicio") && cadastro.Sql.Contains("c.Vencimento >= '20170101'") &&
            dtCadastro.Sql.Contains("ip.DtCadastro >= @DataInicio") && dtCadastro.Sql.Contains("ip.Vencimento >= '20230101'"), "Pagar: cadastro nao substitui os cortes de vencimento.");
        check(DashboardSql.ContasPagar(new() { DataInicio = new(2017, 1, 1), DataFim = fim }).Parameters.Count == 2 &&
            DashboardSql.PrevisoesPagar(new() { DataInicio = new(2023, 1, 1), DataFim = fim }).Parameters.Count == 2, "Pagar: periodo nao recebe limite de 120 dias nem corte movel.");
        var injection = "G01'; DROP TABLE CPagar;--";
        var text = DashboardSql.PrevisoesPagar(new() { CodCentroCusto = "001", CodGrupoCentroCusto = injection, CodFornecedor = 10, Loja = 1 });
        check(!text.Sql.Contains(injection) && text.Parameters.Single(p => p.ParameterName == "@CodCentroCusto").Value.Equals("001") &&
            text.Parameters.Single(p => p.ParameterName == "@CodGrupoCentroCusto").Value.Equals(injection), "Pagar: codigo textual parametrizado, preserva zeros e letras.");
        invalid(() => DashboardSql.ContasPagar(new() { Pago = "aberto" }), "Pagar: enum pago invalido.");
        invalid(() => DashboardSql.PrevisoesPagar(new() { Tipo = "nulo" }), "Pagar: enum tipo invalido.");
        invalid(() => DashboardSql.PrevisoesPagar(new() { TipoData = "vencimento;SELECT 1" }), "Pagar: tipoData usa lista fixa.");
        invalid(() => DashboardSql.ContasPagar(new() { CodCentroCusto = -1 }), "Pagar: codigo negativo.");
        invalid(() => DashboardSql.PrevisoesPagar(new() { CodGrupoCentroCusto = " " }), "Pagar: codigo textual vazio.");
        invalid(() => DashboardSql.ContasPagar(new() { DataInicio = inicio }), "Pagar: periodo parcial invalido.");
        invalid(() => DashboardSql.PrevisoesPagar(new() { DataInicio = fim, DataFim = inicio }), "Pagar: periodo invertido.");
        invalid(() => DashboardSql.ContasPagar(new() { DataInicio = inicio, DataFim = DateTime.MaxValue }), "Pagar: limite de data sem overflow.");
        invalid(() => DashboardSql.PrevisoesPagar(new() { DataInicio = DateTime.MinValue, DataFim = fim }), "Pagar: data fora do datetime SQL.");

        foreach (var pago in new bool?[] { true, false, null })
        {
            var row = Row<DashboardContaPagar>(("Pago", pago), ("Valor", 100.123456m), ("ValorPago", 120.987654m), ("Vencimento", fim.AddHours(23)), ("Cadastro", inicio.AddHours(9)), ("Operador", null));
            check(row.Pago == pago && row.Valor - row.ValorPago == -20.864198m && row.Vencimento == DateOnly.FromDateTime(fim) && row.Cadastro == DateOnly.FromDateTime(inicio), "Pagar: bool nullable, precisao e residual negativo; datas do Power Query.");
            using var json = JsonDocument.Parse(JsonSerializer.Serialize(row, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
            check(json.RootElement.GetProperty("vencimento").GetString() == "2026-11-30" && json.RootElement.GetProperty("operador").ValueKind == JsonValueKind.Null, "Pagar: data sem horario e nulos no JSON.");
        }
        check(Row<DashboardContaPagar>(("Valor", null), ("ValorPago", null)).Valor is null, "Pagar: valor null nao vira zero.");
        foreach (var (value, expected) in new (object?, string?)[] { (true, "true"), (false, "false"), (1, "true"), (0, "false"), ("TRUE", "true"), ("false", "false"), ("1", "true"), ("0", "false"), (null, null) })
        {
            var row = Row<DashboardPrevisaoPagar>(("Tipo", value), ("CodCentroCusto", "001"), ("CodGrupoCentroCusto", "G01"), ("Vencimento", fim.AddHours(23)), ("DtCadastro", inicio.AddHours(9)));
            check(row.Tipo == expected && row.CodCentroCusto == "001" && row.CodGrupoCentroCusto == "G01" && row.Vencimento!.Value.Hour == 23 && row.DtCadastro!.Value.Kind == DateTimeKind.Unspecified, "Pagar: equivalencias explicitas, textos e horarios originais.");
        }
        foreach (var value in new object[] { "qualquer texto", 2, -1, "" })
        {
            var failed = false;
            try { Row<DashboardPrevisaoPagar>(("Tipo", value)); } catch (InvalidOperationException) { failed = true; }
            check(failed, "Pagar: tipo inesperado falha, nunca vira true.");
        }
        var controller = new DashboardController(new ConnectionStringProvider(null), NullLogger<DashboardController>.Instance);
        check(await controller.ContasPagar(new()) is ObjectResult { StatusCode: 503 } && await controller.PrevisoesPagar(new()) is ObjectResult { StatusCode: 503 }, "Pagar: sem banco retorna erro explicito, nunca [].");
        check(await controller.ContasPagar(new() { Pago = "nao" }) is BadRequestObjectResult, "Pagar: filtro invalido retorna 400 antes de conectar.");
        using var canceled = new CancellationTokenSource(); canceled.Cancel();
        check(await controller.PrevisoesPagar(new(), canceled.Token) is EmptyResult, "Pagar: cancelamento preservado.");
        controller.ControllerContext = new() { HttpContext = new DefaultHttpContext() };
        controller.Request.QueryString = new QueryString("?pageSize=1");
        check(await controller.ContasPagar(new()) is BadRequestObjectResult && await controller.PrevisoesPagar(new()) is BadRequestObjectResult, "Pagar: paginacao sempre rejeitada.");
    }

    private static T Row<T>(params (string Name, object? Value)[] columns) where T : new()
    {
        var table = new DataTable();
        foreach (var column in columns) table.Columns.Add(column.Name, typeof(object));
        table.Rows.Add(columns.Select(c => c.Value ?? DBNull.Value).ToArray());
        using var reader = table.CreateDataReader(); reader.Read();
        return DashboardReader.Read<T>(reader);
    }
}
