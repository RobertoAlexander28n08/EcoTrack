# Especificación funcional — EcoTrack Core RBAC

**Versión:** 1.0  
**Estado:** MVP educativo funcional — API ASP.NET Core MVC  
**Fecha:** 26 de noviembre de 2026

## 1. Propósito

EcoTrack Core implementa autenticación y control de acceso basado en roles para solicitudes de recolección reciclable. La autorización se aplica en el backend; el frontend refleja permisos para facilitar el uso. Es una implementación local educativa, no un servicio operativo de recolección.

## 2. Alcance

### Incluido

- Inicio de sesión con ASP.NET Identity y token JWT de corta duración.
- Gestión de usuarios, roles y permisos en SQLite.
- Roles base Admin, Vecino y Reciclador, más roles personalizados.
- CRUD de solicitudes, estado de recolección y filtrado por propietario.
- Inicio de ruta, registro de paradas y finalización.
- Pestañas y controles visibles según los permisos; endpoints protegidos independientemente de la interfaz.

### Fuera del alcance

- Recuperación y confirmación de cuenta, refresh tokens y MFA.
- Navegación GPS en tiempo real, optimización de rutas o geocodificación de direcciones.
- Notificaciones, pagos, chat, evidencia fotográfica o informes.
- Despliegue productivo, auditoría y backups.

## 3. Actores

| Actor | Responsabilidad en el MVP |
|---|---|
| Vecino | Registrar solicitudes y consultar solo sus propias solicitudes. |
| Reciclador | Consultar solicitudes comunitarias, cambiar su estado y gestionar la ruta de demostración. |
| Administrador | Gestionar usuarios, asignar roles, administrar roles personalizados/permisos y operar el resto del sistema. |

La identidad se valida en cada endpoint protegido mediante un JWT firmado por la API.

## 4. Roles y permisos

Los permisos se expresan como `recurso.acción`. Se encuentran centralizados en `backend/EcoTrack.Core/Security/Permissions.cs`.

| Rol base | Permisos principales |
|---|---|
| Admin | Todos: usuarios, roles, solicitudes y rutas. |
| Vecino | `requests.read`, `requests.create`; la API limita la lectura a sus propios registros. |
| Reciclador | `requests.read`, `requests.read.all`, `requests.status.update`, `routes.read`, `routes.manage`. |

Permisos de gestión: `users.read/create/update/delete`, `roles.read/create/update/delete`, `roles.permissions.manage`; `requests.read/read.all/create/status.update/delete`; `routes.read/manage`. Los roles base están protegidos contra borrado, renombrado y cambio de permisos. Un rol personalizado puede recibir únicamente permisos conocidos.

## 5. Requisitos funcionales

### RF-01 — Autenticación

El usuario inicia sesión con correo y contraseña. La API responde con JWT de 60 minutos, roles y permisos efectivos. Las contraseñas las gestiona Identity; se exige longitud mínima de 10 y complejidad, con bloqueo temporal tras intentos fallidos. El token solo vive en memoria del frontend y se elimina al cerrar sesión.

### RF-02 — Usuarios y roles

Un administrador autorizado puede crear, consultar, modificar y borrar usuarios, asignar uno o más roles, crear roles personalizados, modificar su nombre/permisos y borrar roles no asignados. No se permite quitar o borrar al último administrador ni eliminar la propia cuenta en sesión. El backend comprueba permisos y entradas en todas las operaciones.

### RF-03 — Crear solicitud

El sistema debe permitir seleccionar un material habilitado, ingresar la cantidad aproximada en kg y elegir el punto de recolección en un mapa Leaflet. Puede añadirse una referencia escrita opcional; el sistema guarda la latitud y longitud elegidas. Los materiales, rangos de cantidad e instrucciones provienen de reglas activas almacenadas en SQLite. Tras validar en cliente y servidor contra la regla del material, crea una solicitud persistida con propietario, estado **Programada** y fecha UTC.

**Materiales iniciales:** Plástico; Papel y cartón; Vidrio; Metal; Electrónicos; Otro reciclable. Se pueden agregar, modificar o desactivar desde Administración.

**Validaciones:** material requerido y activo; cantidad dentro del mínimo y máximo configurados para ese material (los límites de regla deben estar entre 0,1 y 1000 kg); coordenadas requeridas y dentro del área aproximada de servicio de Quito; referencia opcional de hasta 120 caracteres; descripción de hasta 240 caracteres. La ubicación se guarda como coordenadas, no se realiza geocodificación inversa ni se verifica un número de domicilio. La validación de cantidad/material y coordenadas se aplica en el dominio/API, no solo en el formulario.

