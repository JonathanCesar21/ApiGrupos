using System.Data;
using ApiGrupos.Models;
using Microsoft.Data.SqlClient;

namespace ApiGrupos.Services;

public sealed class ContasReceberCommand(string sql)
{
    public string Sql { get; set; } = sql;
    public List<SqlParameter> Parameters { get; } = [];
}

public static class ContasReceberSql
{
    public const int TimeoutSeconds = 60;
    public const int MaxPeriodoGeralDias = 120;

    public static ContasReceberCommand Titulos(ContasReceberQuery query)
    {
        var command = Filtros(query);
        // A descricao e reduzida a uma linha por codigo para nao multiplicar os
        // titulos se o cadastro de formas tiver codigos repetidos.
        command.Sql = """
            SELECT c.CodCli, c.Pedido, c.Parcela, c.NParcelas, c.Empresa AS Loja,
                   c.Valor, c.Vencimento AS DtVencimento, c.DtPedido, c.Pago,
                   c.Baixa AS DtBaixa, c.FormaPagto AS CodFormaPgt, fp.Forma AS FormaPagamento,
                   c.Seq
            FROM CReceber c
            LEFT JOIN (SELECT codforma, MAX(Forma) AS Forma FROM FormaPG GROUP BY codforma) fp
                ON c.FormaPagto = fp.codforma
            """ + command.Sql + " ORDER BY c.Vencimento, c.Empresa, c.CodCli, c.Pedido, c.Parcela";
        return command;
    }

    public static ContasReceberCommand Resumo(ContasReceberQuery query)
    {
        var command = Filtros(query);
        command.Sql = """
            SELECT COUNT(*) AS QtdTitulos,
                   COUNT(CASE WHEN c.Pago IS NOT NULL THEN 1 END) AS QtdPagos,
                   COUNT(CASE WHEN c.Pago IS NULL THEN 1 END) AS QtdEmAberto,
                   COUNT(CASE WHEN c.Valor IS NULL THEN 1 END) AS QtdTitulosSemValor,
                   COALESCE(SUM(c.Valor), 0) AS ValorNominalTotal,
                   COALESCE(SUM(CASE WHEN c.Pago IS NOT NULL THEN c.Valor END), 0) AS ValorNominalPago,
                   COALESCE(SUM(CASE WHEN c.Pago IS NULL THEN c.Valor END), 0) AS ValorNominalEmAberto,
                   MIN(c.Vencimento) AS PrimeiroVencimento,
                   MAX(c.Vencimento) AS UltimoVencimento,
                   MAX(CASE WHEN c.Pago IS NOT NULL THEN c.Baixa END) AS UltimaBaixa
            FROM CReceber c
            """ + command.Sql;
        return command;
    }

    private static ContasReceberCommand Filtros(ContasReceberQuery query)
    {
        if (query.CodCli is < 1 || query.Loja is < 0 || query.CodFormaPgt is < 0)
            throw new ArgumentException("codCli deve ser positivo; loja e codFormaPgt nao podem ser negativos.");

        var column = query.TipoData?.Trim().ToLowerInvariant() switch
        {
            "vencimento" => "c.Vencimento",
            "pedido" => "c.DtPedido",
            "baixa" => "c.Baixa",
            _ => throw new ArgumentException("tipoData deve ser vencimento, pedido ou baixa.")
        };
        var situation = query.Situacao?.Trim().ToLowerInvariant() switch
        {
            "todos" => "",
            "pagos" => " AND c.Pago IS NOT NULL",
            "abertos" => " AND c.Pago IS NULL",
            _ => throw new ArgumentException("situacao deve ser todos, pagos ou abertos.")
        };
        var command = new ContasReceberCommand(" WHERE 1 = 1" + situation);
        AddInt(command, "c.CodCli", "@CodCli", query.CodCli);
        AddInt(command, "c.Empresa", "@Loja", query.Loja);
        AddInt(command, "c.FormaPagto", "@CodFormaPgt", query.CodFormaPgt);

        if (query.DataInicio is null && query.DataFim is null)
        {
            if (query.CodCli is null)
                throw new ArgumentException("Informe codCli para consultar todo o historico, ou dataInicio e dataFim para uma consulta geral.");
            return command;
        }
        if (query.DataInicio is null || query.DataFim is null)
            throw new ArgumentException("dataInicio e dataFim devem ser informadas juntas.");

        var inicio = query.DataInicio.Value.Date;
        var fim = query.DataFim.Value.Date;
        if (inicio < new DateTime(1753, 1, 1))
            throw new ArgumentException("dataInicio deve ser a partir de 1753-01-01 (limite do SQL datetime).");
        if (fim < inicio) throw new ArgumentException("dataFim deve ser maior ou igual a dataInicio.");
        if (fim == DateTime.MaxValue.Date) throw new ArgumentException("dataFim deve ser ate 9999-12-30.");
        if (query.CodCli is null && (fim - inicio).Days + 1 > MaxPeriodoGeralDias)
            throw new ArgumentException($"Consultas sem codCli permitem no maximo {MaxPeriodoGeralDias} dias inclusivos.");

        command.Sql += $" AND {column} >= @DataInicio AND {column} < @DataFimExclusivo";
        command.Parameters.Add(new("@DataInicio", SqlDbType.DateTime) { Value = inicio });
        command.Parameters.Add(new("@DataFimExclusivo", SqlDbType.DateTime) { Value = fim.AddDays(1) });
        return command;
    }

    private static void AddInt(ContasReceberCommand command, string column, string name, int? value)
    {
        if (!value.HasValue) return;
        command.Sql += $" AND {column} = {name}";
        command.Parameters.Add(new(name, SqlDbType.Int) { Value = value.Value });
    }
}
