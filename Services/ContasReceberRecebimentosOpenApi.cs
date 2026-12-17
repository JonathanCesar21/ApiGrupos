using ApiGrupos.Models;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ApiGrupos.Services;

public static class ContasReceberRecebimentosOpenApi
{
    public static void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.Summary = "Valores e datas registrados de recebimentos, separados por fonte.";
        operation.Description = "X-API-Key obrigatoria. Retorna array, [] sem registros. " +
            "fonte=creceber (padrao): registro atual de cada titulo com Pago IS NOT NULL (incluindo false) e Baixa preenchida. " +
            "fonte=creceberoff: registros datados de CReceberOff, associados a CReceber por SeqReceber=Seq e cliente compativel; " +
            "nao exige quitacao do titulo e preserva registros sem titulo localizado. " +
            "Nao e um historico imutavel de todos os eventos. Nao foi confirmado se vlpago de CReceber inclui valores de Off; " +
            "as fontes nao sao reunidas e seus valores nao devem ser somados como total conciliado. " +
            "Juros, descontos e valores pagos sao originais, com sinais e NULL preservados. " +
            "Desconto e forma de baixa de Off sao null: essa tabela nao os informa. Nao calcula estornos a partir de exclusoes. " +
            "Com codCli ou seqTitulo, datas sao opcionais e sem limite de duracao; consultas gerais exigem ate 120 dias inclusivos. " +
            "O periodo usa sempre Baixa. Datas ISO sem conversao UTC. Sem cortes de 70 dias ou inicio de negocio. " +
            "Timeout SQL de 60 segundos com cancelamento. page/pageSize e filtros desconhecidos retornam 400.";
        foreach (var parameter in operation.Parameters)
        {
            parameter.Name = char.ToLowerInvariant(parameter.Name[0]) + parameter.Name[1..];
            parameter.Description = parameter.Name switch
            {
                "codCli" => "Codigo positivo do cliente; permite omitir datas. Em Off, usa CodCli do registro ou do titulo quando o primeiro e null.",
                "seqTitulo" => "CReceber.Seq; em Off, filtra SeqReceber. Permite omitir datas. Se informado junto com codCli, aplica os dois filtros.",
                "loja" => "Empresa de origem do titulo. Em Off, depende de encontrar o titulo; registros sem esse vinculo nao passam neste filtro.",
                "lojaRecebimento" => "EmpresaRec do proprio registro, independente da loja do titulo.",
                "dataInicio" => "Inicio inclusivo por Baixa; informar junto com dataFim. Minimo 1753-01-01.",
                "dataFim" => "Fim inclusivo por Baixa; informar junto com dataInicio. Maximo 9999-12-30.",
                "fonte" => "creceber (padrao) ou creceberoff. Nao existe opcao todos: aditividade das fontes nao confirmada.",
                _ => parameter.Description
            };
            if (parameter.Name == "fonte")
            {
                parameter.Schema.Enum = new[] { "creceber", "creceberoff" }.Select(v => (IOpenApiAny)new OpenApiString(v)).ToList();
                parameter.Schema.Default = new OpenApiString("creceber");
            }
        }
        if (!context.SchemaRepository.Schemas.TryGetValue(nameof(ContaReceberRecebimento), out var schema)) return;
        foreach (var (field, description) in new[]
        {
            ("fonte", "CReceber ou CReceberOff; identifica a origem do registro."),
            ("seqRegistro", "Seq na tabela indicada por fonte. Usar fonte e seqRegistro como identidade do registro atual."),
            ("seqTitulo", "Seq do titulo em CReceber ou SeqReceber original de Off; vincula a seq de /titulos."),
            ("valor", "Valor original da linha na fonte; nao substituir valorPagoRegistrado por este campo."),
            ("valorPagoRegistrado", "vlpago/VlPago original da fonte, sem recomputar por Valor+Juros-Desconto. NULL nao e zero. Nao somar fontes sem conciliacao."),
            ("juros", "Juros originais da fonte; NULL preservado."),
            ("desconto", "Desconto de CReceber. NULL em Off, que nao informa esse campo; nao derivado por diferenca."),
            ("dataRecebimento", "Baixa do registro, com horario original e sem conversao UTC."),
            ("codFormaPgtBaixa", "FormaPGBaixa de CReceber, nao FormaPagto do titulo. NULL em Off."),
            ("formaPagamentoBaixa", "Descricao de FormaPGBaixa; MAX(Forma) por codigo evita duplicacoes. NULL em Off ou cadastro ausente."),
            ("tituloLocalizado", "Em Off, confirma se o JOIN encontrou um titulo de cliente compativel. False preserva o registro com pedido/parcela/loja nulos.")
        }) schema.Properties[field].Description = description;
    }
}