### RF-03A — Administrar reglas de recolección

Un usuario con el permiso `collection-rules.manage` puede crear reglas de material y editar el rango de kg, instrucciones y estado activo. No se permite más de una regla por material, incluso si cambia el uso de mayúsculas/minúsculas. Las reglas se guardan en `CollectionMaterialRules`; los cambios afectan solicitudes nuevas y no reescriben el historial.

### RF-04 — Consultar, actualizar y borrar solicitudes

El sistema muestra identificador, material, cantidad, referencia opcional, coordenadas, fecha y estado. Vecino solo recibe sus solicitudes; Reciclador/Admin pueden consultar el conjunto según su permiso. El usuario autorizado puede abrir la ubicación seleccionada en OpenStreetMap, avanzar estado de **Programada** a **En camino** a **Completada**, borrar registros solo con permiso específico y ver mensaje de lista vacía.

### RF-05 — Consultar e iniciar ruta

El sistema muestra las rutas y paradas almacenadas. Un usuario con `routes.manage` inicia una ruta y registra paradas pendientes. La ruta de demostración incluye un mapa interactivo con Leaflet y teselas de OpenStreetMap. Sus marcadores usan coordenadas aproximadas en Quito para fines visuales y no representan domicilios reales. La selección de ubicación de una solicitud es independiente y guarda las coordenadas elegidas. La cartografía requiere conexión a Internet.

### RF-06 — Registrar parada y finalizar

Al registrar una parada, la API la marca recogida y actualiza el conteo. La ruta solo puede finalizar cuando todas sus paradas estén registradas.

### RF-07 — Persistencia y recuperación

Identity, solicitudes, reglas de materiales, reglas de puntos, roles, permisos y rutas se persisten en SQLite. El arranque crea las tablas si no existen y siembra roles, reglas iniciales, cuentas locales y una ruta de muestra. El uso de `EnsureCreated` es para desarrollo; no sustituye migraciones en producción.

### RF-08 — Navegación por permiso

La navegación muestra solo secciones permitidas por el token y permite operar por teclado. Este filtro no sustituye autorización en la API.

## 6. Reglas de negocio

1. Cada solicitud tiene identificador GUID generado por el backend.
2. Una solicitud nueva empieza con estado Programada.
3. Solo se puede registrar una parada mientras la ruta está iniciada; una parada ya recogida no puede registrarse otra vez.
4. La ruta solo puede finalizar cuando todas sus paradas estén atendidas.
5. El Vecino solo puede consultar solicitudes cuyo propietario coincide con su identidad autenticada.
6. La API valida permisos, propiedad y transiciones; no confía en la interfaz ni en permisos enviados por el cliente.
7. El cambio de roles/permisos se refleja en un token nuevo; la sesión actual puede conservar claims hasta expirar.
8. La ruta inicial contiene direcciones ficticias de demostración.
9. Cada solicitud nueva se valida contra una regla activa del material leída desde SQLite; la regla no se acepta solo porque el cliente la envíe.
10. Al pasar una solicitud de En camino a Completada, la API calcula puntos con la regla activa relacionada al material, los guarda en esa solicitud una sola vez y no recalcula su historial ante cambios futuros de configuración.
11. Los puntos base se redondean al entero más cercano; el bono se agrega cuando los kg recogidos alcanzan o superan su umbral. Una regla inactiva acredita 0 puntos, pero no impide completar la solicitud.

## 7. Modelo de datos

### Solicitud

| Campo | Tipo | Requerido | Regla |
|---|---|---:|---|
| `id` | GUID | Sí | Generado por el backend. |
| `userId` | texto | Sí | Usuario propietario, desde el token y no del cuerpo cliente. |
| `material` | texto | Sí | Uno de los materiales admitidos. |
| `quantity` | número | Sí | Entre 0,1 y 1000 kg. |
| `latitude` | número | Sí | Seleccionado en el mapa y dentro del área aproximada de Quito. |
| `longitude` | número | Sí | Seleccionado en el mapa y dentro del área aproximada de Quito. |
| `address` | texto | No | Referencia opcional, recortada y máximo 120 caracteres. |
| `description` | texto | No | Máximo 240 caracteres. |
| `status` | texto | Sí | Estado de demostración; valor inicial Programada. |
| `ecoPointsAwarded` | entero | Sí | Puntos acreditados al completar; inicia en 0. |
| `createdAtUtc` | fecha UTC | Sí | Generada por el backend. |

