using Dapper;
using Microsoft.Data.SqlClient;
using Unificacion.Api.Contracts;
using Unificacion.Api.Infrastructure;

namespace Unificacion.Api.Data;

public class ProductosRepository(DbConnectionFactory db)
{
    public async Task<ProductoConsultaResponse> ConsultarAsync(
        int? idEntidad,
        string? marca,
        int? minClientes,
        string? tipos,
        string? situaciones)
    {
        var tiposList = ParseCsv(tipos);
        var situacionesList = ParseCsv(situaciones);

        const string sql = @"
SELECT
    v.id_producto                                                AS IdProducto,
    v.id_entidad                                                 AS IdEntidad,
    v.seccion                                                    AS Seccion,
    v.categoria                                                  AS Categoria,
    v.codigo_prod                                                AS Codigo,
    v.code                                                       AS Code,
    v.descrip_prod                                               AS Producto,
    v.ncli                                                       AS NClientes,
    v.tipo_producto                                              AS Tipo,
    v.id_situacion                                               AS Situacion,
    v.fib                                                        AS Fui,
    v.marca                                                      AS Marca,
    CAST((ISNULL(v.stocke,0) + ISNULL(v.stockt2,0) + ISNULL(v.stockt7,0) + ISNULL(v.stockl3,0)) AS float) AS StockTotal,
    CAST(NULL AS varchar(20))                                    AS CodigoN
FROM dbo.tfc_vista_maestro_productos v
WHERE (@idEntidad IS NULL OR v.id_entidad = @idEntidad)
  AND (@marca IS NULL OR @marca = '' OR v.marca LIKE '%' + @marca + '%')
  AND (@minClientes IS NULL OR v.ncli >= @minClientes)
  AND (@tieneTipos = 0 OR v.tipo_producto IN @tipos)
  AND (@tieneSituaciones = 0 OR v.id_situacion IN @situaciones)
ORDER BY v.codigo_prod;";

        await using var conn = db.Create();
        var items = (await conn.QueryAsync<ProductoConsultaItemDto>(sql, new
        {
            idEntidad,
            marca = Normalize(marca),
            minClientes,
            tieneTipos = tiposList.Count > 0 ? 1 : 0,
            tipos = tiposList,
            tieneSituaciones = situacionesList.Count > 0 ? 1 : 0,
            situaciones = situacionesList
        })).ToList();

        return new ProductoConsultaResponse(items.Count, items);
    }

    public async Task<IReadOnlyList<ProductoPrincipalDto>> BuscarPrincipalesAsync(string? q, int? excluirId)
    {
        const string sql = @"
SELECT TOP 20
    v.id_producto                  AS IdProducto,
    v.codigo_prod                  AS Codigo,
    v.code                         AS Code,
    v.brand                        AS Proveedor,
    v.descrip_prod                 AS Producto
FROM dbo.tfc_vista_maestro_productos v
WHERE (@excluirId IS NULL OR v.id_producto <> @excluirId)
  AND (
        @q IS NULL OR @q = ''
        OR v.codigo_prod  LIKE '%' + @q + '%'
        OR v.code         LIKE '%' + @q + '%'
        OR v.descrip_prod LIKE '%' + @q + '%'
        OR v.brand        LIKE '%' + @q + '%'
  )
ORDER BY
    CASE WHEN @q IS NOT NULL AND @q <> '' AND v.codigo_prod = @q THEN 0 ELSE 1 END,
    v.codigo_prod;";

        await using var conn = db.Create();
        var rows = await conn.QueryAsync<ProductoPrincipalDto>(sql, new { q = Normalize(q), excluirId });
        return rows.ToList();
    }

    public async Task<UnificarResponse> UnificarAsync(UnificarRequest request)
    {
        if (request.Unificaciones is null || request.Unificaciones.Count == 0)
        {
            throw new ArgumentException("Debe enviar al menos una unificación.");
        }

        ValidarLote(request.Unificaciones);

        var resultados = new List<UnificarResultDto>();
        var exitosos = 0;

        await using var conn = (SqlConnection)db.Create();
        await conn.OpenAsync();
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

        try
        {
            await conn.ExecuteAsync("SET XACT_ABORT ON;", transaction: tx);

            foreach (var item in request.Unificaciones)
            {
                await UnificarUnoAsync(conn, tx, item);
                exitosos++;
                resultados.Add(new UnificarResultDto(
                    item.IdProductoOrigen,
                    item.IdProductoDestino,
                    "OK",
                    "Unificación aplicada correctamente."));
            }

            await tx.CommitAsync();
        }
        catch (Exception ex)
        {
            try { await tx.RollbackAsync(); } catch { /* rollback best-effort */ }
            return new UnificarResponse(
                "La transacción fue revertida. No se aplicaron cambios.",
                request.Unificaciones.Count,
                0,
                request.Unificaciones.Count,
                new[]
                {
                    new UnificarResultDto(0, 0, "ERROR", ex.Message)
                });
        }

        return new UnificarResponse(
            "Unificación completada.",
            request.Unificaciones.Count,
            exitosos,
            request.Unificaciones.Count - exitosos,
            resultados);
    }

