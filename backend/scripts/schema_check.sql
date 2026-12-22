/*
  Verificación de esquema real contra la BD del desafío.
  Uso:
    sqlcmd -S db82943.public.databaseasp.net,1433 -d db82943 -U db82943 -P <PASSWORD> -C -i backend/scripts/schema_check.sql
  O con variables de entorno (ver schema_check.ps1).
*/
SET NOCOUNT ON;

PRINT '=== COLUMNAS DE TABLAS/VISTA RELEVANTES ===';
SELECT TABLE_SCHEMA,
       TABLE_NAME,
       COLUMN_NAME,
       DATA_TYPE,
       CHARACTER_MAXIMUM_LENGTH,
       IS_NULLABLE,
       ORDINAL_POSITION
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME IN (
    'tfc_vista_maestro_productos',
    'entidad',
    'marcas',
    'tfc_productos_rgb',
    'tfc_vista_maestro_productos_stock',
    'TFC_Productos_Agrupados_RGB',
    'TFC_Productos_Agrupados_Finales_RGB',
    'Productos'
)
ORDER BY TABLE_NAME, ORDINAL_POSITION;

PRINT '';
PRINT '=== DEFINICION VISTA tfc_vista_maestro_productos ===';
EXEC sp_helptext 'dbo.tfc_vista_maestro_productos';

PRINT '';
PRINT '=== MUESTRA RC506 (caso del enunciado) ===';
SELECT TOP 10 id_producto, codigo_prod, code, marca, brand, id_entidad,
       id_situacion, tipo_producto, ncli, fib, stocke, stockt2, stockt7, stockl3
FROM dbo.tfc_vista_maestro_productos
WHERE codigo_prod LIKE '%RC506%'
ORDER BY codigo_prod;
