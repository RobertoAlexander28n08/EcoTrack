# EcoTrack Core — Semana 8

Implementación esencial de control de acceso basado en roles (RBAC): ASP.NET Core 10 MVC Web API con controladores, Identity, JWT, SQLite y frontend JavaScript modular.

## Qué incluye

- Inicio y cierre de sesión; contraseña almacenada mediante ASP.NET Identity y token JWT en memoria del navegador.
- Roles base **Admin**, **Vecino** y **Reciclador** con permisos de operación.
- Gestión de usuarios, asignación de roles y CRUD de roles/permisos personalizados.
- CRUD de solicitudes con alcance por usuario y transición de estado controlada.
- Reglas de recolección por material guardadas en SQLite; Admin puede crear, editar y activar/desactivar reglas de cantidad e instrucciones.
- Tabla de puntos ecológicos por material: puntos por kg y bonos configurables, acreditados al completar una solicitud.
- Ruta y paradas persistidas en SQLite.
- Mapa interactivo de la ruta de demostración con Leaflet y OpenStreetMap; muestra puntos aproximados en Quito, no domicilios reales, y requiere conexión a Internet.
- Autorización en endpoints del backend; el filtrado de pestañas del frontend es solo usabilidad.
- Arquitectura MVC en el backend: la API recibe las solicitudes HTTP y consume el proyecto Core; el frontend HTML/JavaScript consume la API.
- Núcleo de dominio separado en `EcoTrack.Core`: entidades y reglas para solicitudes y rutas, además de permisos y roles del sistema. La API traduce los resultados del Core a respuestas HTTP y persiste los cambios.

## Archivos principales

- `index.html`, `css/styles.css`: interfaz.
- `js/main.js`, `js/api.js`, `js/admin.js`, `js/core.js`: sesión, API, interfaz RBAC y validación inmediata.
- `backend/EcoTrack.Api/Controllers`: controladores MVC para autenticación, usuarios, roles, solicitudes, rutas y salud.
- `backend/EcoTrack.Core/Domain`, `Security`: núcleo con reglas de negocio, entidades y permisos.
- `backend/EcoTrack.Api/Models`, `Data`, `Security`: modelos de Identity, persistencia y configuración de autenticación/JWT.
- `docs/especificacion-funcional.md`: requisitos y reglas del sistema.

## Ejecutar en desarrollo

### Requisitos

- .NET 10 SDK.
- Visual Studio Code y la extensión **Live Server** para servir el frontend.
- Conexión a Internet para descargar Leaflet desde jsDelivr y los mosaicos del mapa desde OpenStreetMap.

### 1. Configurar secretos locales (solo la primera vez)

La API requiere una clave JWT, una cuenta administradora inicial y, en desarrollo, dos cuentas de demostración. Se guardan con **.NET Secret Manager**, fuera del repositorio. Abre PowerShell en la carpeta raíz del proyecto y ejecuta:

```powershell
Set-Location "C:\Users\User\Downloads\Nueva carpeta\Nueva carpeta"
$project = ".\backend\EcoTrack.Api\EcoTrack.Api.csproj"
$jwtKey = [guid]::NewGuid().ToString("N") + [guid]::NewGuid().ToString("N")

dotnet user-secrets set "Jwt:Key" $jwtKey --project $project
dotnet user-secrets set "BootstrapAdmin:Email" "admin@ecotrack.local" --project $project
dotnet user-secrets set "BootstrapAdmin:Password" "EcoTrack!2026" --project $project
dotnet user-secrets set "DemoUsers:ResidentEmail" "vecino@ecotrack.local" --project $project
dotnet user-secrets set "DemoUsers:ResidentPassword" "EcoTrack!2026" --project $project
dotnet user-secrets set "DemoUsers:RecyclerEmail" "reciclador@ecotrack.local" --project $project
dotnet user-secrets set "DemoUsers:RecyclerPassword" "EcoTrack!2026" --project $project
```

La contraseña de ejemplo es solo para desarrollo local; no la reutilices ni la uses en producción. La base SQLite `backend/EcoTrack.Api/ecotrack.db` se crea automáticamente al iniciar la API.

### 2. Iniciar el backend

En la misma terminal, desde la raíz del proyecto:

```powershell
dotnet restore $project
dotnet run --project $project
```

