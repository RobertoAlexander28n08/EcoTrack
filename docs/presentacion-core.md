# Presentación — EcoTrack: aplicación web propia, responsive y segura

**Semana 8 · Presentación de 5 minutos**  
**Tema:** desarrollo de una aplicación web propia con diseño responsive, reglas de negocio y control de acceso

---

## Diapositiva 1 — El problema

### ¿Cómo evitamos que cualquier usuario haga cualquier cosa?

- Una interfaz puede ocultar opciones, pero eso no protege los datos.
- Cada operación debe comprobar identidad y permisos en el servidor.
- EcoTrack aplica esta idea al registro de reciclaje y a la gestión de usuarios.

**Guion:** “El objetivo no es solo esconder botones. Queremos que una persona pueda usar únicamente las operaciones que corresponden a su perfil, incluso si intenta llamar directamente a la API.”

---

## Diapositiva 2 — ¿Qué construimos?

### Una plataforma de reciclaje coordinado

- Inicio de sesión con ASP.NET Identity y token JWT.
- Roles y permisos almacenados en SQLite.
- Solicitudes de recolección con datos persistentes.
- Rutas y paradas con validación de operaciones.
- Reporte por material que relaciona reglas y solicitudes completadas para resumir kilos y puntos.
- Interfaz propia que cambia según los permisos del usuario y se adapta a pantallas pequeñas.

**Guion:** “EcoTrack es una aplicación web que desarrollé para coordinar recolecciones de reciclaje. Integra una interfaz propia, una API, reglas de negocio y persistencia.”

---

## Diapositiva 3 — Diseño web: Flexbox, Grid y responsive

### Técnicas aplicadas en la interfaz

- **Flexbox:** alinea elementos en una dimensión. Se usa, por ejemplo, en `.hero`, `.topbar`, `.request` y `.stop`.
- **CSS Grid:** organiza contenido en filas y columnas. `.content` distribuye paneles; `.form-grid` estructura los campos.
- **Media queries:** en `styles.css`, los cortes de 760 px y 500 px reorganizan paneles, formularios, pestañas y controles para móvil.

**Demostración:** mostrar la aplicación en escritorio y reducir el ancho del navegador para ver cómo cambia la distribución.

**Importante para sustentar:** los estilos actuales están escritos en CSS plano y no siguen la convención BEM; tampoco usan Sass/mixins. No presentarlos como implementados. Para una siguiente iteración se propone renombrar, por ejemplo, `.hero-copy` a `.hero__copy` y centralizar los breakpoints en un mixin Sass reutilizable.

**Guion:** “Usé Flexbox para alinear componentes en una dirección y Grid para distribuir paneles y formularios en dos dimensiones. Las media queries ajustan el diseño en pantallas pequeñas. La retroalimentación también recomienda BEM y mixins de Sass; esos dos puntos quedan como una mejora pendiente, no como algo que ya esté en el código.”

---

## Diapositiva 4 — Arquitectura

```text
Navegador
  HTML + CSS + JavaScript modular
  ├─ main.js coordina la interfaz
  ├─ api.js envía solicitudes y conserva el JWT en memoria
  └─ oculta secciones sin permiso para mejorar la experiencia
             │ HTTP + Bearer JWT
             ▼
ASP.NET Core MVC Web API
  ├─ valida firma, emisor, audiencia y expiración
  ├─ Controllers: Auth, Users, Roles, Requests, Routes y Reports
  ├─ autoriza cada acción por permiso
  ├─ EcoTrack.Core: reglas de solicitudes, rutas, roles y permisos
  └─ ASP.NET Identity + Entity Framework Core ── SQLite
```

**Guion:** “El proyecto EcoTrack.Core contiene reglas como las transiciones de estado y el ciclo de una ruta. La API MVC recibe las peticiones, valida autorización, aplica esas reglas y persiste los cambios en SQLite. El frontend consume la API; `main.js` coordina la interfaz. ASP.NET Core es el framework sobre el que corre la API.”

