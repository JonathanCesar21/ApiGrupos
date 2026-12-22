using System.ComponentModel.DataAnnotations;
using System.Data;
using ApiGrupos.Models;
using ApiGrupos.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ApiGrupos.Controllers;

[ApiController]
[Route("api/produtos/fotos")]
public class ProdutosFotosController : ControllerBase
{
    private const int CommandTimeoutSeconds = 60;
    private const string SqlFrom = """
        FROM Produtos P
        LEFT JOIN fotosprod F
            ON CAST(F.codprod AS VARCHAR(100)) = CAST(P.codigo AS VARCHAR(100))
        LEFT JOIN ProdutoBarras PB
            ON CAST(PB.referencia AS VARCHAR(100)) = CAST(P.referencia AS VARCHAR(100))
        LEFT JOIN Cor C
            ON CAST(C.codigo AS VARCHAR(100)) = CAST(PB.codcor AS VARCHAR(100))
        WHERE 1 = 1
        """;

    private readonly ConnectionStringProvider _connectionStringProvider;

    public ProdutosFotosController(ConnectionStringProvider connectionStringProvider)
    {
        _connectionStringProvider = connectionStringProvider;
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(StatusCodes.Status504GatewayTimeout)]
    public async Task<ActionResult> Get(
        [FromQuery] PaginacaoQuery paginacao,
        [FromQuery] int? codigo,
        [FromQuery, StringLength(100)] string? referencia,
        CancellationToken cancellationToken)
    {
        if (!paginacao.TryResolve(out var page, out var pageSize, out var error))
        {
            return BadRequest(error);
        }

        try
        {
            var connectionString = _connectionStringProvider.GetConnectionString();
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    "Credenciais do banco nao configuradas. Acesse /configuracao para informar usuario e senha.");
            }

            await using var connection = new SqlConnection(connectionString);
            await using var command = new SqlCommand { Connection = connection, CommandTimeout = CommandTimeoutSeconds };
            var sqlFrom = SqlFrom;

            if (codigo.HasValue)
            {
                sqlFrom += "\nAND P.codigo = @Codigo";
                command.Parameters.Add("@Codigo", SqlDbType.Int).Value = codigo.Value;
            }

            if (!string.IsNullOrWhiteSpace(referencia))
            {
                sqlFrom += "\nAND CAST(P.referencia AS VARCHAR(100)) = @Referencia";
                command.Parameters.Add("@Referencia", SqlDbType.VarChar, 100).Value = referencia.Trim();
            }

            await connection.OpenAsync(cancellationToken);

            var total = 0;
            if (paginacao.HasPagination)
            {
                command.CommandText = $"SELECT COUNT(1)\n{sqlFrom}";
                total = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));

                command.CommandText = $"""
                    WITH Dados AS
                    (
                        SELECT P.codigo, P.referencia, F.foto, PB.codcor, C.descricao AS Cor,
                            ROW_NUMBER() OVER (ORDER BY P.codigo, PB.codcor, PB.barras, CAST(F.foto AS VARBINARY(MAX))) AS RowNum
                        {sqlFrom}
                    )
                    SELECT codigo, referencia, foto, codcor, Cor
                    FROM Dados
                    WHERE RowNum BETWEEN @RowStart AND @RowEnd
                    ORDER BY RowNum
                    """;

                var rowStart = ((long)page - 1) * pageSize + 1;
                command.Parameters.Add("@RowStart", SqlDbType.BigInt).Value = rowStart;
                command.Parameters.Add("@RowEnd", SqlDbType.BigInt).Value = rowStart + pageSize - 1;
            }
            else
            {
                command.CommandText = $"""
                    SELECT P.codigo, P.referencia, F.foto, PB.codcor, C.descricao AS Cor
                    {sqlFrom}
                    ORDER BY P.codigo, PB.codcor, PB.barras, CAST(F.foto AS VARBINARY(MAX))
                    """;
            }

            var fotos = new List<ProdutoFoto>();
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                fotos.Add(ProdutoFotoReader.Read(reader));
            }

            if (!paginacao.HasPagination)
            {
                return Ok(fotos);
            }

            return Ok(new PaginacaoResposta<ProdutoFoto>
            {
                Page = page,
                PageSize = pageSize,
                Total = total,
                TotalPages = total == 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize),
                Items = fotos
            });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new EmptyResult();
        }
        catch (SqlException ex) when (ex.Number == -2)
        {
            return StatusCode(StatusCodes.Status504GatewayTimeout,
                $"A consulta excedeu o timeout de {CommandTimeoutSeconds} segundos e foi cancelada.");
        }
        catch (SqlException ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                $"Erro ao consultar fotos dos produtos no banco de dados: {ex.Message}");
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                $"Erro inesperado ao consultar fotos dos produtos: {ex.Message}");
        }
    }
}
