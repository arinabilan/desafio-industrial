using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Unificacion.Api.Contracts;
using Unificacion.Api.Data;

namespace Unificacion.Api.Controllers;

[ApiController]
[Route("api/productos")]
public class ProductosController(ProductosRepository repo) : ControllerBase
{
    /// <summary>
    /// Acción Lupa: consulta de grilla de productos duplicados/candidatos.
    /// </summary>
    /// <param name="idEntidad">Id del proveedor (Supplier S) seleccionado.</param>
    /// <param name="marca">Nombre (o parte) de la marca para filtrar.</param>
    /// <param name="minClientes">Filtro #C: mínimo de clientes (ncli &gt;= valor).</param>
    /// <param name="tipos">Tipos separados por coma. Ej: G,P,R,S</param>
    /// <param name="situaciones">Situaciones separadas por coma. Ej: #,A,C,D,I</param>
    [HttpGet("consulta")]
    [SwaggerOperation(
        Summary = "Acción Lupa (consulta de grilla)",
        Description = "Consulta dbo.tfc_vista_maestro_productos aplicando filtros activos (Supplier, Marca, ncli >= #C, tipo_producto IN, id_situacion IN). Retorna total y filas para la grilla.")]
    [ProducesResponseType(typeof(ProductoConsultaResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProductoConsultaResponse>> Consulta(
        [FromQuery] int? idEntidad = null,
        [FromQuery] string? marca = null,
        [FromQuery] int? minClientes = null,
        [FromQuery] string? tipos = null,
        [FromQuery] string? situaciones = null)
    {
        var result = await repo.ConsultarAsync(idEntidad, marca, minClientes, tipos, situaciones);
        return Ok(result);
    }

    /// <summary>
    /// Autocomplete celda CODIGO N.
    /// </summary>
    /// <param name="q">Texto a buscar (código, code proveedor, descripción o marca/proveedor).</param>
    /// <param name="excluirId">Id del producto origen para impedir auto-agrupación en la sugerencia.</param>
    [HttpGet("principales/buscar")]
    [SwaggerOperation(
        Summary = "Autocomplete celda CODIGO N",
        Description = "Busca códigos principales activos (prioridad 1) en dbo.tfc_vista_maestro_productos para autocompletar el CODIGO N, excluyendo el producto origen.")]
    [ProducesResponseType(typeof(IEnumerable<ProductoPrincipalDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ProductoPrincipalDto>>> BuscarPrincipales(
        [FromQuery] string? q = null,
        [FromQuery] int? excluirId = null)
    {
        var result = await repo.BuscarPrincipalesAsync(q, excluirId);
        return Ok(result);
    }

    /// <summary>
    /// Acción Diskette: guarda unificaciones de forma transaccional.
    /// </summary>
    [HttpPost("unificar")]
    [SwaggerOperation(
        Summary = "Acción Diskette (guardado transaccional)",
        Description = "Recibe filas con CODIGO N asignado y ejecuta la unificación en una transacción SQL atómica (BEGIN TRAN/COMMIT/ROLLBACK). Valida auto-agrupación y existencia del destino como producto principal.")]
    [ProducesResponseType(typeof(UnificarResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(UnificarResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UnificarResponse>> Unificar([FromBody] UnificarRequest request)
    {
        try
        {
            var result = await repo.UnificarAsync(request);
            if (result.TotalFallidos > 0 && result.TotalExitosos == 0)
                return BadRequest(result);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new UnificarResponse(ex.Message, 0, 0, 0, Array.Empty<UnificarResultDto>()));
        }
    }
}
