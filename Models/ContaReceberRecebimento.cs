namespace ApiGrupos.Models;

public class ContaReceberRecebimento
{
    public string Fonte { get; set; } = string.Empty;
    public long SeqRegistro { get; set; }
    public long SeqTitulo { get; set; }
    public int? CodCli { get; set; }
    public string? Pedido { get; set; }
    public int? Parcela { get; set; }
    public int? NParcelas { get; set; }
    public int? Loja { get; set; }
    public int? LojaRecebimento { get; set; }
    public DateTime? DtVencimento { get; set; }
    public decimal? Valor { get; set; }
    public decimal? ValorPagoRegistrado { get; set; }
    public decimal? Juros { get; set; }
    public decimal? Desconto { get; set; }
    public DateTime? DataRecebimento { get; set; }
    public int? CodFormaPgtBaixa { get; set; }
    public string? FormaPagamentoBaixa { get; set; }
    public string? Operador { get; set; }
    public bool TituloLocalizado { get; set; }
}