---

## Diapositiva 5 — Roles y permisos

| Rol | Puede hacer |
|---|---|
| **Admin** | Gestionar usuarios, roles, solicitudes y rutas. |
| **Vecino** | Crear solicitudes y consultar únicamente las propias. |
| **Reciclador** | Consultar solicitudes comunitarias, avanzar estados y gestionar la ruta. |

Los permisos describen acciones, por ejemplo `requests.create`, `requests.read.all` y `routes.manage`.

**Guion:** “Los roles agrupan permisos. Así podemos cambiar el perfil de una cuenta sin duplicar la lógica de autorización en cada pantalla.”

---

## Diapositiva 6 — Flujo de seguridad

1. El usuario envía correo y contraseña al login.
2. Identity verifica la contraseña y aplica bloqueo temporal por intentos fallidos.
3. La API emite un JWT firmado con identidad, roles y permisos.
4. El frontend muestra las secciones permitidas y envía el token como Bearer.
5. Cada endpoint comprueba el permiso requerido.
6. Para solicitudes, además se aplica el alcance: el vecino solo recibe las propias.

**Guion:** “La autorización se prueba en el backend. Aunque el usuario manipule el frontend, el servidor sigue respondiendo 403 si no tiene permiso.”

---

## Diapositiva 7 — Reglas del dominio

- Material, rango de kg e instrucciones se consultan desde la tabla `CollectionMaterialRules`; Admin puede cambiar las reglas sin modificar código.
- La solicitud se rechaza si el material está desactivado o la cantidad incumple el rango de su regla.
- Al completar, `EcoPointRules` calcula puntos por kg y aplica el bono configurable; el resultado queda guardado en la solicitud.
- El reporte recorre las reglas de material, las relaciona con `EcoPointRules` por `CollectionMaterialRuleId` y compara el material con solicitudes completadas; agrupa la cantidad y los puntos acreditados.
- La ubicación seleccionada en el mapa debe estar dentro del área aproximada de Quito.
- Una solicitud inicia como **Programada**.
- El estado solo avanza **Programada → En camino → Completada**.
- Una parada solo se registra después de iniciar la ruta.
- No se puede finalizar la ruta si quedan paradas pendientes.
- Los permisos desconocidos se rechazan; los roles base están protegidos.

**Guion:** “El frontend puede validar para dar feedback, pero la regla definitiva está en la capa de dominio de EcoTrack.Core y se ejecuta desde la API. Así no dependemos de que el navegador se comporte correctamente.”

---

## Diapositiva 8 — Demostración en vivo

### Recorrido sugerido

1. Abrir el enlace desplegado y comprobar que la aplicación responde.
2. Entrar como **Admin**, crear un usuario de prueba con rol **Vecino** y mostrar las tablas de reglas.
3. Iniciar sesión con ese Vecino, crear una solicitud y verificarla en Seguimiento.
4. Como **Reciclador**, completar la solicitud; volver como Admin y actualizar el reporte por material.
5. Señalar cómo cambian las solicitudes completadas, los kg y los puntos del material correspondiente.

**Guion:** “Creo el usuario desde Administración y registro una solicitud con esa cuenta. El Reciclador la completa y después vuelvo al reporte. La fila del material muestra los datos agregados; el código relaciona las tablas por el material y por el identificador de su regla, no usa valores escritos a mano.”

---

## Diapositiva 9 — Resultado, reflexión y siguientes pasos

### Resultado

- Acceso autenticado y autorización por permisos en servidor.
- Usuarios, roles, solicitudes y rutas persistidos en SQLite.
- Frontend conectado a la API y adaptado a permisos.
- Interfaz responsive implementada con Flexbox, Grid y media queries.
- Compilación del backend validada con `dotnet build`.

### Alcance y siguientes mejoras

