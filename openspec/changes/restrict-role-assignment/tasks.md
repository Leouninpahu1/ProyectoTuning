> Reducido el 2026-11-17 a la auditoría de concesiones. El cierre del registro
> público y la vía autorizada ya se entregaron con `complete-experiment-workflow`
> y `add-admin-role-management`.

## 1. Modelo y persistencia

- [x] 1.1 Crear la entidad `RoleAssignmentAuditEntry` (actor, usuario destinatario, rol anterior, rol nuevo, instante UTC) y su configuración en `TurningDbContext`. Verificar que la solución compila.
- [x] 1.2 Generar la migración `AddRoleAssignmentAudit` (en el contenedor `mcr.microsoft.com/dotnet/sdk:10.0` si `dotnet-ef` no está instalado). Verificar que `has-pending-model-changes` no reporta cambios.

## 2. Servicio

- [x] 2.1 En `AuthService.AssignRoleAsync`, añadir la entrada antes de `SaveChangesAsync` solo cuando el rol cambia, con el instante UTC (como `SessionAuditEntry`). Verificar que el cambio y la entrada se guardan en la misma llamada.
- [x] 2.2 Pruebas en `RoleAssignmentTests`: cambio auditado con sus cinco campos; actor sin rol, rol desconocido, usuario inexistente y quitarse el propio acceso sin entrada; asignar el mismo rol sin entrada.
- [x] 2.3 Prueba de Infrastructure contra LocalDB: tras un cambio de rol, la entrada existe y coincide con el usuario guardado. Ejecutada contra SQL Server 2022 en Docker (LocalDB no existe en Linux).

## 3. Cierre

- [x] 3.1 Ejecutar las suites en el contenedor Linux (salvo las que requieren LocalDB) y `openspec validate restrict-role-assignment --strict`. Verificar que pasan.
- [ ] 3.2 Aplicar la migración en Azure al desplegar y verificar con un cambio de rol de prueba que aparece la entrada.