El perfil de desarrollo inicia la API en `http://localhost:5080`. Mantén esta terminal abierta. Comprueba que responde en `http://localhost:5080/api/health`; el documento OpenAPI está disponible en `http://localhost:5080/openapi/v1.json`.

### 3. Iniciar el frontend

Abre la carpeta raíz del proyecto en VS Code. Haz clic derecho en `index.html` y selecciona **Open with Live Server**. La configuración del proyecto usa el puerto `5501`; abre `http://127.0.0.1:5501`. No abras `index.html` directamente con `file://`.

El frontend llama a la API en `http://localhost:5080/api`. Si cambias el puerto de Live Server, asegúrate de permitir ese origen en `Cors:Origins` dentro de `backend/EcoTrack.Api/appsettings.json`.

### Leaflet y el mapa

Leaflet ya está incluido en `index.html` desde el CDN jsDelivr (CSS y JavaScript, versión 1.9.4); no hace falta instalar paquetes ni crear una clave de API. Los mapas obtienen mosaicos de `tile.openstreetmap.org`, por lo que requieren Internet y deben conservar la atribución visible a OpenStreetMap.

En el formulario, el usuario selecciona el punto de recolección haciendo clic en el mapa. EcoTrack guarda latitud y longitud en la solicitud y ofrece un enlace para abrir ese punto en OpenStreetMap. Leaflet no obtiene el nombre de la calle: la referencia escrita es opcional, y no se usa un geocodificador externo. El área seleccionable es un rectángulo aproximado de Quito (latitud -0.45 a -0.04, longitud -78.65 a -78.30), no un límite administrativo oficial. El mapa de ruta mantiene sus marcadores aproximados de demostración, que no representan domicilios reales.

© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright).

### Reglas de recolección administrables

Las reglas iniciales de los materiales se guardan en la tabla SQLite `CollectionMaterialRules`. En Administración, un usuario con el permiso `collection-rules.manage` puede agregar materiales, cambiar el mínimo/máximo de kg y editar instrucciones o desactivar una regla. Al crear una solicitud, el formulario consulta las reglas activas para mostrar sus límites e instrucciones; la API vuelve a consultar la tabla y `EcoTrack.Core` rechaza materiales desactivados o cantidades fuera del rango.

La tabla `EcoPointRules` relaciona cada material con sus puntos por kg, umbral y puntos de bono. Admin puede editar y desactivar esas reglas. Los valores iniciales de demostración son 1 punto/kg y 5 puntos adicionales desde 10 kg; al completar una solicitud, el backend redondea los puntos base al entero más cercano y suma el bono si se alcanza el umbral. El total se guarda en la solicitud y el saldo del Vecino se calcula desde sus solicitudes completadas; cambiar una regla no altera puntos ya acreditados.

Para demostrarlo, edita el máximo de un material y confirma que la API rechaza una cantidad fuera del rango; luego cambia la regla de puntos, completa una solicitud como Reciclador e inicia sesión como Vecino para comprobar el saldo acreditado. Los endpoints de reglas son `GET /api/collection-rules`, `GET /api/collection-rules/manage`, `POST /api/collection-rules`, `PUT /api/collection-rules/{id}`, `GET /api/eco-point-rules/manage` y `PUT /api/eco-point-rules/{id}`. El saldo personal está en `GET /api/requests/points/balance`.

### Cuentas locales de demostración

| Rol | Usuario | Contraseña local |
| Admin | `admin@ecotrack.local` | `EcoTrack!2026` |
| Vecino | `vecino@ecotrack.local` | `EcoTrack!2026` |
| Reciclador | `reciclador@ecotrack.local` | `EcoTrack!2026` |

Estas cuentas y contraseñas son solo para desarrollo local; no las reutilices ni las despliegues.

Para detener el backend, vuelve a su terminal y presiona `Ctrl+C`.

## Límites deliberados del Core

Una API y una base SQLite local; una ruta global de muestra; tokens de una hora sin refresh; cambios de rol/permisos aplican al iniciar sesión de nuevo. Las tablas se preparan en el arranque para el entorno educativo; esto no sustituye migraciones versionadas en producción. No es un despliegue productivo ni incluye confirmación de correo, recuperación de cuenta, rutas reales o auditoría.
