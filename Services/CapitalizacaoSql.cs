using System.Data;

namespace ApiGrupos.Services;

public static class CapitalizacaoSql
{
    public static IReadOnlyList<string> Formas { get; } = Array.AsReadOnly(new[]
    {
        "PIX", "CHEQUE A VISTA", " DINHEIRO", "MAQ STONE 02-06X",
        "MAQ STONE 07-12X", "MAQ STONE 02-06X ELO", "MAQ STONE CRED ELO",
        "MAQ STONE CREDITO", "MAQ STONE DEBITO", "MAQ STONE DEBITO ELO",
        "ENTRADA", "CARTAO ECOMMERCE", "CONVENIOS CARD", "MAQ STONE 07-12X ELO",
        "VALECON", "SOROCRED 01-07X", "CHEQUE PRÉ", "MAQ STONE PIX", "RV CARDS"
    });

    public static DashboardCommand Build(DateTime inicio, DateTime fimExclusivo, int? loja = null,
        int? lojaRecebimento = null, int? codCli = null)
    {
        var cmd = new DashboardCommand("");
        cmd.Add("@DataInicio", SqlDbType.DateTime2, inicio);
        cmd.Add("@DataFimExclusivo", SqlDbType.DateTime2, fimExclusivo);
        cmd.Add("@PedidoExcluido", SqlDbType.VarChar, "REC AG.", 20);
        cmd.Add("@ChequePre", SqlDbType.VarChar, "CHEQUE PRÉ", 100);
        var formas = Formas.Select((forma, index) =>
        {
            var name = $"@Forma{index}";
            cmd.Add(name, SqlDbType.VarChar, forma, 100);
            return name;
        }).ToArray();
        var filtros = "";
        if (loja.HasValue)
        {
            filtros += " AND c.Empresa = @Loja";
            cmd.Add("@Loja", SqlDbType.Int, loja.Value);
        }
        if (codCli.HasValue)
        {
            filtros += " AND c.CodCli = @CodCli";
            cmd.Add("@CodCli", SqlDbType.Int, codCli.Value);
        }
        var filtroRecebimento = "";
        var filtroCheque = "";
        if (lojaRecebimento.HasValue)
        {
            cmd.Add("@LojaRecebimento", SqlDbType.Int, lojaRecebimento.Value);
            filtroRecebimento = " AND c.EmpresaRec = @LojaRecebimento";
            // A origem do titulo nao informa a loja de recebimento. Nao inventar
            // essa loja nem atribuir um cheque sem baixa a um caixa.
            filtroCheque = " AND 1 = 0";
        }
        cmd.Sql = $"""
            SELECT c.FormaPagto AS CodFormaPagamento, fp.Forma AS FormaPagamento,
                   fp.Tipo, c.Operador, c.Valor, c.vlpago, c.Baixa,
                   c.Empresa AS Loja, c.EmpresaRec AS LojaRecebimento, c.Vencimento, c.Pedido,
                   c.Baixa AS DataCapitalizacao, 'recebimento' AS OrigemCapitalizacao
            FROM ContaReceber c
            INNER JOIN FormaPG fp ON c.FormaPagto = fp.codforma
            WHERE c.Baixa >= @DataInicio AND c.Baixa < @DataFimExclusivo
              AND fp.Forma IN ({string.Join(", ", formas)})
              AND fp.Forma <> @ChequePre
              AND (c.Pedido IS NULL OR c.Pedido <> @PedidoExcluido)
              {filtros}{filtroRecebimento}
            UNION ALL
            SELECT c.FormaPagto, fp.Forma, fp.Tipo, CAST(NULL AS varchar(100)),
                   c.Valor, c.Valor, c.Baixa, c.Empresa, CAST(NULL AS int), c.Vencimento, c.Pedido,
                   c.DtPedido, 'cheque-pre'
            FROM CReceber c
            INNER JOIN FormaPG fp ON c.FormaPagto = fp.codforma
            WHERE c.DtPedido >= @DataInicio AND c.DtPedido < @DataFimExclusivo
              AND fp.Forma = @ChequePre
              AND (c.Pedido IS NULL OR c.Pedido <> @PedidoExcluido)
              AND EXISTS (SELECT 1 FROM ConsultaVenda cv WHERE cv.Pedido = c.Pedido AND cv.Loja = c.Empresa)
              {filtros}{filtroCheque}
            ORDER BY DataCapitalizacao, Loja, LojaRecebimento, Pedido
            """;
        return cmd;
    }
}