- Es para demostración local, no para producción.
- Hay una ruta global de muestra; no existe asignación real de recicladores.
- La selección del mapa guarda coordenadas elegidas y requiere Internet para cargar OpenStreetMap; no obtiene automáticamente el nombre de la calle ni verifica números de domicilio. La ruta mantiene marcadores aproximados de demostración.
- El token dura una hora y no hay renovación automática.
- No hay recuperación de cuenta, confirmación de correo ni auditoría.
- Para completar la retroalimentación de estilos, falta adoptar BEM de forma consistente y migrar estilos seleccionados a Sass con mixins reutilizables.
- La base se inicializa para desarrollo; antes de producción se requieren migraciones, HTTPS y secretos de despliegue.

**Guion:** “El proyecto ya demuestra una aplicación completa y varias técnicas de diseño responsive. También identifico con honestidad lo pendiente: BEM y Sass con mixins. Mi siguiente iteración sería refactorizar los nombres de clase y reutilizar los breakpoints, además de continuar con las mejoras del backend.”

---

## Recorrido breve por el código (1–2 minutos)

Después de explicar la arquitectura, muestra estos fragmentos en el editor. No hace falta leer el código línea por línea: explica qué responsabilidad resuelve cada parte.

### 1. Registro MVC y políticas de autorización

Abre [`Program.cs`](../backend/EcoTrack.Api/Program.cs). Señala `AddControllers()`, el registro de políticas y `MapControllers()`:

```csharp
builder.Services.AddControllers();

builder.Services.AddAuthorization(options =>
{
    foreach (var permission in Permissions.All)
        options.AddPolicy(permission, policy => policy.RequireClaim("permission", permission));
});

// Más abajo, en la configuración de la aplicación:
app.MapControllers();
```

**Explicación:** “Aquí registramos los controladores y creamos una política para cada permiso conocido. Luego, cada acción puede exigir la política que le corresponde.”

### 2. Reglas y permisos del Core

Abre [`CollectionRequest.cs`](../backend/EcoTrack.Core/Domain/CollectionRequest.cs) y muestra `Create()` o `AdvanceTo()`. Luego, si quieres explicar RBAC, abre [`Permissions.cs`](../backend/EcoTrack.Core/Security/Permissions.cs):

```csharp
public void AdvanceTo(string? nextStatus)
{
    var normalizedStatus = nextStatus?.Trim() ?? "";
    var canAdvance = (Status, normalizedStatus) is
        ("Programada", "En camino") or ("En camino", "Completada");
    if (!canAdvance)
        throw new DomainRuleException(
            DomainRuleErrorKind.Conflict,
            "La solicitud solo puede avanzar de Programada a En camino y luego a Completada.");

    Status = normalizedStatus;
}
```

**Explicación:** “Aquí vive la regla que limita la transición de estados. El controlador no decide el flujo; llama al Core y convierte el error de dominio en una respuesta HTTP. En `Permissions.cs`, los permisos se agrupan en roles base para que la API autorice los endpoints.”

### 3. Permiso y propiedad de los datos

Abre [`RequestsController.cs`](../backend/EcoTrack.Api/Controllers/RequestsController.cs) y muestra `GetAll()`:

```csharp
[Authorize(Policy = Permissions.RequestsRead)]
public async Task<IActionResult> GetAll()
{
    IQueryable<CollectionRequest> requests =
        database.CollectionRequests.AsNoTracking();

    if (!User.HasClaim("permission", Permissions.RequestsReadAll))
    {
        var userId = User.FindFirst("sub")?.Value;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        requests = requests.Where(request => request.UserId == userId);
    }
```

**Explicación:** “La API exige permiso y filtra en el servidor. Si el usuario no tiene permiso para ver todas las solicitudes, solo consulta las que pertenecen a su identidad autenticada.”

### 4. Ciclo de una ruta

Abre [`CollectionRoute.cs`](../backend/EcoTrack.Core/Domain/CollectionRoute.cs). Señala `Start()`, `CompleteStop()` y `Finish()`.

**Explicación:** “El Core impide completar una parada antes de iniciar la ruta y no permite finalizarla con paradas pendientes. `RoutesController` carga la ruta, invoca estos métodos y guarda el resultado.”

