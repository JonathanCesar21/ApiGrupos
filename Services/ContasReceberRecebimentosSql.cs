using System.Data;
using ApiGrupos.Models;

namespace ApiGrupos.Services;

public static class ContasReceberRecebimentosSql
{
    public static ContasReceberCommand Build(ContasReceberRecebimentosQuery query)
    {
        if (query.CodCli is < 1 || query.SeqTitulo is < 1 || query.Loja is < 0 || query.LojaRecebimento is < 0)
            throw new ArgumentException("codCli e seqTitulo devem ser positivos; loja e lojaRecebimento nao podem ser negativos.");

        var off = query.Fonte?.Trim().ToLowerInvariant() switch
        {
            "creceber" => false,
            "creceberoff" => true,
            _ => throw new ArgumentException("fonte deve ser creceber ou creceberoff. Consulte as fontes separadamente; sua aditividade nao foi confirmada.")
        };
        // ContaReceber e apenas uma view de CReceber com INNER JOIN em Clientes.
        // A fonte direta preserva titulos mesmo sem cadastro de cliente.
        // Nao unir as fontes: nao foi confirmado se vlpago inclui valores de Off.
        var command = new ContasReceberCommand(off ? """
            SELECT 'CReceberOff' AS Fonte, c.Seq AS SeqRegistro, c.SeqReceber AS SeqTitulo,
                   COALESCE(c.CodCli, t.CodCli) AS CodCli, t.Pedido, t.Parcela, t.NParcelas,
                   t.Empresa AS Loja, c.EmpresaRec AS LojaRecebimento,
                   c.Vencimento AS DtVencimento, c.Valor, c.VlPago AS ValorPagoRegistrado,
                   c.Juros, CAST(NULL AS decimal(10,2)) AS Desconto,
                   c.Baixa AS DataRecebimento, CAST(NULL AS int) AS CodFormaPgtBaixa,
                   CAST(NULL AS varchar(100)) AS FormaPagamentoBaixa, c.Usuario AS Operador,
                   CAST(CASE WHEN t.Seq IS NULL THEN 0 ELSE 1 END AS bit) AS TituloLocalizado
            FROM CReceberOff c
            LEFT JOIN CReceber t ON t.Seq = c.SeqReceber
                AND (c.CodCli IS NULL OR t.CodCli = c.CodCli)
            WHERE c.Baixa IS NOT NULL
            """ : """
            SELECT 'CReceber' AS Fonte, c.Seq AS SeqRegistro, c.Seq AS SeqTitulo,
                   c.CodCli, c.Pedido, c.Parcela, c.NParcelas,
                   c.Empresa AS Loja, c.EmpresaRec AS LojaRecebimento,
                   c.Vencimento AS DtVencimento, c.Valor, c.vlpago AS ValorPagoRegistrado,
                   c.Juros, c.Desconto, c.Baixa AS DataRecebimento,
                   c.FormaPGBaixa AS CodFormaPgtBaixa, fp.Forma AS FormaPagamentoBaixa,
                   c.Operador, CAST(1 AS bit) AS TituloLocalizado
            FROM CReceber c
            LEFT JOIN (SELECT codforma, MAX(Forma) AS Forma FROM FormaPG GROUP BY codforma) fp
                ON c.FormaPGBaixa = fp.codforma
            WHERE c.Pago IS NOT NULL AND c.Baixa IS NOT NULL
            """);
        AddInt(command, off ? "COALESCE(c.CodCli, t.CodCli)" : "c.CodCli", "@CodCli", query.CodCli);
        AddInt(command, off ? "c.SeqReceber" : "c.Seq", "@SeqTitulo", query.SeqTitulo);
        AddInt(command, off ? "t.Empresa" : "c.Empresa", "@Loja", query.Loja);
        AddInt(command, "c.EmpresaRec", "@LojaRecebimento", query.LojaRecebimento);

        if (query.DataInicio is null && query.DataFim is null)
        {
            if (query.CodCli is null && query.SeqTitulo is null)
                throw new ArgumentException("Informe codCli ou seqTitulo, ou dataInicio e dataFim para uma consulta geral.");
        }
        else
        {
            if (query.DataInicio is null || query.DataFim is null)
                throw new ArgumentException("dataInicio e dataFim devem ser informadas juntas.");
            var inicio = query.DataInicio.Value.Date;
            var fim = query.DataFim.Value.Date;
            if (inicio < new DateTime(1753, 1, 1))
                throw new ArgumentException("dataInicio deve ser a partir de 1753-01-01.");
            if (fim < inicio) throw new ArgumentException("dataFim deve ser maior ou igual a dataInicio.");
            if (fim == DateTime.MaxValue.Date) throw new ArgumentException("dataFim deve ser ate 9999-12-30.");
            if (query.CodCli is null && query.SeqTitulo is null && (fim - inicio).Days + 1 > ContasReceberSql.MaxPeriodoGeralDias)
                throw new ArgumentException($"Consultas gerais permitem no maximo {ContasReceberSql.MaxPeriodoGeralDias} dias inclusivos.");
            command.Sql += " AND c.Baixa >= @DataInicio AND c.Baixa < @DataFimExclusivo";
            command.Parameters.Add(new("@DataInicio", SqlDbType.DateTime) { Value = inicio });
            command.Parameters.Add(new("@DataFimExclusivo", SqlDbType.DateTime) { Value = fim.AddDays(1) });
        }
        command.Sql += " ORDER BY c.Baixa, c.Seq";
        return command;
    }

    private static void AddInt(ContasReceberCommand command, string column, string name, int? value)
    {
        if (!value.HasValue) return;
        command.Sql += $" AND {column} = {name}";
        command.Parameters.Add(new(name, SqlDbType.Int) { Value = value.Value });
    }
}
