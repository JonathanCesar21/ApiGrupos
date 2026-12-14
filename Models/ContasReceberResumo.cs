namespace ApiGrupos.Models;

public class ContasReceberResumo
{
    public long QtdTitulos { get; set; }
    public long QtdPagos { get; set; }
    public long QtdEmAberto { get; set; }
    public long QtdTitulosSemValor { get; set; }
    public decimal ValorNominalTotal { get; set; }
    public decimal ValorNominalPago { get; set; }
    public decimal ValorNominalEmAberto { get; set; }
    public DateTime? PrimeiroVencimento { get; set; }
    public DateTime? UltimoVencimento { get; set; }
    public DateTime? UltimaBaixa { get; set; }
}