### 5. Reporte que cruza tablas

Abre [`ReportsController.cs`](../backend/EcoTrack.Api/Controllers/ReportsController.cs) y señala el `join` de reglas y `matchingRequests`:

```csharp
join pointsRule in database.EcoPointRules
    on materialRule.Id equals pointsRule.CollectionMaterialRuleId
join request in completedRequests
    on materialRule.Material equals request.Material into matchingRequests
...
matchingRequests.Count(),
matchingRequests.Sum(request => (double?)request.Quantity) ?? 0d,
matchingRequests.Sum(request => (int?)request.EcoPointsAwarded) ?? 0
```

**Explicación:** “La consulta recorre cada material, busca su regla de puntos por identificador y agrupa solo solicitudes completadas cuyo material coincide. Así genera un resumen de cantidad, kilos y puntos desde datos persistidos, no desde valores fijos.”

### 6. Inicio de sesión (opcional)

Si hay tiempo, muestra [`AuthController.cs`](../backend/EcoTrack.Api/Controllers/AuthController.cs): valida entradas vacías, Identity comprueba la contraseña y aplica bloqueo ante intentos fallidos; después se crea el JWT.

### 7. Técnicas CSS aplicadas y mejora propuesta

Abre [`styles.css`](../css/styles.css) y muestra evidencia concreta:

```css
.hero { display: flex; align-items: center; justify-content: space-between; }
.content { display: grid; grid-template-columns: minmax(0, 1.35fr) minmax(250px, .75fr); }

@media (max-width: 760px) {
  .content { grid-template-columns: 1fr; }
}
```

**Explicación:** “Flexbox alinea elementos en una fila o columna; Grid organiza áreas en dos dimensiones; las media queries cambian la composición según el ancho de pantalla. Aquí puedo demostrarlo reduciendo el navegador.”

**BEM y Sass:** el código actual no usa una nomenclatura BEM ni Sass. BEM separa bloque, elemento (`__`) y modificador (`--`); por ejemplo, `.hero-copy` podría ser `.hero__copy` y `.button.secondary` podría convertirse en `.button--secondary`. Un mixin Sass permitiría reutilizar los breakpoints:

```scss
@mixin below($width) {
  @media (max-width: $width) {
    @content;
  }
}

@include below(760px) {
  .content { grid-template-columns: 1fr; }
}
```

Presenta este fragmento solo como propuesta para una siguiente iteración; no está implementado en el repositorio actual.

**Consejo para la demo:** prepara los archivos antes de presentar, aumenta el tamaño de letra y muestra solo estos métodos. No hace falta escribir ni modificar código en vivo.

## Preguntas que podrían hacer

**¿Por qué ocultar controles si la API ya valida permisos?**  
Para que cada perfil encuentre solo las funciones relevantes. Es usabilidad, no una barrera de seguridad.

**¿Qué diferencia hay entre rol y permiso?**  
El permiso autoriza una acción específica; el rol es un conjunto de permisos asignado a una cuenta.

**¿Qué técnicas de CSS sí están implementadas?**  
Flexbox en componentes de alineación, Grid en paneles y formularios, y media queries para adaptar el diseño a pantallas de hasta 760 px y 500 px.

**¿El proyecto ya usa BEM y mixins de Sass?**  
No. Usa CSS plano y clases descriptivas. Ambos son mejoras pendientes; no se debe afirmar que ya están aplicados.

**¿Qué significa BEM?**  
Es una convención para nombrar bloques, elementos y modificadores. Por ejemplo: `.hero`, `.hero__copy` y `.button--secondary`.

**¿Qué es un mixin de Sass?**  
Es un bloque reutilizable de estilos que se incorpora con `@include` y puede recibir parámetros. En EcoTrack serviría para compartir breakpoints responsive; el ejemplo del recorrido de código es una propuesta, no parte del CSS actual.

