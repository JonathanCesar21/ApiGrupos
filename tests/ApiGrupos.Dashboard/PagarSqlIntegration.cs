using System.Data;
using System.Text.Json;
using System.Text.RegularExpressions;
using ApiGrupos.Models;
using ApiGrupos.Services;
using Microsoft.Data.SqlClient;

internal static class PagarSqlIntegration
{
    internal static async Task RunAsync(SqlConnection connection, Action<bool, string> check)
    {
        await using (var audit = new SqlCommand(await File.ReadAllTextAsync(Path.Combine(HttpSmoke.Root, "scripts", "conferir-contas-pagar.sql")), connection) { CommandTimeout = 60 })
        await using (var reader = await audit.ExecuteReaderAsync())
        {
            do
            {
                while (await reader.ReadAsync())
                    Console.WriteLine(string.Join(" | ", Enumerable.Range(0, reader.FieldCount).Select(i => reader.IsDBNull(i) ? "NULL" : Convert.ToString(reader.GetValue(i)))));
            } while (await reader.NextResultAsync());
        }
        foreach (var plan in new[] { DashboardSql.ContasPagar(new()), DashboardSql.PrevisoesPagar(new()) })
        {
            await using var command = new SqlCommand(plan.Sql, connection) { CommandTimeout = 60 };
            await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SchemaOnly);
            foreach (var column in reader.GetColumnSchema())
            {
                Console.WriteLine($"Pagar esquema: {column.ColumnName}; {column.DataTypeName}; precisao={column.NumericPrecision}; escala={column.NumericScale}; nulo={column.AllowDBNull}.");
                if (column.ColumnName is "Valor" or "ValorPago")
                    check(column.DataType == typeof(decimal) && column.NumericPrecision <= 28, "Pagar: confirmar capacidade decimal .NET para a precisao/escala SQL antes da homologacao.");
                if (column.ColumnName == "Pago") check(column.DataType == typeof(bool), "Pagar: confirmar que CPagar.Pago e bit; ajustar mapeamento se o ERP diferir.");
            }
        }

        var inicio = new DateTime(2026, 11, 1);
        var fim = new DateTime(2026, 11, 30);
        async Task<List<T>> Query<T>(DashboardCommand plan, bool temporary) where T : new()
        {
            var sql = plan.Sql;
            if (temporary)
                foreach (var table in new[] { "CPagar", "ItemPrevisao", "CentroCusto", "GrupoCentroCusto", "Fornecedor", "FormaPG" })
                    sql = Regex.Replace(sql, $@"(?<![#\w]){table}\b", "#" + table, RegexOptions.IgnoreCase);
            await using var command = new SqlCommand(sql, connection) { CommandTimeout = 60 };
            command.Parameters.AddRange(plan.Parameters.Select(p => (SqlParameter)((ICloneable)p).Clone()).ToArray());
            await using var reader = await command.ExecuteReaderAsync();
            var rows = new List<T>();
            while (await reader.ReadAsync()) rows.Add(DashboardReader.Read<T>(reader));
            return rows;
        }
        async Task Compare(bool temporary)
        {
            // Executar numa fotografia estavel para evitar divergencias por alteracoes
            // concorrentes do ERP. As copias originais recebem apenas aliases externos e filtros.
            var contas = await Query<DashboardContaPagar>(DashboardSql.ContasPagar(new() { DataInicio = inicio, DataFim = fim, Loja = 1 }), temporary);
            var original = await Query<DashboardContaPagar>(await Original(true, inicio, fim), temporary);
            check(EqualRows(contas, original), "Pagar SQL: todas as linhas/campos de Despesas devem coincidir com o original.");
            check(contas.Count == original.Count && contas.Sum(x => x.Valor) == original.Sum(x => x.Valor) &&
                contas.Sum(x => x.ValorPago) == original.Sum(x => x.ValorPago) &&
                contas.Sum(x => x.Valor) - contas.Sum(x => x.ValorPago) == original.Sum(x => x.Valor) - original.Sum(x => x.ValorPago), "Pagar SQL: quantidade, SUM(Valor), SUM(Vlpago) e residual coincidem.");
            var previsoes = await Query<DashboardPrevisaoPagar>(DashboardSql.PrevisoesPagar(new() { DataInicio = inicio, DataFim = fim, Loja = 1 }), temporary);
            var originalPrevisoes = await Query<DashboardPrevisaoPagar>(await Original(false, inicio, fim), temporary);
            check(EqualRows(previsoes, originalPrevisoes), "Pagar SQL: todas as linhas/campos de Previsoes Pagar devem coincidir com o original.");
            foreach (var tipo in new string?[] { "true", "false", null })
                check(previsoes.Where(x => x.Tipo == tipo).Sum(x => x.Valor) == originalPrevisoes.Where(x => x.Tipo == tipo).Sum(x => x.Valor), "Pagar SQL: soma das previsoes por tipo, inclusive nulo, coincide.");
            Console.WriteLine($"PASS: Pagar comparado com SQLs originais; fonte={(temporary ? "fixtures" : "ERP")}; despesas={contas.Count}; previsoes={previsoes.Count}.");
        }

