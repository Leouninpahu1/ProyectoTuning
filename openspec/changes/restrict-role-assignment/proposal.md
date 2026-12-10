## Why

El registro público ya no concede roles privilegiados y existe una vía autorizada
para asignarlos: `PUT /api/auth/users/{userId}/role`, reservada a
`Administrator` (requisito «Concesión administrativa de rol», archivado con
`complete-experiment-workflow` y `add-admin-role-management`).

Falta la trazabilidad. `AuthService.AssignRoleAsync` cambia el rol y no deja
rastro: si alguien recibe `Researcher` o `Administrator` no se puede saber quién
se lo dio ni cuándo. Un rol privilegiado da acceso a las sesiones de todos los
participantes, así que cada concesión debe poder reconstruirse.

Este cambio se reduce a esa auditoría. La parte original (cerrar el registro
público y habilitar una vía autorizada) ya está implementada y especificada.

## What Changes

- Cada cambio de rol hecho por un administrador SHALL dejar una entrada de
  auditoría persistida con el actor, el usuario destinatario, el rol anterior,
  el rol nuevo y el instante UTC.
- Un intento rechazado (actor sin rol `Administrator`, rol desconocido, usuario
  inexistente o quitarse el propio acceso) no deja entrada y no cambia el rol.
- Asignar el rol que el usuario ya tiene no deja entrada.
- La entrada y el cambio de rol se guardan juntos: no puede existir uno sin el otro.

## Capabilities

### New Capabilities

Ninguna.

### Modified Capabilities

- `authentication`: la concesión administrativa de rol queda auditada.

## Impact

- `src/turning.Domain/Entities`: entidad nueva `RoleAssignmentAuditEntry`.
- `src/turning.Infrastructure/Persistence`: tabla nueva y su migración.
- `src/turning.Application/Features/Auth/AuthService.cs`: `AssignRoleAsync` añade la entrada antes de `SaveChangesAsync`.
- `tests/turning.Application.Tests/RoleAssignmentTests.cs` y una prueba de Infrastructure contra LocalDB.
- Sin cambios de contrato en la API ni en la Web.
