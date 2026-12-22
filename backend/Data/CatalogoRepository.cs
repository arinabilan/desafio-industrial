using Dapper;
using Unificacion.Api.Contracts;
using Unificacion.Api.Infrastructure;

namespace Unificacion.Api.Data;

public class CatalogoRepository(DbConnectionFactory db)
{
    public async Task<IReadOnlyList<ProveedorDto>> GetProveedoresAsync(string? q, string? marca = null)
    {
        const string sql = @"
SELECT TOP 50
    e.id_entidad                       AS IdEntidad,
    LTRIM(RTRIM(e.Gana_rut))           AS Rut,
    LTRIM(RTRIM(e.abreviacion))        AS Abreviacion,
    LTRIM(RTRIM(e.razon_social))       AS RazonSocial
FROM dbo.entidad e
WHERE e.Tipo = 1
  AND e.gana_secuencia = '001'
  AND (
        @q IS NULL OR @q = ''
        OR LTRIM(RTRIM(e.abreviacion))  LIKE '%' + @q + '%'
        OR LTRIM(RTRIM(e.razon_social)) LIKE '%' + @q + '%'
        OR LTRIM(RTRIM(e.Gana_rut))     LIKE '%' + @q + '%'
  )
  AND (
        @marca IS NULL OR @marca = ''
        OR EXISTS (
            SELECT 1
            FROM dbo.tfc_vista_maestro_productos v
            WHERE v.id_entidad = e.id_entidad
              AND v.marca LIKE '%' + @marca + '%'
        )
  )
ORDER BY
    CASE WHEN @q IS NOT NULL AND @q <> '' AND LTRIM(RTRIM(e.abreviacion)) = @q THEN 0 ELSE 1 END,
    LTRIM(RTRIM(e.abreviacion));";

        await using var conn = db.Create();
        var rows = await conn.QueryAsync<ProveedorDto>(sql, new { q = Normalize(q), marca = Normalize(marca) });
        return rows.ToList();
    }

    public async Task<IReadOnlyList<MarcaDto>> GetMarcasAsync(string? q, int? idEntidad)
    {
        const string sql = @"
SELECT
    m.MAR_Codigo                        AS IdMarca,
    LTRIM(RTRIM(m.MAR_Descripcion))     AS Marca
FROM dbo.marcas m
WHERE (@q IS NULL OR @q = '' OR m.MAR_Descripcion LIKE '%' + @q + '%')
  AND (
        @idEntidad IS NULL
        OR EXISTS (
            SELECT 1
            FROM dbo.tfc_vista_maestro_productos v
            WHERE v.id_marca = m.MAR_Codigo
              AND v.id_entidad = @idEntidad
        )
  )
ORDER BY m.MAR_Descripcion;";

        await using var conn = db.Create();
        var rows = await conn.QueryAsync<MarcaDto>(sql, new { q = Normalize(q), idEntidad });
        return rows.ToList();
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
