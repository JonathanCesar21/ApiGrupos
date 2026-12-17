namespace ApiGrupos.Models;

public class ContaReceberTitulo
{
    public int? CodCli { get; set; }
    public string? Pedido { get; set; }
    public int? Parcela { get; set; }
    public int? NParcelas { get; set; }
    public int? Loja { get; set; }
    public decimal? Valor { get; set; }
    public DateTime? DtVencimento { get; set; }
    public DateTime? DtPedido { get; set; }
    public bool? Pago { get; set; }
    public DateTime? DtBaixa { get; set; }
    public int? CodFormaPgt { get; set; }
    public string? FormaPagamento { get; set; }
    public long? Seq { get; set; }
}