    private static void ValidarLote(List<UnificacionItemDto> items)
    {
        var origenes = new HashSet<int>();
        var pares = new HashSet<string>();

        foreach (var item in items)
        {
            if (item.IdProductoOrigen <= 0 || item.IdProductoDestino <= 0 || item.IdEntidadOrigen <= 0)
                throw new ArgumentException("idProductoOrigen, idEntidadOrigen e idProductoDestino son obligatorios y deben ser mayores a 0.");

            if (item.IdProductoOrigen == item.IdProductoDestino)
                throw new ArgumentException($"No se permite auto-agrupación: el producto origen {item.IdProductoOrigen} es igual al destino.");

            if (!origenes.Add(item.IdProductoOrigen))
                throw new ArgumentException($"El lote contiene el producto origen {item.IdProductoOrigen} más de una vez. Cada origen debe unificarse una sola vez por lote.");

            var key = $"{item.IdProductoOrigen}|{item.IdEntidadOrigen}|{item.IdProductoDestino}";
            if (!pares.Add(key))
                throw new ArgumentException($"El lote contiene una unificación duplicada para el origen {item.IdProductoOrigen}.");
        }

        // Evita cadenas/ambigüedad dentro del mismo lote: ningún id puede actuar como origen y como destino.
        var destinos = new HashSet<int>(items.Select(x => x.IdProductoDestino));
        var interseccion = origenes.Intersect(destinos).FirstOrDefault();
        if (interseccion != 0)
            throw new ArgumentException($"El producto {interseccion} aparece como origen y como destino en el mismo lote. Procese en lotes separados.");
    }

