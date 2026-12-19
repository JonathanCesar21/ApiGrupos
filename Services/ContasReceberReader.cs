using System.Data.Common;
using System.Globalization;
using ApiGrupos.Models;

namespace ApiGrupos.Services;

public static class ContasReceberReader
{
    public static AcordoHistoricoItem HistoricoAcordo(DbDataReader reader) => new()
    {
        CodCli = Value<int>(reader, "CodCli"),
        Vencimento = Value<DateTime>(reader, "Vencimento"),
        Valor = Value<decimal>(reader, "Valor"),
        Parcela = Value<int>(reader, "Parcela"),
        TotalParcelas = Value<int>(reader, "Total_parcelas"),
        Pedido = Text(reader, "Pedido"),
        DtPedido = Value<DateTime>(reader, "DtPedido"),
        Empresa = Value<int>(reader, "Empresa"),
        Acordo = Text(reader, "Acordo")
    };

    public static ContaReceberTitulo Titulo(DbDataReader reader) => new()
    {
        CodCli = Value<int>(reader, "CodCli"),
        Pedido = Text(reader, "Pedido"),
        Parcela = Value<int>(reader, "Parcela"),
        NParcelas = Value<int>(reader, "NParcelas"),
        Loja = Value<int>(reader, "Loja"),
        Valor = Value<decimal>(reader, "Valor"),
        DtVencimento = Value<DateTime>(reader, "DtVencimento"),
        DtPedido = Value<DateTime>(reader, "DtPedido"),
        Pago = Value<bool>(reader, "Pago"),
        DtBaixa = Value<DateTime>(reader, "DtBaixa"),
        CodFormaPgt = Value<int>(reader, "CodFormaPgt"),
        FormaPagamento = Text(reader, "FormaPagamento"),
        Seq = Value<long>(reader, "Seq")
    };

    public static ContaReceberRecebimento Recebimento(DbDataReader reader) => new()
    {
        Fonte = Text(reader, "Fonte")!,
        SeqRegistro = Required<long>(reader, "SeqRegistro"),
        SeqTitulo = Required<long>(reader, "SeqTitulo"),
        CodCli = Value<int>(reader, "CodCli"),
        Pedido = Text(reader, "Pedido"),
        Parcela = Value<int>(reader, "Parcela"),
        NParcelas = Value<int>(reader, "NParcelas"),
        Loja = Value<int>(reader, "Loja"),
        LojaRecebimento = Value<int>(reader, "LojaRecebimento"),
        DtVencimento = Value<DateTime>(reader, "DtVencimento"),
        Valor = Value<decimal>(reader, "Valor"),
        ValorPagoRegistrado = Value<decimal>(reader, "ValorPagoRegistrado"),
        Juros = Value<decimal>(reader, "Juros"),
        Desconto = Value<decimal>(reader, "Desconto"),
        DataRecebimento = Value<DateTime>(reader, "DataRecebimento"),
        CodFormaPgtBaixa = Value<int>(reader, "CodFormaPgtBaixa"),
        FormaPagamentoBaixa = Text(reader, "FormaPagamentoBaixa"),
        Operador = Text(reader, "Operador"),
        TituloLocalizado = Required<bool>(reader, "TituloLocalizado")
    };

    public static ContasReceberResumo Resumo(DbDataReader reader) => new()
    {
        QtdTitulos = Required<long>(reader, "QtdTitulos"),
        QtdPagos = Required<long>(reader, "QtdPagos"),
        QtdEmAberto = Required<long>(reader, "QtdEmAberto"),
        QtdTitulosSemValor = Required<long>(reader, "QtdTitulosSemValor"),
        ValorNominalTotal = Required<decimal>(reader, "ValorNominalTotal"),
        ValorNominalPago = Required<decimal>(reader, "ValorNominalPago"),
        ValorNominalEmAberto = Required<decimal>(reader, "ValorNominalEmAberto"),
        PrimeiroVencimento = Value<DateTime>(reader, "PrimeiroVencimento"),
        UltimoVencimento = Value<DateTime>(reader, "UltimoVencimento"),
        UltimaBaixa = Value<DateTime>(reader, "UltimaBaixa")
    };

    private static string? Text(DbDataReader reader, string name)
    {
        var ordinal = reader.GetOrdinal(name);
        return reader.IsDBNull(ordinal) ? null : Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
    }

    private static T Required<T>(DbDataReader reader, string name) where T : struct =>
        Value<T>(reader, name) ?? throw new InvalidOperationException($"NULL inesperado em {name}.");

    private static T? Value<T>(DbDataReader reader, string name) where T : struct
    {
        var ordinal = reader.GetOrdinal(name);
        if (reader.IsDBNull(ordinal)) return null;
        var value = Convert.ChangeType(reader.GetValue(ordinal), typeof(T), CultureInfo.InvariantCulture);
        return (T)(value is DateTime date ? DateTime.SpecifyKind(date, DateTimeKind.Unspecified) : value);
    }
}
