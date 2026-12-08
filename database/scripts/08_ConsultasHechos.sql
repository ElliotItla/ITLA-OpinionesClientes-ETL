/* =====================================================================
   Carga de hechos - consultas de verificación
   Ejecutar después de correr el Worker para comprobar lo cargado
   en la tabla de hechos Fact_Opinion de OpinionesClientesDW.
   ===================================================================== */
USE OpinionesClientesDW;
GO

-- 1) Total cargado y comparación con staging (opiniones distintas)
SELECT
    (SELECT COUNT(*) FROM stg.Opiniones)                                          AS FilasStaging,
    (SELECT COUNT(*) FROM (SELECT DISTINCT TipoFuente, IdOrigen FROM stg.Opiniones) x) AS OpinionesDistintasStaging,
    (SELECT COUNT(*) FROM dbo.Fact_Opinion)                                       AS FilasFact;

-- 2) Opiniones por fuente y plataforma
SELECT df.TipoFuente, df.Plataforma, COUNT(*) AS Opiniones
FROM dbo.Fact_Opinion f
JOIN dbo.Dim_Fuente df ON df.FuenteKey = f.FuenteKey
GROUP BY df.TipoFuente, df.Plataforma
ORDER BY df.TipoFuente, df.Plataforma;

-- 3) Opiniones por sentimiento y porcentaje
SELECT s.Clasificacion, COUNT(*) AS Opiniones,
       CAST(COUNT(*) * 100.0 / SUM(COUNT(*)) OVER () AS DECIMAL(5,2)) AS Porcentaje
FROM dbo.Fact_Opinion f
JOIN dbo.Dim_Sentimiento s ON s.SentimientoKey = f.SentimientoKey
GROUP BY s.Clasificacion
ORDER BY Opiniones DESC;

-- 4) Satisfacción promedio y % de satisfechos por fuente
SELECT df.TipoFuente,
       CAST(AVG(CAST(f.PuntajeSatisfaccion AS DECIMAL(5,2))) AS DECIMAL(5,2)) AS PuntajePromedio,
       CAST(AVG(CAST(f.EsSatisfecho AS DECIMAL(5,2))) * 100 AS DECIMAL(5,2))  AS PctSatisfechos
FROM dbo.Fact_Opinion f
JOIN dbo.Dim_Fuente df ON df.FuenteKey = f.FuenteKey
GROUP BY df.TipoFuente;

-- 5) Opiniones con cliente o producto Desconocido (N/D)
SELECT
    SUM(CASE WHEN c.IdClienteOrigen  = 'N/D' THEN 1 ELSE 0 END) AS ClienteDesconocido,
    SUM(CASE WHEN p.IdProductoOrigen = 'N/D' THEN 1 ELSE 0 END) AS ProductoDesconocido
FROM dbo.Fact_Opinion f
JOIN dbo.Dim_Cliente  c ON c.ClienteKey  = f.ClienteKey
JOIN dbo.Dim_Producto p ON p.ProductoKey = f.ProductoKey;

-- 6) Opiniones por año y trimestre
SELECT d.Anio, d.Trimestre, COUNT(*) AS Opiniones
FROM dbo.Fact_Opinion f
JOIN dbo.Dim_Fecha d ON d.FechaKey = f.FechaKey
GROUP BY d.Anio, d.Trimestre
ORDER BY d.Anio, d.Trimestre;

-- 7) Muestra de la tabla de hechos con sus dimensiones
SELECT TOP 10 f.OpinionKey, d.Fecha, c.Nombre AS Cliente, p.Nombre AS Producto,
       df.TipoFuente, df.Plataforma, s.Clasificacion, f.PuntajeSatisfaccion, f.Rating, f.EsSatisfecho
FROM dbo.Fact_Opinion f
JOIN dbo.Dim_Fecha       d  ON d.FechaKey        = f.FechaKey
JOIN dbo.Dim_Cliente     c  ON c.ClienteKey      = f.ClienteKey
JOIN dbo.Dim_Producto    p  ON p.ProductoKey     = f.ProductoKey
JOIN dbo.Dim_Fuente      df ON df.FuenteKey      = f.FuenteKey
JOIN dbo.Dim_Sentimiento s  ON s.SentimientoKey  = f.SentimientoKey
ORDER BY f.OpinionKey;

-- 8) Control de duplicados: debe devolver 0 filas
SELECT FuenteKey, IdOpinionOrigen, COUNT(*) AS Veces
FROM dbo.Fact_Opinion
GROUP BY FuenteKey, IdOpinionOrigen
HAVING COUNT(*) > 1;
