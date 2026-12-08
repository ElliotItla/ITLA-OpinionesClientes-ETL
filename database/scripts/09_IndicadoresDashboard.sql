/* =====================================================================
   Tablero de Opiniones - consultas de los indicadores
   Cada consulta calcula un indicador del dashboard directamente en
   OpinionesClientesDW. Sirven para comprobar que los números que
   muestra Power BI coinciden con los datos cargados por el ETL.
   ===================================================================== */
USE OpinionesClientesDW;
GO

/* ---------------------------------------------------------------------
   TABLERO DE OPINIONES
   --------------------------------------------------------------------- */

-- 1) Tarjetas: total de opiniones, puntaje promedio y % de satisfechos
SELECT
    COUNT(*)                                                    AS TotalOpiniones,
    CAST(AVG(CAST(f.PuntajeSatisfaccion AS DECIMAL(5,2))) AS DECIMAL(5,2)) AS PuntajePromedio,
    CAST(100.0 * SUM(CASE WHEN f.PuntajeSatisfaccion >= 4 THEN 1 ELSE 0 END)
         / COUNT(*) AS DECIMAL(5,2))                            AS PorcentajeSatisfechos
FROM dbo.Fact_Opinion AS f;

-- 2) Opiniones por fuente (plataforma)
SELECT fu.Plataforma, COUNT(*) AS CantidadOpiniones
FROM dbo.Fact_Opinion AS f
JOIN dbo.Dim_Fuente   AS fu ON fu.FuenteKey = f.FuenteKey
GROUP BY fu.Plataforma
ORDER BY CantidadOpiniones DESC;

-- 3) Opiniones por sentimiento (Positiva / Neutra / Negativa)
SELECT s.Clasificacion, COUNT(*) AS CantidadOpiniones,
       CAST(100.0 * COUNT(*) / SUM(COUNT(*)) OVER () AS DECIMAL(5,2)) AS Porcentaje
FROM dbo.Fact_Opinion    AS f
JOIN dbo.Dim_Sentimiento AS s ON s.SentimientoKey = f.SentimientoKey
GROUP BY s.Clasificacion
ORDER BY CantidadOpiniones DESC;

-- 4) Opiniones por categoría de producto
SELECT p.Categoria, COUNT(*) AS CantidadOpiniones
FROM dbo.Fact_Opinion AS f
JOIN dbo.Dim_Producto AS p ON p.ProductoKey = f.ProductoKey
GROUP BY p.Categoria
ORDER BY CantidadOpiniones DESC;

-- 5) Opiniones y puntaje promedio por producto
SELECT p.Nombre AS Producto, COUNT(*) AS CantidadOpiniones,
       CAST(AVG(CAST(f.PuntajeSatisfaccion AS DECIMAL(5,2))) AS DECIMAL(5,2)) AS PuntajePromedio
FROM dbo.Fact_Opinion AS f
JOIN dbo.Dim_Producto AS p ON p.ProductoKey = f.ProductoKey
GROUP BY p.Nombre
ORDER BY CantidadOpiniones DESC;

-- 6) Opiniones por mes
SELECT d.Anio, d.Mes, d.NombreMes, COUNT(*) AS CantidadOpiniones
FROM dbo.Fact_Opinion AS f
JOIN dbo.Dim_Fecha    AS d ON d.FechaKey = f.FechaKey
GROUP BY d.Anio, d.Mes, d.NombreMes
ORDER BY d.Anio, d.Mes;

/* ---------------------------------------------------------------------
   TABLERO DE CLIENTES
   --------------------------------------------------------------------- */

-- 7) Tarjeta: total de clientes que opinaron (sin contar el miembro desconocido)
SELECT COUNT(DISTINCT f.ClienteKey) AS TotalClientes
FROM dbo.Fact_Opinion AS f
JOIN dbo.Dim_Cliente  AS c ON c.ClienteKey = f.ClienteKey
WHERE c.IdClienteOrigen <> 'N/D';

-- 8) Opiniones y clientes por tipo de cliente
SELECT c.TipoCliente,
       COUNT(*)                     AS CantidadOpiniones,
       COUNT(DISTINCT f.ClienteKey) AS TotalClientes
FROM dbo.Fact_Opinion AS f
JOIN dbo.Dim_Cliente  AS c ON c.ClienteKey = f.ClienteKey
GROUP BY c.TipoCliente
ORDER BY CantidadOpiniones DESC;

-- 9) Top 10 clientes con más opiniones
SELECT TOP 10 c.Nombre AS Cliente, COUNT(*) AS CantidadOpiniones
FROM dbo.Fact_Opinion AS f
JOIN dbo.Dim_Cliente  AS c ON c.ClienteKey = f.ClienteKey
WHERE c.IdClienteOrigen <> 'N/D'
GROUP BY c.Nombre
ORDER BY CantidadOpiniones DESC, c.Nombre;

-- 10) Puntaje promedio por tipo de cliente
SELECT c.TipoCliente,
       CAST(AVG(CAST(f.PuntajeSatisfaccion AS DECIMAL(5,2))) AS DECIMAL(5,2)) AS PuntajePromedio
FROM dbo.Fact_Opinion AS f
JOIN dbo.Dim_Cliente  AS c ON c.ClienteKey = f.ClienteKey
GROUP BY c.TipoCliente
ORDER BY PuntajePromedio DESC;
