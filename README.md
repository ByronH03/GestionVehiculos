# Gestión de Vehículos · RA1

Proyecto final del RA1 de Byron Hugo Castillo.

Aplicación .NET para gestionar vehículos con una API REST protegida con JWT, dos persistencias (DataSet en memoria y EF Core con MySQL), importación del dataset de Kaggle «Car Features and MSRP», consultas en lenguaje natural por MCP (reglas y LLM) y dos clientes: consola y WPF.

## Proyectos

- `GestionVehiculos.Dominio`: modelo `Vehiculo` e interfaz `IVehiculoRepository`
- `GestionVehiculos.Persistencia`: repositorio con DataSet y repositorio con EF Core + MySQL
- `GestionVehiculos.Api`: API REST con login JWT y cliente MCP
- `GestionVehiculos.Mcp`: servidor MCP por STDIO
- `GestionVehiculos.Cliente`: biblioteca compartida para llamar a la API
- `GestionVehiculos.Consola`: cliente de consola
- `GestionVehiculos.Wpf`: cliente WPF (MDI)
- `GestionVehiculos.Tests`: pruebas unitarias

## Capturas

### WPF

Inicio de sesión

![Login WPF](capturas/01_wpf_login.png)

Configuración e importación de Kaggle

![Configuración](capturas/02_wpf_configuracion_importacion.png)

Listado (Master)

![Master](capturas/03_wpf_master_listado.png)

Confirmación al eliminar

![Eliminar](capturas/04_wpf_confirmar_eliminar.png)

Ficha nueva (Detail)

![Nuevo vehículo](capturas/05_wpf_detail_nuevo.png)

Editar ficha (Detail)

![Editar vehículo](capturas/06_wpf_detail_editar.png)

Consulta MCP resuelta por reglas

![MCP reglas](capturas/07_wpf_mcp_reglas.png)

Consulta MCP resuelta por el LLM

![MCP LLM](capturas/08_wpf_mcp_llm.png)

### Consola

Menú e inicio de sesión

![Menú consola](capturas/09_consola_menu_login.png)

Listado de vehículos

![Listado consola](capturas/10_consola_listado.png)

Consulta MCP

![MCP consola](capturas/11_consola_mcp.png)
