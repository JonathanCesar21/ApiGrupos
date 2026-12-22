using ApiGrupos.Controllers;
using ApiGrupos.Models;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ApiGrupos.Services;

public class ProdutosFotosOpenApi : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.MethodInfo.DeclaringType != typeof(ProdutosFotosController)) return;

        operation.Summary = "Fotos dos produtos com referencia e cor.";
        operation.Description = "Preserva os LEFT JOINs e todas as linhas da consulta, inclusive produtos sem foto " +
            "e repeticoes por variacao de ProdutoBarras. Sem corte por data de cadastro. " +
            "codigo e referencia sao filtros opcionais combinados por AND. " +
            "Sem page/pageSize retorna um array; com paginacao retorna page, pageSize, total, totalPages e items. " +
            "foto e o texto original ou Base64 quando o campo SQL e binario; valores ausentes permanecem null. X-API-Key obrigatoria.";

        operation.Parameters = operation.Parameters
            .Where(parameter => !parameter.Name.Equals(nameof(PaginacaoQuery.HasPagination), StringComparison.OrdinalIgnoreCase))
            .ToList();
        foreach (var parameter in operation.Parameters)
        {
            if (parameter.Name == nameof(PaginacaoQuery.Page)) parameter.Name = "page";
            if (parameter.Name == nameof(PaginacaoQuery.PageSize)) parameter.Name = "pageSize";
        }

        operation.Responses["200"].Content["application/json"] = new OpenApiMediaType
        {
            Schema = new OpenApiSchema
            {
                OneOf = new List<OpenApiSchema>
                {
                    context.SchemaGenerator.GenerateSchema(typeof(List<ProdutoFoto>), context.SchemaRepository),
                    context.SchemaGenerator.GenerateSchema(typeof(PaginacaoResposta<ProdutoFoto>), context.SchemaRepository)
                }
            }
        };
        context.SchemaRepository.Schemas[nameof(ProdutoFoto)].Properties["foto"].Description =
            "Texto original de fotosprod.foto ou Base64 puro, sem prefixo data URI, quando armazenado como binario; null quando ausente.";
    }
}
