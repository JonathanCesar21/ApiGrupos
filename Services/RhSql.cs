using System.Data;
using ApiGrupos.Models;

namespace ApiGrupos.Services;

public static class RhSql
{
    public const int TimeoutSeconds = 60;

    public static DashboardCommand Funcionarios(RhFuncionariosQuery query)
    {
        var command = Cadastro(query);
        Situacao(command, query.Situacao);
        command.Sql += " ORDER BY f.nome_for, f.cod_for";
        return command;
    }

    public static DashboardCommand Aniversariantes(RhAniversariantesQuery query, DateOnly referencia)
    {
        var mes = query.Mes ?? referencia.Month;
        if (mes is < 1 or > 12) throw new ArgumentException("mes deve estar entre 1 e 12.");
        var command = Cadastro(query);
        Situacao(command, query.Situacao);
        command.Sql += " AND DATEPART(month, c.DtNascimento) = @Mes ORDER BY DATEPART(day, c.DtNascimento), f.nome_for, f.cod_for";
        command.Add("@Mes", SqlDbType.Int, mes);
        return command;
    }

    public static DashboardCommand Cargos() => new("SELECT Codigo, Descricao FROM PremioFuncionario ORDER BY Descricao, Codigo");

    public static DashboardCommand Lojas() => new("SELECT Codigo, Empresa, Cidade, Fantasia, Cep FROM Empresas ORDER BY Codigo");

    public static DashboardCommand Movimentacoes(RhMovimentacoesQuery query)
    {
        var periodo = Periodo(query.DataInicio, query.DataFim, obrigatorio: true)!;
        var tipo = TipoMovimentacao(query.Tipo);
        var command = Cadastro(query);
        const string admissao = "(f.DtAdmissao >= @DataInicio AND f.DtAdmissao < @DataFimExclusivo)";
        const string demissao = "(f.DtDemissao >= @DataInicio AND f.DtDemissao < @DataFimExclusivo)";
        command.Sql += " AND " + (tipo == "admissao" ? admissao : tipo == "desligamento" ? demissao : $"({admissao} OR {demissao})");
        command.Add("@DataInicio", SqlDbType.DateTime, periodo.DataInicio.ToDateTime(TimeOnly.MinValue));
        command.Add("@DataFimExclusivo", SqlDbType.DateTime, periodo.DataFim.AddDays(1).ToDateTime(TimeOnly.MinValue));
        command.Sql += " ORDER BY f.cod_for";
        return command;
    }

    public static DashboardCommand Resumo(RhResumoQuery query)
    {
        Periodo(query.DataInicio, query.DataFim, obrigatorio: false);
        // O periodo limita apenas as movimentacoes, nunca o quadro cadastral atual.
        return Cadastro(query);
    }

    public static RhPeriodo? Periodo(DateOnly? inicio, DateOnly? fim, bool obrigatorio)
    {
        if (inicio is null && fim is null && !obrigatorio) return null;
        if (inicio is null || fim is null) throw new ArgumentException("Informe dataInicio e dataFim juntas.");
        if (inicio < new DateOnly(1753, 1, 1) || fim >= DateOnly.MaxValue || fim < inicio)
            throw new ArgumentException("Periodo invalido: use datas entre 1753-01-01 e 9999-12-30, com dataFim maior ou igual a dataInicio.");
        return new RhPeriodo { DataInicio = inicio.Value, DataFim = fim.Value };
    }

    public static string TipoMovimentacao(string? tipo) => tipo?.ToLowerInvariant() switch
    {
        "todos" => "todos", "admissao" => "admissao", "desligamento" => "desligamento",
        _ => throw new ArgumentException("tipo deve ser todos, admissao ou desligamento.")
    };

    private static DashboardCommand Cadastro(RhFiltroQuery query)
    {
        var command = new DashboardCommand("""
            SELECT f.cod_for AS Codigo, f.nome_for AS Nome, f.codcli AS CodCliente, f.Inativo,
                   fl.Codigo AS CodLoja, e.Fantasia AS LojaFantasia, e.Empresa AS LojaEmpresa,
                   f.Cargo AS CodCargo, p.Descricao AS CargoDescricao, f.Salario,
                   f.DtAdmissao AS DataAdmissao, f.DtDemissao AS DataDemissao,
                   c.DtNascimento AS DataNascimento, c.Sexo, c.Fwhats AS Whatsapp, c.CPF AS Cpf
            FROM Fornecedor f
            OUTER APPLY (
                SELECT CASE
                    WHEN LEN(LTRIM(RTRIM(CONVERT(varchar(30), f.Loja)))) BETWEEN 1 AND 10
                     AND LTRIM(RTRIM(CONVERT(varchar(30), f.Loja))) NOT LIKE '%[^0-9]%'
                    THEN CONVERT(bigint, LTRIM(RTRIM(CONVERT(varchar(30), f.Loja))))
                    ELSE NULL END AS Codigo
            ) fl
            LEFT JOIN PremioFuncionario p ON f.Cargo = p.Codigo
            LEFT JOIN Empresas e ON fl.Codigo = e.Codigo
            LEFT JOIN Clientes c ON f.codcli = c.Codigo
            WHERE f.Ckfuncionario = 1
            """);
        Codigo(command, "f.cod_for", "@Codigo", query.Codigo);
        Codigo(command, "fl.Codigo", "@Loja", query.Loja);
        Codigo(command, "f.Cargo", "@CodCargo", query.CodCargo);
        if (query.Nome is not null)
        {
            if (string.IsNullOrWhiteSpace(query.Nome) || query.Nome.Length > 200)
                throw new ArgumentException("nome deve ter de 1 a 200 caracteres e nao pode conter apenas espacos.");
            var nome = query.Nome.Trim().Replace("~", "~~").Replace("[", "~[").Replace("%", "~%").Replace("_", "~_");
            command.Sql += " AND f.nome_for LIKE @Nome ESCAPE '~'";
            command.Add("@Nome", SqlDbType.NVarChar, "%" + nome + "%", 402);
        }
        return command;
    }

    private static void Codigo(DashboardCommand command, string column, string parameter, int? value)
    {
        if (value is null) return;
        if (value < 0) throw new ArgumentException("Codigos devem ser inteiros nao negativos.");
        command.Sql += $" AND {column} = {parameter}";
        command.Add(parameter, SqlDbType.Int, value.Value);
    }

    private static void Situacao(DashboardCommand command, string? situacao)
    {
        command.Sql += situacao?.ToLowerInvariant() switch
        {
            "todos" => "", "ativos" => " AND f.Inativo = 0", "inativos" => " AND f.Inativo = 1",
            _ => throw new ArgumentException("situacao deve ser todos, ativos ou inativos.")
        };
    }
}