**¿Dónde se protege la solicitud del vecino?**  
La API toma la identidad del JWT y filtra por su propietario. No acepta un `userId` del navegador para decidir qué puede consultar.

**¿Qué cambiarían antes de producción?**  
HTTPS, clave JWT aleatoria en un gestor de secretos, migraciones y backups, renovación/revocación de sesiones, recuperación de cuenta, auditoría y pruebas automatizadas.

---

## Preparación rápida

- Iniciar API: `dotnet run --project backend/EcoTrack.Api/EcoTrack.Api.csproj`
- Configurar los secretos de desarrollo una vez, siguiendo la sección de ejecución de `README.md`.
- Abrir la carpeta raíz del proyecto en VS Code y usar **Open with Live Server** sobre `index.html`; el puerto configurado es 5501.
- URL del frontend: `http://127.0.0.1:5501/`. No agregar `/Nueva%20carpeta/` si Live Server sirve directamente la raíz.
- Verificar API: `http://localhost:5080/api/health`
- Cuentas de demo locales y límites: revisar <span style="color: #0078D4"><code>README.md</code></span>.
- Antes de entrar a la demo, prueba una vez el diseño en escritorio y móvil; muestra `styles.css` como evidencia de Flexbox, Grid y media queries.
- No mostrar ni reutilizar las cuentas demo fuera del entorno local.

## Guion oral de cinco minutos
0:00–0:40 | Introducción
“Buenos días. Presento EcoTrack, el MVP de una aplicación web propia para coordinar solicitudes de recolección y rutas de reciclaje. Mostraré el sistema desplegado y explicaré cómo sus reglas y datos se reflejan en el funcionamiento. La defensa se realiza en un grupo de máximo dos personas y compartiré el enlace de la grabación de Teams como evidencia.

Una precisión: ASP.NET Core es el framework; EcoTrack.Core es el proyecto C# donde viven reglas del dominio. El archivo JavaScript <span style="color: #0078D4"><code>core.js</code></span> solo apoya la validación del frontend.”

0:40–1:20 | Qué hace el sistema
“EcoTrack permite iniciar sesión con distintos perfiles: Administrador, Vecino y Reciclador. El Vecino registra y consulta sus solicitudes; el Reciclador puede consultar solicitudes comunitarias y gestionar rutas; el Administrador gestiona usuarios, roles y permisos.

La interfaz está desarrollada con HTML, CSS y JavaScript. <span style="color: #0078D4"><code>main.js</code></span> coordina las acciones de pantalla y <span style="color: #0078D4"><code>api.js</code></span> envía las peticiones. El backend es una API web con controladores MVC, autenticación de ASP.NET Identity, tokens JWT y persistencia en SQLite.”

1:20–2:05 | Diseño responsive y técnicas CSS
“En <span style="color: #0078D4"><code>styles.css</code></span> apliqué tres técnicas en esta interfaz: Flexbox en <code>.hero</code> y <code>.topbar</code> para alinear elementos; Grid en <code>.content</code> y <code>.form-grid</code> para organizar paneles y campos; y media queries de 760 y 500 píxeles para adaptar la distribución a pantallas pequeñas. Lo demostraré reduciendo el ancho del navegador.

También tomo en cuenta la recomendación de BEM y Sass: todavía no están implementados. En una siguiente iteración, <code>.hero-copy</code> podría renombrarse como <code>.hero__copy</code> siguiendo BEM, y un mixin de Sass podría reutilizar los breakpoints con <code>@include</code>. Así distingo lo que ya demuestra el proyecto de lo que queda como mejora.”

2:05–3:00 | Reglas de negocio
“Las reglas de negocio están en el proyecto <span style="color: #0078D4"><code>EcoTrack.Core.csproj</code></span>. Su responsabilidad principal es definir las condiciones que deben cumplir las operaciones.

En <span style="color: #0078D4"><code>CollectionMaterialRule.cs</code></span> se valida que cada regla tenga un material, un mínimo y máximo coherentes e instrucciones válidas. Las reglas concretas se guardan en la tabla SQLite <code>CollectionMaterialRules</code>; no están quemadas como una lista fija. Admin puede agregar materiales o cambiar su rango e instrucciones desde la interfaz.

