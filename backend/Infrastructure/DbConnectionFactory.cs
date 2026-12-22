using Microsoft.Data.SqlClient;

namespace Unificacion.Api.Infrastructure;

public class DbConnectionFactory(IConfiguration configuration)
{
    public SqlConnection Create()
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? configuration["DB_CONNECTION_STRING"];

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "No se configuró la cadena de conexión. Defina ConnectionStrings__DefaultConnection o DB_CONNECTION_STRING.");
        }

        return new SqlConnection(connectionString);
    }
}
