/*
  DRY-RUN de unificación (NO PERSISTE CAMBIOS)
  Caso real: D-OTERO D + ENERPAC
    Origen : 673646 (RCH123-O, id_entidad 10983)
    Destino: 36259  (RCH123,  ENERPAC principal)

  Ejecuta los 4 pasos dentro de una transacción y hace ROLLBACK al final.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @id_producto_2 INT = 673646; -- origen (D-OTERO D)
DECLARE @id_entidad_2  INT = 10983;
DECLARE @id_producto_1 INT = 36259;  -- destino principal (RCH123)

PRINT '=== ESTADO ANTES ===';
SELECT 'ANTES_ORIGEN_VISTA' tag, id_producto, codigo_prod, id_entidad, brand, stocke, stockt2, stockt7, stockl3
FROM dbo.tfc_vista_maestro_productos WHERE id_producto = @id_producto_2;
SELECT 'ANTES_DESTINO_VISTA' tag, id_producto, codigo_prod, id_entidad, brand, stocke, stockt2, stockt7, stockl3
FROM dbo.tfc_vista_maestro_productos WHERE id_producto = @id_producto_1;
SELECT 'ANTES_ORIGEN_RGB' tag, id_entidad, id_producto_s, id_producto_a, id_prioridad, LTRIM(RTRIM(codigo_prod_p)) codigo_prod_p
FROM dbo.tfc_productos_rgb WHERE id_producto_s = @id_producto_2 AND id_entidad = @id_entidad_2;
SELECT 'ANTES_DESTINO_RGB_P1' tag, id_entidad, id_producto_s, id_producto_a, id_prioridad, LTRIM(RTRIM(codigo_prod_p)) codigo_prod_p
FROM dbo.tfc_productos_rgb WHERE id_producto_s = @id_producto_1 AND id_prioridad = 1;
SELECT 'ANTES_ORIGEN_STOCK' tag, * FROM dbo.tfc_vista_maestro_productos_stock WHERE id_producto = @id_producto_2;
SELECT 'ANTES_DESTINO_STOCK' tag, * FROM dbo.tfc_vista_maestro_productos_stock WHERE id_producto = @id_producto_1;

BEGIN TRAN;

-- Validación destino principal (prioridad 1)
DECLARE @codigo_prod_p_1 CHAR(20);
SELECT TOP 1 @codigo_prod_p_1 = codigo_prod_p
FROM dbo.tfc_productos_rgb
WHERE id_producto_s = @id_producto_1 AND id_prioridad = 1;

IF @codigo_prod_p_1 IS NULL
BEGIN
    RAISERROR('Destino no tiene codigo_prod_p prioridad 1', 16, 1);
    ROLLBACK TRAN;
    RETURN;
END

-- PASO 1: Agrupados_RGB
IF NOT EXISTS (SELECT 1 FROM dbo.TFC_Productos_Agrupados_RGB WHERE id_producto = @id_producto_2)
BEGIN
    INSERT INTO dbo.TFC_Productos_Agrupados_RGB (id_producto, id_producto_madre, fecha_modificacion)
    VALUES (@id_producto_2, @id_producto_1, GETDATE());
END
ELSE
BEGIN
    RAISERROR('Origen ya existe en TFC_Productos_Agrupados_RGB', 16, 1);
    ROLLBACK TRAN;
    RETURN;
END

-- PASO 2: Reasignar nietos en Finales y upsert del origen
UPDATE dbo.TFC_Productos_Agrupados_Finales_RGB
SET id_producto_madre = @id_producto_1,
    fecha_modificacion = GETDATE()
WHERE id_producto_madre = @id_producto_2
  AND id_producto <> @id_producto_2;

IF EXISTS (SELECT 1 FROM dbo.TFC_Productos_Agrupados_Finales_RGB WHERE id_producto = @id_producto_2)
BEGIN
    UPDATE dbo.TFC_Productos_Agrupados_Finales_RGB
    SET id_producto_madre = @id_producto_1,
        fecha_modificacion = GETDATE()
    WHERE id_producto = @id_producto_2;
END
ELSE
BEGIN
    INSERT INTO dbo.TFC_Productos_Agrupados_Finales_RGB (id_producto, id_producto_madre, fecha_modificacion)
    VALUES (@id_producto_2, @id_producto_1, GETDATE());
END

-- PASO 3: degradar RGB origen a prioridad 2 apuntando al destino
UPDATE dbo.tfc_productos_rgb
SET id_prioridad  = 2,
    codigo_prod_p = @codigo_prod_p_1,
    id_producto_a = @id_producto_1,
    id_producto_s = @id_producto_1
WHERE id_producto_s = @id_producto_2
  AND id_entidad    = @id_entidad_2;

IF @@ROWCOUNT = 0
BEGIN
    RAISERROR('No se actualizó tfc_productos_rgb del origen/proveedor', 16, 1);
    ROLLBACK TRAN;
    RETURN;
END

-- PASO 4: traspaso de stock
DECLARE @stocke float = 0, @stockt2 float = 0, @stockt7 float = 0, @stockl3 float = 0;
SELECT
    @stocke  = ISNULL(stocke, 0),
    @stockt2 = ISNULL(stockt2, 0),
    @stockt7 = ISNULL(stockt7, 0),
    @stockl3 = ISNULL(stockl3, 0)
FROM dbo.tfc_vista_maestro_productos_stock
WHERE id_producto = @id_producto_2;

IF (@stocke > 0 OR @stockt2 > 0 OR @stockt7 > 0 OR @stockl3 > 0)
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.tfc_vista_maestro_productos_stock WHERE id_producto = @id_producto_1)
    BEGIN
        UPDATE dbo.tfc_vista_maestro_productos_stock
        SET stocke  = ISNULL(stocke, 0)  + @stocke,
            stockt2 = ISNULL(stockt2, 0) + @stockt2,
            stockt7 = ISNULL(stockt7, 0) + @stockt7,
            stockl3 = ISNULL(stockl3, 0) + @stockl3
        WHERE id_producto = @id_producto_1;
    END
    ELSE
    BEGIN
        INSERT INTO dbo.tfc_vista_maestro_productos_stock (id_producto, stocke, stockt2, stockt7, stockl3)
        VALUES (@id_producto_1, @stocke, @stockt2, @stockt7, @stockl3);
    END

    UPDATE dbo.tfc_vista_maestro_productos_stock
    SET stocke = 0, stockt2 = 0, stockt7 = 0, stockl3 = 0
    WHERE id_producto = @id_producto_2;
END

PRINT '=== ESTADO DENTRO DE LA TRANSACCION (antes de ROLLBACK) ===';
SELECT 'TX_AGRUPADOS_RGB' tag, * FROM dbo.TFC_Productos_Agrupados_RGB WHERE id_producto = @id_producto_2;
SELECT 'TX_FINALES_RGB' tag, * FROM dbo.TFC_Productos_Agrupados_Finales_RGB WHERE id_producto = @id_producto_2;
SELECT 'TX_ORIGEN_RGB' tag, id_entidad, id_producto_s, id_producto_a, id_prioridad, LTRIM(RTRIM(codigo_prod_p)) codigo_prod_p
FROM dbo.tfc_productos_rgb WHERE id_entidad = @id_entidad_2 AND (id_producto_s = @id_producto_2 OR id_producto_a = @id_producto_2 OR id_producto_s = @id_producto_1);
SELECT 'TX_ORIGEN_STOCK' tag, * FROM dbo.tfc_vista_maestro_productos_stock WHERE id_producto = @id_producto_2;
SELECT 'TX_DESTINO_STOCK' tag, * FROM dbo.tfc_vista_maestro_productos_stock WHERE id_producto = @id_producto_1;
SELECT 'TX_ORIGEN_VISIBLE_EN_VISTA' tag, COUNT(*) cnt FROM dbo.tfc_vista_maestro_productos WHERE id_producto = @id_producto_2;

ROLLBACK TRAN;

PRINT '=== ESTADO DESPUES DE ROLLBACK (debe quedar intacto) ===';
SELECT 'POST_AGRUPADOS_RGB' tag, COUNT(*) cnt FROM dbo.TFC_Productos_Agrupados_RGB WHERE id_producto = @id_producto_2;
SELECT 'POST_FINALES_RGB' tag, COUNT(*) cnt FROM dbo.TFC_Productos_Agrupados_Finales_RGB WHERE id_producto = @id_producto_2;
SELECT 'POST_ORIGEN_RGB' tag, id_entidad, id_producto_s, id_producto_a, id_prioridad, LTRIM(RTRIM(codigo_prod_p)) codigo_prod_p
FROM dbo.tfc_productos_rgb WHERE id_producto_s = @id_producto_2 AND id_entidad = @id_entidad_2;
SELECT 'POST_ORIGEN_STOCK' tag, * FROM dbo.tfc_vista_maestro_productos_stock WHERE id_producto = @id_producto_2;
SELECT 'POST_DESTINO_STOCK' tag, * FROM dbo.tfc_vista_maestro_productos_stock WHERE id_producto = @id_producto_1;
SELECT 'POST_ORIGEN_VISIBLE_EN_VISTA' tag, COUNT(*) cnt FROM dbo.tfc_vista_maestro_productos WHERE id_producto = @id_producto_2;
