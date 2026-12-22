using System.Data.Common;
using ApiGrupos.Models;

namespace ApiGrupos.Services;

public static class ProdutoFotoReader
{
    public static ProdutoFoto Read(DbDataReader reader)
    {
        var foto = reader.IsDBNull(2) ? null : reader.GetValue(2);

        return new ProdutoFoto
        {
            Codigo = Convert.ToInt32(reader.GetValue(0)),
            Referencia = reader.IsDBNull(1) ? null : reader.GetValue(1).ToString(),
            Foto = foto is byte[] bytes ? Convert.ToBase64String(bytes) : foto?.ToString(),
            CodCor = reader.IsDBNull(3) ? null : Convert.ToInt32(reader.GetValue(3)),
            Cor = reader.IsDBNull(4) ? null : reader.GetValue(4).ToString()
        };
    }
}
