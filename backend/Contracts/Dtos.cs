namespace Unificacion.Api.Contracts;

public record ProveedorDto(
    int IdEntidad,
    string Rut,
    string? Abreviacion,
    string RazonSocial
);

public record MarcaDto(
    int IdMarca,
    string Marca
);

public record ProductoConsultaItemDto(
    int IdProducto,
    int? IdEntidad,
    string? Seccion,
    string? Categoria,
    string? Codigo,
    string? Code,
    string? Producto,
    int? NClientes,
    string? Tipo,
    string? Situacion,
    string? Fui,
    string? Marca,
    double StockTotal,
    string? CodigoN
);

public record ProductoConsultaResponse(
    int Total,
    IReadOnlyList<ProductoConsultaItemDto> Items
);

public record ProductoPrincipalDto(
    int IdProducto,
    string? Codigo,
    string? Code,
    string? Proveedor,
    string? Producto
);

public record UnificacionItemDto(
    int IdProductoOrigen,
    int IdEntidadOrigen,
    int IdProductoDestino
);

public record UnificarRequest(
    List<UnificacionItemDto> Unificaciones
);

public record UnificarResultDto(
    int IdProductoOrigen,
    int IdProductoDestino,
    string Estado,
    string? Detalle
);

public record UnificarResponse(
    string Mensaje,
    int TotalProcesados,
    int TotalExitosos,
    int TotalFallidos,
    IReadOnlyList<UnificarResultDto> Resultados
);
