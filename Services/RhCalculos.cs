using ApiGrupos.Models;

namespace ApiGrupos.Services;

public static class RhCalculos
{
    private static readonly TimeZoneInfo Fuso = TimeZoneInfo.FindSystemTimeZoneById(
        OperatingSystem.IsWindows() ? "E. South America Standard Time" : "America/Sao_Paulo");

    public static DateOnly Hoje(DateTimeOffset instante) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instante, Fuso).DateTime);
    public static DateOnly Referencia(DateOnly? data) => data ?? Hoje(DateTimeOffset.UtcNow);

    public static int? Idade(DateOnly? nascimento, DateOnly referencia)
    {
        if (nascimento is null || nascimento > referencia) return null;
        var idade = referencia.Year - nascimento.Value.Year;
        // AddYears trata 29/02 como 28/02 em anos nao bissextos.
        if (nascimento.Value.AddYears(idade) > referencia) idade--;
        return idade;
    }

    public static RhFuncionario Funcionario(RhFuncionarioLinha row, DateOnly referencia) => new()
    {
        Codigo = row.Codigo, Nome = row.Nome, CodCliente = row.CodCliente, Cpf = row.Cpf,
        Ativo = row.Inativo.HasValue ? !row.Inativo.Value : null,
        Loja = Loja(row), Cargo = Cargo(row), Salario = row.Salario,
        DataAdmissao = row.DataAdmissao, DataDemissao = row.DataDemissao, DataNascimento = row.DataNascimento,
        Idade = Idade(row.DataNascimento, referencia),
        Sexo = row.Sexo is null ? null : row.Sexo.Value ? "feminino" : "masculino",
        Whatsapp = row.Whatsapp
    };

    public static List<RhAniversariante> Aniversariantes(IEnumerable<RhFuncionarioLinha> rows, DateOnly referencia) => rows
        .Where(row => row.DataNascimento.HasValue)
        .Select(row => new RhAniversariante
        {
            Codigo = row.Codigo, Nome = row.Nome, Dia = row.DataNascimento!.Value.Day, Mes = row.DataNascimento.Value.Month,
            Idade = Idade(row.DataNascimento, referencia), Loja = Loja(row), Cargo = Cargo(row), Whatsapp = row.Whatsapp
        }).ToList();

    public static List<RhMovimentacao> Movimentacoes(IEnumerable<RhFuncionarioLinha> rows, RhMovimentacoesQuery query)
    {
        var periodo = RhSql.Periodo(query.DataInicio, query.DataFim, obrigatorio: true)!;
        var tipo = RhSql.TipoMovimentacao(query.Tipo);
        var result = new List<RhMovimentacao>();
        foreach (var row in rows)
        {
            if ((tipo is "todos" or "admissao") && Dentro(row.DataAdmissao, periodo)) Adicionar("admissao", row.DataAdmissao!.Value, row);
            if ((tipo is "todos" or "desligamento") && Dentro(row.DataDemissao, periodo)) Adicionar("desligamento", row.DataDemissao!.Value, row);
        }
        return result.OrderBy(item => item.Data).ThenBy(item => item.Tipo, StringComparer.Ordinal)
            .ThenBy(item => item.Nome, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.Codigo).ToList();

        void Adicionar(string evento, DateOnly data, RhFuncionarioLinha row) => result.Add(new RhMovimentacao
        {
            Tipo = evento, Data = data, Codigo = row.Codigo, Nome = row.Nome, Loja = Loja(row), Cargo = Cargo(row)
        });
    }

    public static RhResumo Resumo(IReadOnlyList<RhFuncionarioLinha> rows, RhResumoQuery query, DateOnly referencia)
    {
        var periodo = RhSql.Periodo(query.DataInicio, query.DataFim, obrigatorio: false);
        var ativos = rows.Where(row => row.Inativo == false).ToList();
        var salarios = ativos.Where(row => row.Salario.HasValue).Select(row => row.Salario!.Value).ToList();
        var funcionariosAtivos = ativos.Select(row => Funcionario(row, referencia)).ToList();
        var faixas = new[] { "<18", "18-25", "26-35", "36-45", "46-55", "56+", "nao-informada" };
        return new RhResumo
        {
            DataReferencia = referencia, Periodo = periodo, Total = rows.Count,
            Ativos = ativos.Count, Inativos = rows.Count(row => row.Inativo == true),
            SituacaoNaoInformada = rows.Count(row => row.Inativo is null),
            Admitidos = periodo is null ? null : rows.Count(row => Dentro(row.DataAdmissao, periodo)),
            Desligados = periodo is null ? null : rows.Count(row => Dentro(row.DataDemissao, periodo)),
            AtivosComSalario = salarios.Count,
            SalarioTotalAtivos = salarios.Count == 0 ? null : salarios.Sum(),
            SalarioMedioAtivos = salarios.Count == 0 ? null : decimal.Round(salarios.Average(), 2, MidpointRounding.AwayFromZero),
            PorLoja = Agrupar(rows, row => (row.CodLoja, Loja(row)?.Nome)),
            PorCargo = Agrupar(rows, row => ((long?)row.CodCargo, row.CargoDescricao)),
            PorSexo = new[] { "masculino", "feminino", "nao-informado" }.Select(sexo => new RhQuantidadeResumo
            {
                Descricao = sexo, Quantidade = funcionariosAtivos.Count(item => (item.Sexo ?? "nao-informado") == sexo)
            }).ToList(),
            PorFaixaEtaria = faixas.Select(faixa => new RhQuantidadeResumo
            {
                Descricao = faixa, Quantidade = funcionariosAtivos.Count(item => FaixaEtaria(item.Idade) == faixa)
            }).ToList()
        };
    }

    public static string FaixaEtaria(int? idade) => idade switch
    {
        null => "nao-informada", < 18 => "<18", <= 25 => "18-25", <= 35 => "26-35",
        <= 45 => "36-45", <= 55 => "46-55", _ => "56+"
    };

    private static bool Dentro(DateOnly? data, RhPeriodo periodo) => data >= periodo.DataInicio && data <= periodo.DataFim;
    private static RhLoja? Loja(RhFuncionarioLinha row) => row.CodLoja is null ? null : new()
    {
        Codigo = row.CodLoja, Nome = row.LojaFantasia ?? row.LojaEmpresa
    };
    private static RhCargo? Cargo(RhFuncionarioLinha row) => row.CodCargo is null ? null : new()
    {
        Codigo = row.CodCargo, Descricao = row.CargoDescricao
    };

    private static List<RhAgrupamentoResumo> Agrupar(IEnumerable<RhFuncionarioLinha> rows,
        Func<RhFuncionarioLinha, (long? Codigo, string? Descricao)> chave) => rows.GroupBy(chave)
        .Select(group => new RhAgrupamentoResumo
        {
            Codigo = group.Key.Codigo, Descricao = group.Key.Descricao, Total = group.Count(),
            Ativos = group.Count(row => row.Inativo == false), Inativos = group.Count(row => row.Inativo == true),
            SituacaoNaoInformada = group.Count(row => row.Inativo is null)
        }).OrderBy(group => group.Codigo).ThenBy(group => group.Descricao, StringComparer.OrdinalIgnoreCase).ToList();
}
