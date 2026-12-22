using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using Unificacion.Api.Data;
using Unificacion.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Servicios
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SANDE - Unificación de Productos API",
        Version = "v1",
        Description = "API REST para unificación de productos duplicados, prioridad de proveedores y traspaso de stock."
    });
    options.EnableAnnotations();

    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }

    options.OperationFilter<UnificacionExamplesOperationFilter>();
});

var corsOrigins = builder.Configuration["Cors:AllowedOrigins"];
var allowedOrigins = (corsOrigins ?? "http://localhost:4200,http://127.0.0.1:4200")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendAngular", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddSingleton<DbConnectionFactory>();
builder.Services.AddScoped<CatalogoRepository>();
builder.Services.AddScoped<ProductosRepository>();

var app = builder.Build();

// Swagger habilitado siempre (incluido Production) por requerimiento del desafío.
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "SANDE Unificación API v1");
    options.RoutePrefix = "swagger";
});

app.UseCors("FrontendAngular");

app.MapControllers();

app.Run();

public class UnificacionExamplesOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var path = context.ApiDescription.RelativePath?.ToLowerInvariant() ?? string.Empty;

        if (path == "api/proveedores" && context.ApiDescription.HttpMethod == "GET")
        {
            operation.Parameters ??= new List<OpenApiParameter>();
            SetParamExample(operation, "q", new OpenApiString("D-OTERO"));
            SetParamExample(operation, "marca", new OpenApiString("ENERPAC"));

            operation.Responses["200"].Content["application/json"].Example = new OpenApiArray
            {
                new OpenApiObject
                {
                    ["idEntidad"] = new OpenApiInteger(10983),
                    ["rut"] = new OpenApiString("76100333-K"),
                    ["abreviacion"] = new OpenApiString("D-OTERO D"),
                    ["razonSocial"] = new OpenApiString("D-OTERO D")
                }
            };
        }
        else if (path == "api/marcas" && context.ApiDescription.HttpMethod == "GET")
        {
            var q = operation.Parameters?.FirstOrDefault(p => p.Name == "q");
            if (q is not null) q.Example = new OpenApiString("ENERPAC");
            var idEntidad = operation.Parameters?.FirstOrDefault(p => p.Name == "idEntidad");
            if (idEntidad is not null) idEntidad.Example = new OpenApiInteger(10983);

            operation.Responses["200"].Content["application/json"].Example = new OpenApiArray
            {
                new OpenApiObject
                {
                    ["idMarca"] = new OpenApiInteger(68),
                    ["marca"] = new OpenApiString("ENERPAC")
                }
            };
        }
        else if (path == "api/productos/consulta" && context.ApiDescription.HttpMethod == "GET")
        {
            SetParamExample(operation, "idEntidad", new OpenApiInteger(10983));
            SetParamExample(operation, "marca", new OpenApiString("ENERPAC"));
            SetParamExample(operation, "minClientes", new OpenApiInteger(0));
            SetParamExample(operation, "tipos", new OpenApiString("G,P,R,S"));
            SetParamExample(operation, "situaciones", new OpenApiString("#,A,C,D,I"));

            operation.Responses["200"].Content["application/json"].Example = new OpenApiObject
            {
                ["total"] = new OpenApiInteger(13),
                ["items"] = new OpenApiArray
                {
                    new OpenApiObject
                    {
                        ["idProducto"] = new OpenApiInteger(675212),
                        ["idEntidad"] = new OpenApiInteger(10983),
                        ["seccion"] = new OpenApiString("HIDRAULICA"),
                        ["categoria"] = new OpenApiString("CILINDRO HIDRAULICO SIMPLE ACCION"),
                        ["codigo"] = new OpenApiString("RC506-O"),
                        ["code"] = new OpenApiString("RC506-O"),
                        ["producto"] = new OpenApiString("CILINDRO HIDRAULICO SIMPLE ACCION 50T 6.25\"C"),
                        ["nClientes"] = new OpenApiInteger(1),
                        ["tipo"] = new OpenApiString("P"),
                        ["situacion"] = new OpenApiString("I"),
                        ["fui"] = new OpenApiString("2609"),
                        ["marca"] = new OpenApiString("ENERPAC"),
                        ["stockTotal"] = new OpenApiDouble(4),
                        ["codigoN"] = new OpenApiNull()
                    }
                }
            };
        }
        else if (path == "api/productos/principales/buscar" && context.ApiDescription.HttpMethod == "GET")
        {
            SetParamExample(operation, "q", new OpenApiString("RC506"));
            SetParamExample(operation, "excluirId", new OpenApiInteger(675212));

            operation.Responses["200"].Content["application/json"].Example = new OpenApiArray
            {
                new OpenApiObject
                {
                    ["idProducto"] = new OpenApiInteger(2142),
                    ["codigo"] = new OpenApiString("RC506"),
                    ["code"] = new OpenApiString("RC-506"),
                    ["proveedor"] = new OpenApiString("ENERPAC"),
                    ["producto"] = new OpenApiString("CILINDRO HIDRAULICO SIMPLE ACCION 50T 6.25\"C")
                }
            };
        }
        else if (path == "api/productos/unificar" && context.ApiDescription.HttpMethod == "POST")
        {
            if (operation.RequestBody?.Content is not null &&
                operation.RequestBody.Content.TryGetValue("application/json", out var mediaType))
            {
                mediaType.Example = new OpenApiObject
                {
                    ["unificaciones"] = new OpenApiArray
                    {
                        new OpenApiObject
                        {
                            ["idProductoOrigen"] = new OpenApiInteger(675212),
                            ["idEntidadOrigen"] = new OpenApiInteger(10983),
                            ["idProductoDestino"] = new OpenApiInteger(2142)
                        }
                    }
                };
            }

            if (operation.Responses.TryGetValue("200", out var ok) &&
                ok.Content.TryGetValue("application/json", out var okMedia))
            {
                okMedia.Example = new OpenApiObject
                {
                    ["mensaje"] = new OpenApiString("Unificación completada."),
                    ["totalProcesados"] = new OpenApiInteger(1),
                    ["totalExitosos"] = new OpenApiInteger(1),
                    ["totalFallidos"] = new OpenApiInteger(0),
                    ["resultados"] = new OpenApiArray
                    {
                        new OpenApiObject
                        {
                            ["idProductoOrigen"] = new OpenApiInteger(675212),
                            ["idProductoDestino"] = new OpenApiInteger(2142),
                            ["estado"] = new OpenApiString("OK"),
                            ["detalle"] = new OpenApiString("Unificación aplicada correctamente.")
                        }
                    }
                };
            }
        }
    }

    private static void SetParamExample(OpenApiOperation operation, string name, IOpenApiAny example)
    {
        var p = operation.Parameters?.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
        if (p is not null) p.Example = example;
    }
}
