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

internal static class RhChecks
{
    public static async Task RunAsync(Action<bool, string> check, Action<Action, string> invalid)
    {
        var referencia = new DateOnly(2026, 12, 23);
        var inicio = new DateOnly(2026, 12, 1);
        var fim = new DateOnly(2026, 12, 31);
        var movimentacoes = new RhMovimentacoesQuery { DataInicio = inicio, DataFim = fim };
        var nome = "O'BRIEN%_[~";
        var filtro = RhSql.Funcionarios(new() { Codigo = 42, Loja = 5, CodCargo = 4305, Nome = nome, Situacao = "ativos" });
        check(!filtro.Sql.Contains(nome) && filtro.Parameters.Single(p => p.ParameterName == "@Nome").Value.Equals("%O'BRIEN~%~_~[~~%"),
            "RH: busca parametrizada deve tratar caracteres de LIKE como texto literal.");
        check(filtro.Parameters.Count == 4 && filtro.Parameters.Where(p => p.ParameterName != "@Nome").All(p => p.SqlDbType == SqlDbType.Int),
            "RH: codigo, loja e cargo devem usar parametros inteiros.");
        check(filtro.Sql.Contains("c.CPF AS Cpf") && filtro.Sql.Contains("LEFT JOIN Clientes c ON f.codcli = c.Codigo"),
            "RH: CPF deve vir do cliente vinculado, preservando funcionarios sem cadastro de cliente.");

        var plans = new[]
        {
            RhSql.Funcionarios(new()), filtro, RhSql.Funcionarios(new() { Situacao = "inativos" }),
            RhSql.Aniversariantes(new(), referencia), RhSql.Aniversariantes(new() { Mes = 2, Situacao = "todos" }, referencia),
            RhSql.Movimentacoes(movimentacoes),
            RhSql.Movimentacoes(new() { DataInicio = inicio, DataFim = fim, Tipo = "admissao" }),
            RhSql.Movimentacoes(new() { DataInicio = inicio, DataFim = fim, Tipo = "desligamento" }),
            RhSql.Resumo(new() { DataInicio = inicio, DataFim = fim }), RhSql.Cargos(), RhSql.Lojas()
        };
        foreach (var plan in plans)
        {
            foreach (var parser in new TSqlParser[] { new TSql90Parser(true), new TSql100Parser(true) })
            {
                var fragment = parser.Parse(new StringReader(plan.Sql), out var errors);
                check(errors.Count == 0, "RH: consulta incompativel com SQL Server 2005/2008: " + string.Join("; ", errors.Select(e => e.Message)));
                var visitor = new RhFunctions(); fragment.Accept(visitor);
                check(visitor.Errors.Count == 0, "RH: funcao nao verificada em SQL legado: " + string.Join(", ", visitor.Errors));
            }
            check(!plan.Sql.Contains("CPagar", StringComparison.OrdinalIgnoreCase), "RH: nao deve consultar pagamentos.");
            if (plan.Sql.Contains("FROM Fornecedor"))
                check(plan.Sql.Contains("WHERE f.Ckfuncionario = 1") && plan.Sql.Split("LEFT JOIN").Length == 4,
                    "RH: deve exigir marcador de funcionario e preservar cadastros sem dimensoes.");
        }
        check(RhSql.Funcionarios(new()).Parameters.Count == 0 && !RhSql.Funcionarios(new()).Sql.Contains("f.Inativo ="),
            "RH: listagem padrao inclui todas as situacoes e sem corte de admissao.");
        var aniversarios = RhSql.Aniversariantes(new(), referencia);
        check(aniversarios.Sql.Contains("f.Inativo = 0") && aniversarios.Parameters.Single().Value.Equals(12),
            "RH: aniversariantes padrao usa ativos e mes da referencia.");
        check(!RhSql.Resumo(new() { DataInicio = inicio, DataFim = fim }).Sql.Contains("@Data"),
            "RH: periodo nao pode limitar a populacao do quadro atual.");
        check(RhSql.Movimentacoes(movimentacoes).Parameters.Single(p => p.ParameterName == "@DataFimExclusivo").Value.Equals(new DateTime(2027, 1, 1)),
            "RH: eventos do ultimo dia devem incluir todos os horarios.");
        invalid(() => RhSql.Funcionarios(new() { Codigo = -1 }), "RH: codigo negativo deve falhar.");
        invalid(() => RhSql.Funcionarios(new() { Situacao = "qualquer" }), "RH: situacao deve usar lista fechada.");
        invalid(() => RhSql.Funcionarios(new() { Nome = " " }), "RH: nome em branco deve falhar.");
        invalid(() => RhSql.Funcionarios(new() { Nome = new string('x', 201) }), "RH: nome muito longo deve falhar.");
        invalid(() => RhSql.Aniversariantes(new() { Mes = 13 }, referencia), "RH: mes invalido deve falhar.");
        invalid(() => RhSql.Movimentacoes(new()), "RH: movimentacoes deve exigir periodo.");
        invalid(() => RhSql.Movimentacoes(new() { DataInicio = fim, DataFim = inicio }), "RH: periodo invertido deve falhar.");
        invalid(() => RhSql.Movimentacoes(new() { DataInicio = inicio, DataFim = fim, Tipo = "outro" }), "RH: tipo deve usar lista fechada.");
        invalid(() => RhSql.Resumo(new() { DataInicio = inicio }), "RH: periodo parcial deve falhar.");
        invalid(() => RhSql.Resumo(new() { DataInicio = DateOnly.MinValue, DataFim = fim }), "RH: data fora do datetime SQL deve falhar.");
        invalid(() => RhSql.Resumo(new() { DataInicio = inicio, DataFim = DateOnly.MaxValue }), "RH: data maxima deve falhar sem overflow.");

        check(RhCalculos.Hoje(new DateTimeOffset(2026, 12, 24, 1, 0, 0, TimeSpan.Zero)) == referencia,
            "RH: dia corrente deve seguir Sao Paulo, mesmo quando UTC ja virou o dia.");
        check(RhCalculos.Idade(new(2001, 4, 9), referencia) == 25 && RhCalculos.Idade(new(2001, 4, 9), new(2026, 4, 8)) == 24 &&
            RhCalculos.Idade(new(2001, 4, 9), new(2026, 4, 9)) == 25, "RH: idade deve considerar se o aniversario ja ocorreu.");
        check(RhCalculos.Idade(new(2000, 2, 29), new(2025, 2, 28)) == 25 && RhCalculos.Idade(new(2000, 2, 29), new(2024, 2, 28)) == 23,
            "RH: aniversarios bissextos devem respeitar a regra de 28/02 em anos nao bissextos.");
        check(RhCalculos.Idade(null, referencia) is null && RhCalculos.Idade(referencia.AddDays(1), referencia) is null,
            "RH: nascimento ausente ou futuro nao deve inventar idade.");

        var row = Row(("Codigo", 42), ("Nome", "FUNCIONARIO TESTE"), ("CodCliente", 100), ("Cpf", "001.234.567-89"), ("Inativo", false),
            ("CodLoja", 5L), ("LojaFantasia", "CENTRO ADMINISTRATIVO"), ("CodCargo", 4305), ("CargoDescricao", "TI"),
            ("Salario", 3500.1234m), ("DataAdmissao", new DateTime(2026, 12, 1, 18, 30, 0)),
            ("DataDemissao", null), ("DataNascimento", new DateTime(2001, 4, 9)), ("Sexo", false), ("Whatsapp", "001234"));
        var item = RhCalculos.Funcionario(row, referencia);
        check(item.Codigo == 42 && item.CodCliente == 100 && item.Ativo == true && item.Loja?.Codigo == 5 && item.Cargo?.Descricao == "TI" &&
            item.Salario == 3500.1234m && item.Idade == 25 && item.Sexo == "masculino" && item.Whatsapp == "001234",
            "RH: dados, precisao decimal, false e zeros do telefone devem ser preservados.");
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(item, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        check(json.RootElement.EnumerateObject().Count() == 14 && json.RootElement.GetProperty("dataAdmissao").GetString() == "2026-12-01" &&
            json.RootElement.GetProperty("dataDemissao").ValueKind == JsonValueKind.Null && json.RootElement.GetProperty("loja").GetProperty("codigo").GetInt64() == 5,
            "RH: JSON deve corresponder ao cadastro aprovado, com datas sem horario e objetos loja/cargo.");
        check(item.Cpf == "001.234.567-89" && json.RootElement.GetProperty("cpf").GetString() == "001.234.567-89",
            "RH: CPF deve permanecer como texto, preservando zeros e formatacao cadastrada.");
        var missing = RhCalculos.Funcionario(Row(("Codigo", 43), ("Inativo", null), ("Salario", null), ("Sexo", null)), referencia);
        check(missing.Ativo is null && missing.Salario is null && missing.Loja is null && missing.Cargo is null && missing.Sexo is null && missing.Idade is null,
            "RH: dimensoes e campos ausentes devem continuar nulos.");
        using var missingJson = JsonDocument.Parse(JsonSerializer.Serialize(missing, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        check(missing.Cpf is null && missingJson.RootElement.GetProperty("cpf").ValueKind == JsonValueKind.Null,
            "RH: CPF ausente deve continuar NULL no JSON.");
        var orphan = RhCalculos.Funcionario(Row(("Codigo", 44), ("CodLoja", 9L), ("CodCargo", 12), ("Inativo", true), ("Sexo", true)), referencia);
        check(orphan.Ativo == false && orphan.Sexo == "feminino" && orphan.Loja?.Codigo == 9 && orphan.Loja.Nome is null && orphan.Cargo?.Codigo == 12,
            "RH: codigo cadastral sem dimensao deve ser preservado e inativo nao pode virar ativo.");

        var final = new RhFuncionarioLinha { Codigo = 2, Inativo = true, DataAdmissao = fim, DataDemissao = fim, CodLoja = 5, CodCargo = 4305 };
        var unknown = new RhFuncionarioLinha { Codigo = 3, Inativo = null, DataAdmissao = inicio.AddDays(-1) };
        var zero = new RhFuncionarioLinha { Codigo = 4, Inativo = false, Salario = 0, DataNascimento = new(1990, 1, 1), Sexo = true };
        var noSalary = new RhFuncionarioLinha { Codigo = 5, Inativo = false, Salario = null, DataNascimento = null, Sexo = null };
        RhFuncionarioLinha[] rows = [row, final, unknown, zero, noSalary];
        var events = RhCalculos.Movimentacoes(rows, movimentacoes);
        check(events.Count == 3 && events.Count(e => e.Codigo == 2) == 2 && events[0].Data == inicio && events[^1].Tipo == "desligamento",
            "RH: deve incluir extremos do periodo e dois eventos do mesmo funcionario, sem depender da situacao atual.");
        check(RhCalculos.Movimentacoes(rows, new() { DataInicio = inicio, DataFim = fim, Tipo = "desligamento" }).Count == 1,
            "RH: filtro de tipo nao deve devolver admissoes.");
        var resumo = RhCalculos.Resumo(rows, new() { DataInicio = inicio, DataFim = fim }, referencia);
        check(resumo.Total == 5 && resumo.Ativos == 3 && resumo.Inativos == 1 && resumo.SituacaoNaoInformada == 1 && resumo.Admitidos == 2 && resumo.Desligados == 1,
            "RH: quadro atual e eventos do periodo devem ser indicadores separados.");
        check(resumo.AtivosComSalario == 2 && resumo.SalarioTotalAtivos == 3500.1234m && resumo.SalarioMedioAtivos == 1750.06m,
            "RH: salario medio deve incluir zero e excluir ausentes, sem perder precisao do total.");
        check(resumo.PorSexo.Sum(g => g.Quantidade) == resumo.Ativos && resumo.PorSexo.Single(g => g.Descricao == "nao-informado").Quantidade == 1 &&
            resumo.PorFaixaEtaria.Sum(g => g.Quantidade) == resumo.Ativos && resumo.PorLoja.Sum(g => g.Total) == resumo.Total && resumo.PorCargo.Sum(g => g.Total) == resumo.Total,
            "RH: distribuicoes devem reconciliar incluindo dados desconhecidos.");
        var empty = RhCalculos.Resumo([], new(), referencia);
        check(empty.Total == 0 && empty.Admitidos is null && empty.Desligados is null && empty.SalarioTotalAtivos is null && empty.SalarioMedioAtivos is null &&
            empty.PorLoja.Count == 0 && empty.PorSexo.All(g => g.Quantidade == 0), "RH: resumo vazio nao deve inventar salarios nem movimentacoes sem periodo.");
        check(RhCalculos.Resumo([], new() { DataInicio = inicio, DataFim = fim }, referencia).Admitidos == 0,
            "RH: periodo informado sem eventos deve retornar zero.");
        check(RhCalculos.Aniversariantes([row], referencia).Single().Dia == 9 && RhCalculos.Aniversariantes([unknown], referencia).Count == 0,
            "RH: aniversariantes devem expor dia/mes e excluir nascimento ausente.");
        foreach (var (idade, faixa) in new (int?, string)[] { (null, "nao-informada"), (17, "<18"), (18, "18-25"), (25, "18-25"), (26, "26-35"),
            (35, "26-35"), (36, "36-45"), (45, "36-45"), (46, "46-55"), (55, "46-55"), (56, "56+") })
            check(RhCalculos.FaixaEtaria(idade) == faixa, "RH: limites das faixas etarias devem corresponder ao Power BI.");

        var controller = new RhController(new ConnectionStringProvider(null), NullLogger<RhController>.Instance);
        check(await controller.Funcionarios(new()) is ObjectResult { StatusCode: 503 }, "RH: sem banco nao pode retornar lista vazia.");
        check(await controller.Movimentacoes(new()) is BadRequestObjectResult, "RH: validacao deve ocorrer antes da conexao.");
        using var canceled = new CancellationTokenSource(); canceled.Cancel();
        check(await controller.Resumo(new(), canceled.Token) is EmptyResult, "RH: cancelamento nao deve virar erro 500.");
        controller.ControllerContext = new() { HttpContext = new DefaultHttpContext() };
        controller.Request.QueryString = new("?page=1");
        check(await controller.Cargos() is BadRequestObjectResult, "RH: paginacao nao suportada nao pode ser ignorada.");
    }

    public static async Task HttpAsync(HttpClient client, Action<bool, string> check)
    {
        foreach (var path in new[]
        {
            "funcionarios", "funcionarios?codigo=42&loja=5&codCargo=4305&nome=TESTE&situacao=ativos&dataReferencia=2026-12-23",
            "funcionarios?situacao=inativos", "cargos", "lojas", "aniversariantes", "aniversariantes?mes=2&situacao=todos&dataReferencia=2026-02-01",
            "movimentacoes?dataInicio=2020-01-01&dataFim=2026-12-31", "movimentacoes?dataInicio=2026-12-01&dataFim=2026-12-31&tipo=desligamento",
            "resumo", "resumo?dataInicio=2026-12-01&dataFim=2026-12-31&loja=5&dataReferencia=2026-12-23"
        })
        {
            using var response = await client.GetAsync("/api/rh/" + path);
            check(response.StatusCode == HttpStatusCode.ServiceUnavailable, $"RH: rota e filtros validos devem chegar ao banco: {path}; HTTP {(int)response.StatusCode}.");
        }
        foreach (var path in new[]
        {
            "funcionarios?codigo=-1", "funcionarios?loja=abc", "funcionarios?codCargo=-1", "funcionarios?situacao=", "funcionarios?situacao=outro",
            "funcionarios?nome=%20", "funcionarios?nome=" + new string('X', 201), "funcionarios?dataReferencia=invalida", "aniversariantes?mes=0",
            "aniversariantes?mes=13", "aniversariantes?situacao=outro", "movimentacoes", "movimentacoes?dataInicio=2026-12-01",
            "movimentacoes?dataInicio=2026-12-31&dataFim=2026-12-01", "movimentacoes?dataInicio=0001-01-01&dataFim=2026-12-31",
            "movimentacoes?dataInicio=2026-12-01&dataFim=9999-12-31", "movimentacoes?dataInicio=2026-12-01&dataFim=2026-12-31&tipo=outro",
            "resumo?dataInicio=2026-12-01", "funcionarios?page=1", "resumo?pageSize=1", "cargos?page=1", "lojas?pageSize=1"
        })
        {
            using var response = await client.GetAsync("/api/rh/" + path);
            check(response.StatusCode == HttpStatusCode.BadRequest, $"RH: filtro invalido deve dar 400: {path}; HTTP {(int)response.StatusCode}.");
        }
        using var missing = await client.GetAsync("/api/rh/pagamentos");
        check(missing.StatusCode == HttpStatusCode.NotFound, "RH: endpoint de pagamentos deve permanecer fora do escopo.");
    }

    public static void OpenApi(JsonElement document, Action<bool, string> check)
    {
        var paths = document.GetProperty("paths");
        check(paths.EnumerateObject().Count(p => p.Name.StartsWith("/api/rh/")) == 6 && !paths.TryGetProperty("/api/rh/pagamentos", out _),
            "RH: Swagger deve conter exatamente as seis rotas combinadas.");
        foreach (var route in new[] { "funcionarios", "cargos", "lojas", "aniversariantes", "movimentacoes", "resumo" })
        {
            var operation = paths.GetProperty("/api/rh/" + route).GetProperty("get");
            check(operation.GetProperty("description").GetString()!.Contains("X-API-Key obrigatoria") &&
                operation.GetProperty("responses").TryGetProperty("503", out _), "RH: autenticacao e indisponibilidade devem estar documentadas.");
        }
        var events = paths.GetProperty("/api/rh/movimentacoes").GetProperty("get").GetProperty("parameters").EnumerateArray().ToArray();
        check(events.Where(p => p.GetProperty("name").GetString() is "dataInicio" or "dataFim").All(p => p.GetProperty("required").GetBoolean() &&
            p.GetProperty("schema").GetProperty("format").GetString() == "date"), "RH: periodo obrigatorio deve usar formato date no Swagger.");
        var birthday = paths.GetProperty("/api/rh/aniversariantes").GetProperty("get").GetProperty("parameters").EnumerateArray().ToArray();
        check(birthday.Single(p => p.GetProperty("name").GetString() == "situacao").GetProperty("schema").GetProperty("default").GetString() == "ativos",
            "RH: aniversario deve documentar ativos como padrao.");
        var properties = document.GetProperty("components").GetProperty("schemas").GetProperty("RhFuncionario").GetProperty("properties");
        check(properties.EnumerateObject().Count() == 14 && properties.GetProperty("dataNascimento").GetProperty("format").GetString() == "date" &&
            properties.GetProperty("ativo").GetProperty("nullable").GetBoolean() && properties.GetProperty("salario").GetProperty("nullable").GetBoolean(),
            "RH: cadastro aprovado deve ter 14 campos, datas e nulos corretos no Swagger.");
        check(properties.GetProperty("cpf").GetProperty("type").GetString() == "string" && properties.GetProperty("cpf").GetProperty("nullable").GetBoolean(),
            "RH: Swagger deve documentar CPF como texto nullable.");
    }

    private static RhFuncionarioLinha Row(params (string Name, object? Value)[] columns)
    {
        using var table = new DataTable();
        foreach (var column in columns) table.Columns.Add(column.Name, typeof(object));
        table.Rows.Add(columns.Select(column => column.Value ?? DBNull.Value).ToArray());
        using var reader = table.CreateDataReader(); reader.Read();
        return DashboardReader.Read<RhFuncionarioLinha>(reader);
    }

    private sealed class RhFunctions : TSqlFragmentVisitor
    {
        private static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase) { "LEN", "LTRIM", "RTRIM", "DATEPART" };
        public List<string> Errors { get; } = [];
        public override void ExplicitVisit(FunctionCall node)
        {
            if (!Allowed.Contains(node.FunctionName.Value)) Errors.Add(node.FunctionName.Value);
            base.ExplicitVisit(node);
        }
    }
}
