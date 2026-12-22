# SANDE - Unificación de productos duplicados

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![C# Web API](https://img.shields.io/badge/C%23-Web%20API-239120?style=for-the-badge&logo=csharp&logoColor=white)](https://learn.microsoft.com/aspnet/core/web-api)
[![Dapper](https://img.shields.io/badge/Dapper-ORM-1E90FF?style=for-the-badge)](https://github.com/DapperLib/Dapper)
[![SQL Server](https://img.shields.io/badge/SQL%20Server-base%20de%20datos-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/sql-server)
[![Angular](https://img.shields.io/badge/Angular-18-DD0031?style=for-the-badge&logo=angular&logoColor=white)](https://angular.dev/)
[![Swagger](https://img.shields.io/badge/Swagger-OpenAPI-85EA2D?style=for-the-badge&logo=swagger&logoColor=black)](https://swagger.io/)
[![Nginx](https://img.shields.io/badge/Nginx-reverse%20proxy-009639?style=for-the-badge&logo=nginx&logoColor=white)](https://nginx.org/)
[![Docker Compose](https://img.shields.io/badge/Docker-Compose-2496ED?style=for-the-badge&logo=docker&logoColor=white)](https://docs.docker.com/compose/)

## Resumen ejecutivo

Esta solución aborda el problema de productos duplicados en el maestro de SANDE, donde un mismo ítem puede existir con códigos distintos según el proveedor. La aplicación permite identificar duplicados, seleccionar un producto principal y ejecutar la unificación de forma controlada y trazable.

- **Filtrado combinado** — búsqueda por marca, proveedor, cantidad mínima de clientes, tipo de producto y situación.
- **Consulta consolidada** — grilla con datos clave del producto (código, descripción, marca, stock total, clientes y situación) para análisis operativo.
- **Selección de producto principal** — autocompletado en línea por `CODIGO N` para definir el destino de la unificación sin recargar la página.
- **Unificación transaccional** — ejecución atómica en SQL Server con validaciones de negocio y reversión total ante cualquier error.
- **API documentada** — endpoints REST disponibles y probables desde Swagger UI.
- **Despliegue reproducible** — ejecución local y ejecución con Docker Compose usando la misma base de código.

## Arquitectura y estructura del repositorio

```text
.
├── backend/                         # API REST .NET 8 (C#, Dapper, SQL Server)
│   ├── Contracts/                   # DTOs de request/response
│   ├── Controllers/                 # Endpoints REST
│   ├── Data/                        # Repositorios y lógica SQL/transaccional
│   ├── Infrastructure/              # Fábrica de conexión a SQL Server
│   ├── scripts/                     # Scripts SQL de verificación y dry-run
│   ├── Dockerfile
│   ├── Program.cs
│   └── appsettings.json
├── frontend/                        # Aplicación Angular (standalone)
│   ├── src/
│   │   ├── app/                     # Pantalla principal, servicio API y modelos
│   │   └── environments/            # Configuración de apiBaseUrl por entorno
│   ├── nginx.conf                   # SPA routing + proxy /api hacia backend
│   └── Dockerfile
├── docker-compose.yml               # Orquestación frontend + backend
├── enunciado_de_desafio.md
└── README.md
```

## Prerrequisitos

### Opción A: ejecución con Docker

- **Git** — para clonar el repositorio.
- **Docker Desktop / Docker Compose** — para construir y levantar los contenedores.
- **Conectividad de red** — salida habilitada al puerto `1433` (SQL Server de la base de datos del desafío).

### Opción B: ejecución local sin Docker

- **.NET 8 SDK** — para compilar y ejecutar el backend.
- **Node.js 20+ y npm** — para instalar dependencias y ejecutar el frontend Angular.
- **Conectividad de red** — salida habilitada al puerto `1433` (SQL Server de la base de datos del desafío).

## Ejecución desde cero

### 1. Clonar el repositorio

```bash
git clone <URL_DEL_REPOSITORIO>
cd desafio-industrial
```

### Opción A (recomendada): Docker Compose

Levantar la solución completa (build + ejecución):

```bash
docker compose up --build
```

Para ejecutar en segundo plano:

```bash
docker compose up --build -d
```

Para detener y eliminar contenedores:

```bash
docker compose down
```

URLs finales:

- **Frontend (UI):** http://localhost:4200
- **Backend (API):** http://localhost:5039
- **Swagger UI:** http://localhost:5039/swagger
- **OpenAPI JSON:** http://localhost:5039/swagger/v1/swagger.json

La cadena de conexión a SQL Server se puede sobrescribir mediante la variable de entorno `ConnectionStrings__DefaultConnection` (el `docker-compose.yml` incluye un valor por defecto para el desafío). Ejemplo en PowerShell:

```powershell
$env:ConnectionStrings__DefaultConnection="Server=<host>,1433;Database=<db>;User Id=<user>;Password=<password>;Encrypt=True;TrustServerCertificate=True;"
docker compose up --build
```

Notas:

- El frontend en Docker consume la API por rutas relativas (`/api/...`) y Nginx hace proxy hacia el backend, evitando problemas de CORS.
- El backend expone Swagger siempre (incluido entorno `Production`).

### Opción B: desarrollo local (sin Docker)

#### Terminal 1: backend

```powershell
cd backend
dotnet restore
dotnet run --urls http://localhost:5039
```

Backend disponible en `http://localhost:5039` (Swagger en `http://localhost:5039/swagger`).

#### Terminal 2: frontend

```powershell
cd frontend
npm install
npx ng serve --port 4200
```

Frontend disponible en `http://localhost:4200`.

Notas:

- En desarrollo local, el frontend usa `frontend/src/environments/environment.development.ts` con `apiBaseUrl: http://localhost:5039`.
- El backend permite CORS para `http://localhost:4200` y `http://127.0.0.1:4200` (configurable por `Cors:AllowedOrigins`).

## Documentación y pruebas con Swagger UI

Swagger está habilitado siempre en el backend (también en `Production`).

Cómo acceder:

- **Con Docker o en local:** abrir `http://localhost:5039/swagger`
- **Especificación OpenAPI (JSON):** `http://localhost:5039/swagger/v1/swagger.json`

Cómo probar un endpoint desde el navegador:

1. Abrir Swagger UI en `http://localhost:5039/swagger`.
2. Desplegar un endpoint (por ejemplo `GET /api/productos/consulta`).
3. Pulsar **Try it out**.
4. Completar parámetros de ejemplo (por ejemplo `marca=ENERPAC`, `idEntidad=10983`, `minClientes=0`, `tipos=G,P,R,S`, `situaciones=#,A,C,D,I`).
5. Pulsar **Execute** y revisar la respuesta (código HTTP, cuerpo JSON y URL efectiva).

Advertencia importante:

- `POST /api/productos/unificar` **modifica datos reales** en la base de datos configurada. Usarlo solo con datos controlados y comprendiendo el impacto. Para validación segura de la lógica SQL existe un script de dry-run con `ROLLBACK` (ver sección de scripts).

## Especificación de endpoints REST

| Método | Endpoint | Parámetros principales | Función |
|---|---|---|---|
| `GET` | `/api/proveedores` | `q` (opcional), `marca` (opcional) | Lista proveedores por abreviación/razón social/RUT, con filtro opcional por marca. |
| `GET` | `/api/marcas` | `q` (opcional), `idEntidad` (opcional) | Lista marcas (catálogo) con filtro opcional por proveedor. |
| `GET` | `/api/productos/consulta` | `idEntidad`, `marca`, `minClientes`, `tipos`, `situaciones` | Consulta productos candidatos a unificación desde la vista maestra (incluye stock total). |
| `GET` | `/api/productos/principales/buscar` | `q` (obligatorio), `excluirId` (opcional) | Busca productos principales activos para seleccionar el `CODIGO N` destino. |
| `POST` | `/api/productos/unificar` | Body JSON: `unificaciones[]` (`idProductoOrigen`, `idEntidadOrigen`, `idProductoDestino`) | Aplica la unificación en lote dentro de una transacción SQL atómica. |

## Lógica transaccional y validaciones

La unificación se ejecuta en `POST /api/productos/unificar` con una transacción única por lote (`BeginTransactionAsync` + `COMMIT` / `ROLLBACK`).

Validaciones previas (antes y durante la ejecución):

- El lote debe contener al menos una unificación.
- Cada ítem debe incluir IDs válidos (`idProductoOrigen`, `idEntidadOrigen`, `idProductoDestino` > 0).
- No se permite auto-agrupación (`idProductoOrigen == idProductoDestino`).
- No se permiten duplicados de origen dentro del mismo lote.
- No se permite que un mismo producto actúe como origen y destino en el mismo lote.
- El producto origen debe existir en la vista maestra y pertenecer al proveedor indicado.
- El producto destino debe existir como producto principal activo (prioridad 1) y tener `codigo_prod_p` válido.

Ejecución SQL (por cada ítem, dentro de la misma transacción):

- `SET XACT_ABORT ON` para abortar la transacción ante errores de ejecución.
- **Paso 1 (agrupados):** inserta en `TFC_Productos_Agrupados_RGB` el vínculo origen -> destino (si el origen ya existe, falla).
- **Paso 2 (finales / reasignación):** reasigna hijos cuyo `id_producto_madre` sea el origen hacia el destino y realiza UPSERT del origen en `TFC_Productos_Agrupados_Finales_RGB`.
- **Paso 3 (RGB / prioridad):** obtiene `codigo_prod_p` del destino (prioridad 1) y actualiza la fila del origen/proveedor en `tfc_productos_rgb` para dejarla como prioridad 2 apuntando al producto principal.
- **Paso 4 (stock):** lee stock del origen (`ISNULL` por bodega), suma al destino (insert/update según exista) y deja el stock del origen en cero.

Ante cualquier error, se ejecuta `ROLLBACK` y la API responde con error, evitando cambios parciales.

## Scripts de verificación

- `backend/scripts/schema_check.sql` — consulta de verificación de esquema real (tablas/columnas usadas por la solución).
- `backend/scripts/dry_run_unificar.sql` — prueba manual de la lógica de unificación en una transacción con `ROLLBACK` (no persiste cambios), útil para validar comportamiento en la base real de forma segura.