    private static async Task UnificarUnoAsync(SqlConnection conn, SqlTransaction tx, UnificacionItemDto item)
    {
        if (item.IdProductoOrigen <= 0 || item.IdProductoDestino <= 0 || item.IdEntidadOrigen <= 0)
            throw new ArgumentException("idProductoOrigen, idEntidadOrigen e idProductoDestino son obligatorios y deben ser mayores a 0.");

        if (item.IdProductoOrigen == item.IdProductoDestino)
            throw new ArgumentException($"No se permite auto-agrupación: el producto origen {item.IdProductoOrigen} es igual al destino.");

        // Validar origen existe y pertenece al proveedor indicado (en vista maestro / rgb prioridad 1)
        const string sqlOrigen = @"
SELECT TOP 1
    v.id_producto AS IdProducto,
    v.id_entidad  AS IdEntidad,
    v.codigo_prod AS Codigo
FROM dbo.tfc_vista_maestro_productos v
WHERE v.id_producto = @idProductoOrigen;";

        var origen = await conn.QuerySingleOrDefaultAsync<dynamic>(sqlOrigen, new { item.IdProductoOrigen }, tx);
        if (origen is null)
            throw new InvalidOperationException($"El producto origen {item.IdProductoOrigen} no existe en la vista maestra o ya fue agrupado.");

        int origenEntidad = (int)origen.IdEntidad;
        if (origenEntidad != item.IdEntidadOrigen)
            throw new InvalidOperationException($"El producto origen {item.IdProductoOrigen} no pertenece al proveedor {item.IdEntidadOrigen} (proveedor actual: {origenEntidad}).");

        // Validar destino existe como producto principal (presente en vista maestra, prioridad 1)
        const string sqlDestino = @"
SELECT TOP 1
    v.id_producto  AS IdProducto,
    v.codigo_prod  AS Codigo,
    prc.codigo_prod_p AS CodigoProdP
FROM dbo.tfc_vista_maestro_productos v
LEFT JOIN dbo.tfc_productos_rgb prc
       ON prc.id_producto_s = v.id_producto
      AND prc.id_prioridad = 1
WHERE v.id_producto = @idProductoDestino;";

        var destino = await conn.QuerySingleOrDefaultAsync<dynamic>(sqlDestino, new { item.IdProductoDestino }, tx);
        if (destino is null)
            throw new InvalidOperationException($"El producto destino {item.IdProductoDestino} no existe como producto principal activo en la vista maestra.");

        string codigoProdPDelDestino = (string?)destino.CodigoProdP
            ?? throw new InvalidOperationException($"El producto destino {item.IdProductoDestino} no tiene codigo_prod_p (prioridad 1) en tfc_productos_rgb.");

        // Validar que exista la fila rgb del origen para ese proveedor (la que se va a degradar a prioridad 2)
        const string sqlRgbOrigen = @"
SELECT TOP 1 id_producto_s
FROM dbo.tfc_productos_rgb
WHERE id_producto_s = @idProductoOrigen
  AND id_entidad = @idEntidadOrigen;";

        var rgbOrigen = await conn.QuerySingleOrDefaultAsync<dynamic>(sqlRgbOrigen, new { item.IdProductoOrigen, item.IdEntidadOrigen }, tx);
        if (rgbOrigen is null)
            throw new InvalidOperationException($"No existe registro en tfc_productos_rgb para el producto origen {item.IdProductoOrigen} y proveedor {item.IdEntidadOrigen}.");

        // Paso 1: insertar en TFC_Productos_Agrupados_RGB
        const string sqlPaso1 = @"
IF NOT EXISTS (SELECT 1 FROM dbo.TFC_Productos_Agrupados_RGB WHERE id_producto = @idProductoOrigen)
BEGIN
    INSERT INTO dbo.TFC_Productos_Agrupados_RGB (id_producto, id_producto_madre, fecha_modificacion)
    VALUES (@idProductoOrigen, @idProductoDestino, GETDATE());
END
ELSE
BEGIN
    THROW 50001, 'El producto origen ya existe en TFC_Productos_Agrupados_RGB.', 1;
END";

        await conn.ExecuteAsync(sqlPaso1, new { item.IdProductoOrigen, item.IdProductoDestino }, tx);

        // Paso 2: reasignar hijos que tenían al origen como madre en Finales, luego upsert del origen
        const string sqlPaso2Reasignar = @"
UPDATE dbo.TFC_Productos_Agrupados_Finales_RGB
SET id_producto_madre = @idProductoDestino,
    fecha_modificacion = GETDATE()
WHERE id_producto_madre = @idProductoOrigen
  AND id_producto <> @idProductoOrigen;";

        await conn.ExecuteAsync(sqlPaso2Reasignar, new { item.IdProductoOrigen, item.IdProductoDestino }, tx);

        const string sqlPaso2Upsert = @"
IF EXISTS (SELECT 1 FROM dbo.TFC_Productos_Agrupados_Finales_RGB WHERE id_producto = @idProductoOrigen)
BEGIN
    UPDATE dbo.TFC_Productos_Agrupados_Finales_RGB
    SET id_producto_madre = @idProductoDestino,
        fecha_modificacion = GETDATE()
    WHERE id_producto = @idProductoOrigen;
END
ELSE
BEGIN
    INSERT INTO dbo.TFC_Productos_Agrupados_Finales_RGB (id_producto, id_producto_madre, fecha_modificacion)
    VALUES (@idProductoOrigen, @idProductoDestino, GETDATE());
END";

        await conn.ExecuteAsync(sqlPaso2Upsert, new { item.IdProductoOrigen, item.IdProductoDestino }, tx);

        // Paso 3: degradar registro rgb del proveedor 2 a prioridad 2 apuntando al producto 1
        const string sqlPaso3 = @"
UPDATE dbo.tfc_productos_rgb
SET id_prioridad   = 2,
    codigo_prod_p  = @codigoProdPDelDestino,
    id_producto_a  = @idProductoDestino,
    id_producto_s  = @idProductoDestino
WHERE id_producto_s = @idProductoOrigen
  AND id_entidad    = @idEntidadOrigen;";

        var affected = await conn.ExecuteAsync(sqlPaso3, new
        {
            codigoProdPDelDestino,
            item.IdProductoDestino,
            item.IdProductoOrigen,
            item.IdEntidadOrigen
        }, tx);

        if (affected == 0)
            throw new InvalidOperationException($"No se pudo actualizar tfc_productos_rgb para origen {item.IdProductoOrigen} y proveedor {item.IdEntidadOrigen}.");

        // Paso 4: traspasar stock bodega por bodega y dejar origen en 0
        const string sqlPaso4 = @"
DECLARE @stocke  float = 0, @stockt2 float = 0, @stockt7 float = 0, @stockl3 float = 0;

SELECT
    @stocke  = ISNULL(stocke, 0),
    @stockt2 = ISNULL(stockt2, 0),
    @stockt7 = ISNULL(stockt7, 0),
    @stockl3 = ISNULL(stockl3, 0)
FROM dbo.tfc_vista_maestro_productos_stock
WHERE id_producto = @idProductoOrigen;

IF (@stocke > 0 OR @stockt2 > 0 OR @stockt7 > 0 OR @stockl3 > 0)
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.tfc_vista_maestro_productos_stock WHERE id_producto = @idProductoDestino)
    BEGIN
        UPDATE dbo.tfc_vista_maestro_productos_stock
        SET stocke  = ISNULL(stocke, 0)  + @stocke,
            stockt2 = ISNULL(stockt2, 0) + @stockt2,
            stockt7 = ISNULL(stockt7, 0) + @stockt7,
            stockl3 = ISNULL(stockl3, 0) + @stockl3
        WHERE id_producto = @idProductoDestino;
    END
    ELSE
    BEGIN
        INSERT INTO dbo.tfc_vista_maestro_productos_stock (id_producto, stocke, stockt2, stockt7, stockl3)
        VALUES (@idProductoDestino, @stocke, @stockt2, @stockt7, @stockl3);
    END

    UPDATE dbo.tfc_vista_maestro_productos_stock
    SET stocke = 0, stockt2 = 0, stockt7 = 0, stockl3 = 0
    WHERE id_producto = @idProductoOrigen;
END";

        await conn.ExecuteAsync(sqlPaso4, new { item.IdProductoOrigen, item.IdProductoDestino }, tx);
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static List<string> ParseCsv(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return new List<string>();
        return value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
