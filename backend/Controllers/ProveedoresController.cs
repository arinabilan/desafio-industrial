using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Unificacion.Api.Contracts;
using Unificacion.Api.Data;

namespace Unificacion.Api.Controllers;

[ApiController]
[Route("api/proveedores")]
public class ProveedoresController(CatalogoRepository repo) : ControllerBase
{
    /// <summary>
    /// Selector Supplier (S): lista proveedores desde dbo.entidad.
    /// </summary>
    /// <param name="q">Texto a buscar por abreviación, razón social o RUT.</param>
    /// <param name="marca">Opcional: acota a proveedores que tienen productos de la marca indicada.</param>
    [HttpGet]
    [SwaggerOperation(
        Summary = "Selector Supplier (S)",
        Description = "Pobla el buscador de proveedor consultando dbo.entidad (Tipo = 1 y gana_secuencia = '001'). Si se envía marca, acota a proveedores con productos de esa marca en la vista maestra.")]
    [ProducesResponseType(typeof(IEnumerable<ProveedorDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ProveedorDto>>> Get([FromQuery] string? q = null, [FromQuery] string? marca = null)
    {
        var data = await repo.GetProveedoresAsync(q, marca);
        return Ok(data);
    }
}
