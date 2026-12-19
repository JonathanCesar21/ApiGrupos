using System.Data;
using ApiGrupos.Models;
using Microsoft.Data.SqlClient;

namespace ApiGrupos.Services;

public static class AcordosHistoricoSql
{
    public static ContasReceberCommand Build(AcordosHistoricoQuery query)
    {
        if (query.CodCli is < 1 || query.Empresa is < 0)
            throw new ArgumentException("codCli deve ser positivo; empresa nao pode ser negativa.");
        var column = query.TipoData?.Trim().ToLowerInvariant() switch
        {
            "vencimento" => "c.Vencimento",
            "pedido" => "c.DtPedido",
            _ => throw new ArgumentException("tipoData deve ser vencimento ou pedido.")
        };
        var command = new ContasReceberCommand("""
            SELECT c.CodCli, c.Vencimento, c.Valor, c.Parcela,
                   c.NParcelas AS Total_parcelas, c.Pedido, c.DtPedido, c.Empresa, c.Acordo
            FROM CReceberArq c
            WHERE 1 = 1
            """);
        Add(command, "c.CodCli", "@CodCli", SqlDbType.Int, query.CodCli);
        Add(command, "c.Empresa", "@Empresa", SqlDbType.Int, query.Empresa);
        AddText(command, "c.Acordo", "@Acordo", query.Acordo);
        AddText(command, "c.Pedido", "@Pedido", query.Pedido);

        if (query.DataInicio.HasValue != query.DataFim.HasValue)
            throw new ArgumentException("dataInicio e dataFim devem ser informadas juntas.");
        if (query.DataInicio.HasValue)
        {
            var inicio = query.DataInicio.Value.Date;
            var fim = query.DataFim!.Value.Date;
            if (inicio < new DateTime(1753, 1, 1))
                throw new ArgumentException("dataInicio deve ser a partir de 1753-01-01 (limite do SQL datetime).");
            if (fim < inicio) throw new ArgumentException("dataFim deve ser maior ou igual a dataInicio.");
            if (fim == DateTime.MaxValue.Date) throw new ArgumentException("dataFim deve ser ate 9999-12-30.");
            command.Sql += $" AND {column} >= @DataInicio AND {column} < @DataFimExclusivo";
            command.Parameters.Add(new("@DataInicio", SqlDbType.DateTime) { Value = inicio });
            command.Parameters.Add(new("@DataFimExclusivo", SqlDbType.DateTime) { Value = fim.AddDays(1) });
        }
        command.Sql += " ORDER BY c.Empresa, c.CodCli, c.Acordo, c.Pedido, c.Parcela, c.Vencimento";
        return command;
    }

    private static void AddText(ContasReceberCommand command, string column, string name, string? value)
    {
        if (value is null) return;
        if (string.IsNullOrWhiteSpace(value) || value.Length > 200)
            throw new ArgumentException($"{name[1..]} deve conter de 1 a 200 caracteres e nao pode ser somente espacos.");
        Add(command, column, name, SqlDbType.VarChar, value);
    }

    private static void Add(ContasReceberCommand command, string column, string name, SqlDbType type, object? value)
    {
        if (value is null) return;
        command.Sql += $" AND {column} = {name}";
        command.Parameters.Add(new SqlParameter(name, type) { Value = value });
    }
}
