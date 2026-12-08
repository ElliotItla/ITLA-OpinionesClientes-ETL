# Guía: Tablero de Opiniones en Power BI

Base de datos: `OpinionesClientesDW` en `ELLIOTKLIQUEA\SQLEXPRESS`.
Resultado: un archivo `Tablero_Opiniones.pbix` con dos páginas, **Tablero de Opiniones** y **Tablero de Clientes**, con el mismo estilo del ejemplo del profesor.

## 1. Conectar Power BI al DataWarehouse

1. Abrir Power BI Desktop → **Obtener datos** → **SQL Server**.
2. Servidor: `ELLIOTKLIQUEA\SQLEXPRESS` · Base de datos: `OpinionesClientesDW` · Modo: **Importar**.
3. Si pide credenciales, elegir **Windows** → "Usar mis credenciales actuales".
4. Marcar las 6 tablas: `Fact_Opinion`, `Dim_Cliente`, `Dim_Producto`, `Dim_Fecha`, `Dim_Fuente`, `Dim_Sentimiento` → **Cargar**.

## 2. Revisar las relaciones (vista Modelo)

Power BI normalmente crea solas las relaciones por las claves foráneas. Confirmar que existan estas cinco, todas de **uno a varios** (1 en la dimensión, * en la tabla de hechos):

| Dimensión | Columna | Fact_Opinion |
|---|---|---|
| Dim_Cliente | ClienteKey | ClienteKey |
| Dim_Producto | ProductoKey | ProductoKey |
| Dim_Fecha | FechaKey | FechaKey |
| Dim_Fuente | FuenteKey | FuenteKey |
| Dim_Sentimiento | SentimientoKey | SentimientoKey |

Si falta alguna, arrastrar la columna de la dimensión sobre la columna de `Fact_Opinion`.

## 3. Crear las medidas

En la vista Informe, clic derecho sobre `Fact_Opinion` → **Nueva medida**, y pegar una por una:

```DAX
Cantidad Opiniones = COUNTROWS ( Fact_Opinion )
```

```DAX
Puntaje Promedio = AVERAGE ( Fact_Opinion[PuntajeSatisfaccion] )
```

```DAX
% Satisfechos =
DIVIDE (
    CALCULATE ( COUNTROWS ( Fact_Opinion ), Fact_Opinion[PuntajeSatisfaccion] >= 4 ),
    COUNTROWS ( Fact_Opinion )
)
```

```DAX
Total Clientes =
CALCULATE (
    DISTINCTCOUNT ( Fact_Opinion[ClienteKey] ),
    Dim_Cliente[IdClienteOrigen] <> "N/D"
)
```

Formato: `Puntaje Promedio` con 2 decimales; `% Satisfechos` en formato **Porcentaje** con 1 decimal.

Para que los meses salgan en orden: en la tabla `Dim_Fecha`, seleccionar la columna `NombreMes` → **Herramientas de columnas** → **Ordenar por columna** → `Mes`.

## 4. Página 1: "Tablero de Opiniones"

Renombrar la página como **Tablero de Opiniones** y poner un **cuadro de texto** arriba con ese título (letra grande, negrita).

| Visual | Tipo | Configuración |
|---|---|---|
| Total de opiniones | Tarjeta | Campo: `Cantidad Opiniones` |
| Puntaje promedio | Tarjeta | Campo: `Puntaje Promedio` |
| % satisfechos | Tarjeta | Campo: `% Satisfechos` |
| Opiniones por fuente | Gráfico de columnas agrupadas | Eje X: `Dim_Fuente[Plataforma]` · Eje Y: `Cantidad Opiniones` |
| Opiniones por sentimiento | Gráfico circular (o anillo) | Leyenda: `Dim_Sentimiento[Clasificacion]` · Valores: `Cantidad Opiniones` · Etiquetas: valor y porcentaje |
| Opiniones por categoría | Gráfico de columnas agrupadas | Eje X: `Dim_Producto[Categoria]` · Eje Y: `Cantidad Opiniones` |
| Opiniones por producto | Gráfico de columnas agrupadas | Eje X: `Dim_Producto[Nombre]` · Eje Y: `Cantidad Opiniones` (ordenar descendente; Power BI agrega la barra de desplazamiento como en el ejemplo) |
| Opiniones por mes | Gráfico de líneas | Eje X: `Dim_Fecha[Anio]` y `Dim_Fecha[NombreMes]` · Eje Y: `Cantidad Opiniones` |

Distribución sugerida (igual que el ejemplo): tarjetas a la izquierda, dos gráficos arriba a la derecha y dos o tres abajo.

## 5. Página 2: "Tablero de Clientes"

Agregar una página nueva, renombrarla **Tablero de Clientes** y poner el título.

| Visual | Tipo | Configuración |
|---|---|---|
| Total de clientes | Tarjeta | Campo: `Total Clientes` |
| Top 10 clientes | Gráfico de barras agrupadas (horizontal) | Eje Y: `Dim_Cliente[Nombre]` · Eje X: `Cantidad Opiniones` · Panel Filtros → Nombre → **N superior** = 10 por `Cantidad Opiniones` |
| Clientes por tipo | Gráfico circular | Leyenda: `Dim_Cliente[TipoCliente]` · Valores: `Total Clientes` (o `Cantidad Opiniones`) |
| Satisfacción por tipo de cliente | Gráfico de columnas agrupadas | Eje X: `Dim_Cliente[TipoCliente]` · Eje Y: `Puntaje Promedio` |

En el Top 10, excluir al cliente "Desconocido": panel Filtros → `Dim_Cliente[IdClienteOrigen]` → desmarcar `N/D`.

## 6. Comprobar los números

Ejecutar `database/scripts/09_IndicadoresDashboard.sql` en SSMS. Los totales de cada consulta deben coincidir con lo que muestra cada visual (por ejemplo, la consulta 1 con las tres tarjetas).

## 7. Capturas para el informe

1. Guardar el archivo como `docs/dashboard/Tablero_Opiniones.pbix`.
2. Tomar una captura de cada página completa (Win + Shift + S).
3. Pegarlas en el informe Word en los espacios marcados, llenar la portada y exportar a PDF.
