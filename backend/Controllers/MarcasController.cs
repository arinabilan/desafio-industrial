using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Unificacion.Api.Contracts;
using Unificacion.Api.Data;

namespace Unificacion.Api.Controllers;

[ApiController]
[Route("api/marcas")]
public class MarcasController(CatalogoRepository repo) : ControllerBase
{
    /// <summary>
    /// Buscador superior de Marca.
    /// </summary>
    /// <param name="q">Texto para filtrar por descripción de marca.</param>
    /// <param name="idEntidad">Opcional: acota a marcas que posee el proveedor (id_entidad).</param>
    [HttpGet]
    [SwaggerOperation(
        Summary = "Buscador superior de Marca",
        Description = "Lista/filtra marcas desde dbo.marcas. Si se envía idEntidad, acota a las marcas que posee dicho proveedor.")]
    [ProducesResponseType(typeof(IEnumerable<MarcaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<MarcaDto>>> Get([FromQuery] string? q = null, [FromQuery] int? idEntidad = null)
    {
        var data = await repo.GetMarcasAsync(q, idEntidad);
        return Ok(data);
    }
}
