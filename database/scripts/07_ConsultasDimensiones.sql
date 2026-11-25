/* =====================================================================
   Carga de dimensiones - consultas de verificación
   Ejecutar después de correr el Worker para comprobar lo cargado
   en las dimensiones de OpinionesClientesDW.
   ===================================================================== */
USE OpinionesClientesDW;
GO

-- 1) Cantidad de filas por dimensión
SELECT 'Dim_Cliente'     AS Dimension, COUNT(*) AS Filas FROM dbo.Dim_Cliente
UNION ALL SELECT 'Dim_Producto',    COUNT(*) FROM dbo.Dim_Producto
UNION ALL SELECT 'Dim_Fecha',       COUNT(*) FROM dbo.Dim_Fecha
UNION ALL SELECT 'Dim_Fuente',      COUNT(*) FROM dbo.Dim_Fuente
UNION ALL SELECT 'Dim_Sentimiento', COUNT(*) FROM dbo.Dim_Sentimiento;

-- 2) Clientes por tipo (Registrado / No registrado / Desconocido)
SELECT TipoCliente, COUNT(*) AS Clientes FROM dbo.Dim_Cliente GROUP BY TipoCliente ORDER BY Clientes DESC;

-- 3) Productos por categoría
SELECT Categoria, COUNT(*) AS Productos FROM dbo.Dim_Producto GROUP BY Categoria ORDER BY Productos DESC;

-- 4) Rango del calendario y días por año
SELECT MIN(Fecha) AS Desde, MAX(Fecha) AS Hasta, COUNT(*) AS Dias FROM dbo.Dim_Fecha;
SELECT Anio, Trimestre, COUNT(*) AS Dias FROM dbo.Dim_Fecha GROUP BY Anio, Trimestre ORDER BY Anio, Trimestre;

-- 5) Dimensiones pequeñas completas
SELECT * FROM dbo.Dim_Fuente ORDER BY FuenteKey;
SELECT * FROM dbo.Dim_Sentimiento ORDER BY SentimientoKey;

-- 6) Muestras de las dimensiones grandes
SELECT TOP 10 * FROM dbo.Dim_Cliente  ORDER BY ClienteKey;
SELECT TOP 10 * FROM dbo.Dim_Producto ORDER BY ProductoKey;
SELECT TOP 10 * FROM dbo.Dim_Fecha    ORDER BY FechaKey;

-- 7) Control de duplicados: debe devolver 0 filas
SELECT IdClienteOrigen, COUNT(*) FROM dbo.Dim_Cliente GROUP BY IdClienteOrigen HAVING COUNT(*) > 1;
SELECT IdProductoOrigen, COUNT(*) FROM dbo.Dim_Producto GROUP BY IdProductoOrigen HAVING COUNT(*) > 1;