En <span style="color: #0078D4"><code>CollectionRequest.cs</code></span> se aplica la regla activa que corresponde al material: por ejemplo, si Admin baja el máximo de electrónicos, una solicitud que supera ese nuevo límite se rechaza en el servidor. También se validan las coordenadas dentro del área aproximada de Quito. La ubicación viene del punto elegido en el mapa; la referencia escrita es opcional. El estado pasa de Programada a En camino y después a Completada; no puede saltarse pasos.

Al completar, la API consulta la tabla <code>EcoPointRules</code>. Por ejemplo, con 1 punto por kg, umbral de 10 kg y bono de 5, una recolección de 12 kg acredita 17 puntos. El resultado se guarda en la solicitud para conservar el historial; la pantalla de Seguimiento suma los puntos completados del Vecino.

El reporte administrativo relaciona las reglas con las solicitudes completadas por material y resume solicitudes, kilos y puntos acreditados.

En <span style="color: #0078D4"><code>CollectionRoute.cs</code></span> se controlan las reglas de la ruta: debe iniciarse antes de registrar paradas y no se puede finalizar hasta completar todas. <span style="color: #0078D4"><code>DomainRuleException.cs</code></span> representa los errores cuando una operación incumple una regla.

Además, <span style="color: #0078D4"><code>Permissions.cs</code></span> reúne los permisos y roles base. Parte de la administración de usuarios y roles, sin embargo, sigue implementada en la API.”

3:00–4:30 | Demostración
“Ahora mostraré el flujo desde el enlace desplegado.”

Acción: inicia sesión como Admin, abre Administración y crea un usuario de prueba con rol Vecino.
Di: “Ingreso los datos desde la interfaz administrativa. Al guardar, la API MVC aplica las validaciones y persiste el usuario.”

Acción: actualiza la lista de usuarios para mostrar el nuevo registro; cierra sesión e inicia con la cuenta de prueba.
Di: “El usuario sigue apareciendo después de actualizar la lista y puede iniciar sesión con el rol asignado.”

Acción: crea una solicitud con esa cuenta seleccionando un punto en el mapa y ábrela en Seguimiento.
Di: “La solicitud queda guardada con latitud y longitud, y visible para su propietario. Puedo abrir el punto en OpenStreetMap; el sistema guarda coordenadas, no convierte el punto en nombre de calle.”

Acción: como Admin, cambia el máximo de una regla en Administración; vuelve a Vecino e intenta ingresar una cantidad superior y otra válida.
Di: “El formulario obtiene el rango de la tabla y avisa al usuario. Además, el backend consulta la misma regla: aunque se manipule la petición, no acepta una cantidad fuera del rango.”

Acción: como Admin, ajusta la regla de puntos, por ejemplo a 1 punto/kg y 5 puntos de bono desde 10 kg. Inicia sesión como Reciclador, avanza la solicitud a En camino y luego a Completada; finalmente vuelve a Vecino y muestra el saldo.
Di: “La solicitud de 12 kg recibe 17 puntos: 12 por kg más 5 de bono. El valor queda guardado y se suma al saldo del Vecino; la API controla la transición y hace el cálculo con la regla de SQLite.”

4:30–5:00 | Cierre
“En resumen, EcoTrack coordina solicitudes y rutas con reglas aplicadas en el servidor. La API MVC recibe las peticiones, comprueba los permisos, utiliza las reglas del dominio y guarda los resultados en SQLite. El frontend presenta las funciones según el usuario, pero la autoridad está en el servidor.

El sistema demuestra Flexbox, Grid y media queries en una aplicación funcional propia. Como siguiente mejora funcional, se podría ordenar automáticamente la ruta del reciclador según las coordenadas de las solicitudes pendientes. BEM y Sass con mixins reutilizables también quedan como mejoras de presentación. Gracias.”