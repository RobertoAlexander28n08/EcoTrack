# Progreso 2 — EcoTrack Core MVC

**Semana 8 · Revisión y avance**  
**Estado:** implementación funcional local; pendiente revisión docente.

## Avance implementado

- Migrado el backend de Minimal APIs a **ASP.NET Core MVC** con `AddControllers()` y `MapControllers()`.
- Añadidos controladores para autenticación, usuarios, roles, solicitudes, rutas y salud.
- Conservadas las URLs de la API para mantener compatibilidad con el frontend.
- Autenticación con ASP.NET Identity y JWT; autorización por permiso mediante políticas en las acciones.
- Roles base Admin, Vecino y Reciclador; roles personalizados y permisos conocidos.
- Persistencia SQLite para usuarios, roles, solicitudes y rutas.
- Interfaz JavaScript conectada a la API; navegación y matriz de permisos visibles según el perfil.

## Revisión realizada

- El backend compila correctamente con .NET 10.
- Verificados el endpoint de salud, inicio de sesión Admin, listado de roles y creación de una solicitud.
- Verificado que Vecino recibe **403** al consultar el endpoint administrativo de usuarios.
- Confirmado que la solicitud de prueba se eliminó después de la validación.

## Arquitectura actual

| Parte MVC / capa | Implementación |
|---|---|
| Controladores | `backend/EcoTrack.Api/Controllers/` |
| Modelos | `backend/EcoTrack.Api/Models/` y contratos HTTP en `Contracts/` |
| Datos | `Data/AppDbContext.cs` con SQLite e Identity |
| Seguridad / reglas | `Security/Permissions.cs`, autenticación JWT y políticas |
| Cliente / vista | `index.html`, `css/styles.css`, `js/` |

**Nota de arquitectura:** es una API construida con controladores MVC y un frontend cliente separado. No usa vistas Razor; la vista actual es HTML/JavaScript.

## Demo sugerida

1. Iniciar API y abrir el frontend con Live Server.
2. Iniciar sesión como Vecino, crear una solicitud y mostrar que solo ve las propias.
3. Intentar acceso a una función administrativa con Vecino y explicar la respuesta 403.
4. Iniciar sesión como Reciclador y mostrar actualización de estado/ruta.
5. Iniciar sesión como Admin y presentar gestión de usuarios/roles y matriz de permisos.

## Pendientes / inquietudes para discusión

- Confirmar si el entregable exige vistas Razor además de controladores MVC y frontend cliente.
- Añadir migraciones EF Core en lugar de `EnsureCreated` antes de una entrega de despliegue.
- Definir si los cambios de roles deben revocar tokens activos de inmediato.
- Evaluar auditoría, recuperación de cuenta, confirmación de correo y refresh tokens según alcance del curso.
- Mantener claves y contraseñas de demostración exclusivamente en Secret Manager local.

## Ejecución

Consultar [README.md](../README.md) para iniciar el backend, el frontend y usar las cuentas locales de demostración.