### Regla de material

| Campo | Tipo | Requerido | Regla |
|---|---|---:|---|
| `id` | entero | Sí | Generado por SQLite. |
| `material` | texto | Sí | Único sin distinguir mayúsculas/minúsculas. |
| `minimumQuantityKg` | decimal | Sí | Desde 0,1 kg. |
| `maximumQuantityKg` | decimal | Sí | Hasta 1000 kg y no menor que el mínimo. |
| `preparationInstructions` | texto | Sí | Máximo 240 caracteres; puede estar vacío. |
| `isActive` | booleano | Sí | Solo las reglas activas permiten nuevas solicitudes. |

### Regla de puntos ecológicos

| Campo | Tipo | Requerido | Regla |
|---|---|---:|---|
| `id` | entero | Sí | Generado por SQLite. |
| `collectionMaterialRuleId` | entero | Sí | Referencia única a la regla de recolección del material. |
| `pointsPerKg` | decimal | Sí | Entre 0 y 1000 puntos por kg. |
| `bonusThresholdKg` | decimal nullable | No | Umbral opcional entre 0,1 y 1000 kg. |
| `bonusPoints` | entero | Sí | Entre 0 y 100000; requiere umbral si es mayor que 0. |
| `isActive` | booleano | Sí | Una regla inactiva otorga cero puntos. |

### Parada

| Campo | Tipo | Requerido | Regla |
|---|---|---:|---|
| `name` | texto | Sí | Nombre ficticio del punto. |
| `address` | texto | Sí | Descripción/dirección ficticia. |
| `completedAtUtc` | fecha UTC nullable | Sí | Nulo hasta registrar la parada. |

## 8. Requisitos no funcionales

- **Usabilidad:** interfaz en español, estados vacíos y confirmaciones visibles.
- **Accesibilidad:** etiquetas para los campos, botones semánticos, estado seleccionado de pestañas y mensajes anunciables.
- **Seguridad de interfaz:** los datos dinámicos se escapan antes de insertarse como HTML.
- **Compatibilidad:** navegador moderno con soporte para ES modules y `fetch`.
- **Ejecución:** servir `index.html` desde un servidor estático local; los módulos ES no funcionan de forma fiable al abrirlo como `file://`.
- **Privacidad:** el token se conserva solo en memoria; las cuentas se guardan en SQLite local.
- **Secretos:** JWT y claves de demo se guardan en .NET Secret Manager para desarrollo; no usar valores de demo en producción.
- **Transporte:** producción requiere HTTPS, clave aleatoria externa y CORS restringido a orígenes permitidos.

## 9. Criterios de aceptación

1. El login válido entrega token; una credencial incorrecta no autentica.
2. Vecino ve solo solicitudes propias; la API devuelve 403 a la administración de usuarios.
3. Admin crea usuarios/roles y asigna permisos conocidos; se rechazan permisos desconocidos.
4. Los controles se muestran según rol y los endpoints vuelven a verificar permisos.
5. Una solicitud válida persiste en SQLite; valores fuera de rango se rechazan en API.
6. Estado solo avanza Programada → En camino → Completada.
7. La ruta no admite registro antes de iniciar ni finalización con paradas pendientes.
8. La sesión desaparece al cerrar sesión o al expirar el token.

## 10. API principal y siguientes pasos

El backend usa controladores ASP.NET Core MVC (`Controllers`) con rutas de API atribuidas; modelos y persistencia están separados en `Models` y `Data`. `Program.cs` registra `AddControllers()` y `MapControllers()`. El frontend es una vista cliente HTML/JavaScript separada, no una vista Razor. Rutas principales: `POST /api/auth/login`, `GET /api/auth/me`; `/api/users`; `/api/roles`; `/api/requests`; `/api/routes`. La definición OpenAPI se encuentra disponible en desarrollo en `/openapi/v1.json`.

La siguiente fase para una entrega real debe añadir migraciones EF Core, refresh/revocación de tokens, confirmación y recuperación de cuenta, activación/bloqueo administrativo de usuarios, auditoría, pruebas automatizadas, asignación de rutas y despliegue HTTPS. El Core mantiene deliberadamente un token en memoria, una base SQLite local y una ruta global de muestra.