        await Compare(temporary: false);

        await using (var setup = new SqlCommand(await File.ReadAllTextAsync(Path.Combine(HttpSmoke.Root, "tests", "ApiGrupos.Dashboard", "pagar-fixtures.sql")), connection)) await setup.ExecuteNonQueryAsync();
        await Compare(temporary: true);
        var contasFixture = await Query<DashboardContaPagar>(DashboardSql.ContasPagar(new() { DataInicio = inicio, DataFim = fim, Loja = 1 }), true);
        check(contasFixture.Count == 3 && contasFixture.Sum(x => x.Valor) == 150.123456m && contasFixture.Sum(x => x.ValorPago) == 140.987654m, "Pagar fixture: fim com horario, nulos, precisao e INNER JOIN excluem orfaos.");
        foreach (var pago in new[] { "true", "false", "nulo" })
        {
            var rows = await Query<DashboardContaPagar>(DashboardSql.ContasPagar(new() { DataInicio = inicio, DataFim = fim, Loja = 1, Pago = pago }), true);
            check(rows.Count == 1 && rows[0].Pago == (pago == "nulo" ? null : pago == "true"), "Pagar fixture: true, false e null sao filtros distintos.");
        }
        var cadastro = await Query<DashboardContaPagar>(DashboardSql.ContasPagar(new() { DataInicio = inicio, DataFim = fim, Loja = 1, TipoData = "cadastro" }), true);
        check(cadastro.Count == 5 && cadastro.All(x => x.Vencimento >= new DateOnly(2017, 1, 1)), "Pagar fixture: cadastro preserva corte historico e nao corta vencimentos futuros.");
        var codigos = await Query<DashboardContaPagar>(DashboardSql.ContasPagar(new() { DataInicio = inicio, DataFim = fim, Loja = 1, CodFornecedor = 1, CodCentroCusto = 1, CodGrupoCentroCusto = 2, CodFormaPagamento = 1 }), true);
        check(codigos.Count == 3, "Pagar fixture: todos os filtros de codigo.");
        check((await Query<DashboardContaPagar>(DashboardSql.ContasPagar(new() { CodGrupoCentroCusto = 3 }), true)).Count == 0 &&
            (await Query<DashboardPrevisaoPagar>(DashboardSql.PrevisoesPagar(new() { CodGrupoCentroCusto = "G02" }), true)).Count == 0,
            "Seguranca: pedir explicitamente grupos nao permitidos nao amplia o acesso.");
        check(contasFixture.All(x => string.Equals(x.GrupoCentroCusto, "fornecedores", StringComparison.OrdinalIgnoreCase)),
            "Seguranca: nenhuma despesa fora do grupo fornecedores deve ser retornada.");
        foreach (var tipo in new[] { "true", "false" })
        {
            var rows = await Query<DashboardPrevisaoPagar>(DashboardSql.PrevisoesPagar(new() { DataInicio = inicio, DataFim = fim, Loja = 1, Tipo = tipo }), true);
            check(rows.Count == 2 && rows.All(x => x.Tipo == tipo), "Pagar fixture: filtro tipo retorna booleanos textuais e 0/1 equivalentes.");
        }
        var textuais = await Query<DashboardPrevisaoPagar>(DashboardSql.PrevisoesPagar(new() { DataInicio = inicio, DataFim = fim, Loja = 1, CodCentroCusto = "001", CodGrupoCentroCusto = "G01", CodFornecedor = 1 }), true);
        check(textuais.Count == 3 && textuais.All(x => x.CodCentroCusto == "001") && textuais.Any(x => x.Vencimento!.Value.Hour == 23), "Pagar fixture: filtros textuais preservam zeros e ultimo dia com horario.");
        var previsoesCadastro = await Query<DashboardPrevisaoPagar>(DashboardSql.PrevisoesPagar(new() { DataInicio = inicio, DataFim = fim, Loja = 1, TipoData = "cadastro" }), true);
        check(previsoesCadastro.Count == 6 && previsoesCadastro.All(x => x.Vencimento >= new DateTime(2023, 1, 1)), "Pagar fixture: DtCadastro, corte de 2023 e horario original.");
        check((await Query<DashboardContaPagar>(DashboardSql.ContasPagar(new() { Loja = 999 }), true)).Count == 0 &&
            (await Query<DashboardPrevisaoPagar>(DashboardSql.PrevisoesPagar(new() { Loja = 999 }), true)).Count == 0, "Pagar fixture: sem resultados retorna colecao vazia.");
        // Multiplicidade legitima dos JOINs deve permanecer, sem DISTINCT.
        await using (var duplicate = new SqlCommand("INSERT INTO #CentroCusto SELECT '1', 'Financeiro';", connection)) await duplicate.ExecuteNonQueryAsync();
        var multiplicidade = await Query<DashboardContaPagar>(DashboardSql.ContasPagar(new() { DataInicio = inicio, DataFim = fim, Loja = 1 }), true);
        check(multiplicidade.Count == 6, "Pagar fixture: multiplicidade dos JOINs preservada.");
    }

    private static bool EqualRows<T>(List<T> left, List<T> right) =>
        left.Select(x => JsonSerializer.Serialize(x)).Order(StringComparer.Ordinal)
            .SequenceEqual(right.Select(x => JsonSerializer.Serialize(x)).Order(StringComparer.Ordinal));

    internal static async Task<DashboardCommand> Original(bool contas, DateTime inicio, DateTime fim)
    {
        var name = contas ? "01_despesas_original.sql" : "02_previsoes_pagar_original.sql";
        var source = await File.ReadAllTextAsync(Path.Combine(HttpSmoke.Root, "tests", "ApiGrupos.Dashboard", "originais", name));
        // Copias anexadas permanecem intactas; apenas normaliza o literal da execucao.
        source = source.Replace("'01-01-2017'", "'20170101'").Replace("'01-01-2023'", "'20230101'");
        var fields = contas
            ? "pb.Vencimento, pb.codCentroCusto, pb.GrupoCentroCusto, pb.CentroCusto, pb.FormaPagto AS CodFormaPagamento, pb.Forma AS FormaPagamento, pb.CodGrupo AS CodGrupoCentroCusto, pb.Valor, pb.Vlpago AS ValorPago, pb.Operador, pb.Cadastro, pb.Loja, pb.CodFor AS CodFornecedor, pb.Fornecedor, pb.Observacao, pb.Pago"
            : "pb.Vencimento, pb.Valor, pb.Loja, pb.tipo AS Tipo, pb.CodFor AS CodFornecedor, pb.CodGrupoCentroCusto, pb.CodCentroCusto, pb.DtCadastro, pb.GrupoCentorCusto AS GrupoCentroCusto, pb.CentroCusto";
        var grupo = contas ? "pb.GrupoCentroCusto" : "pb.GrupoCentorCusto";
        var plan = new DashboardCommand($"SELECT {fields} FROM (\n{source}\n) pb WHERE pb.Vencimento >= @DataInicio AND pb.Vencimento < @DataFimExclusivo AND pb.Loja = @Loja AND LOWER({grupo}) = 'fornecedores'");
        plan.Add("@DataInicio", SqlDbType.DateTime, inicio);
        plan.Add("@DataFimExclusivo", SqlDbType.DateTime, fim.AddDays(1));
        plan.Add("@Loja", SqlDbType.Int, 1);
        return plan;
    }
}
