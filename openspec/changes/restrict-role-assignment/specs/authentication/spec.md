## MODIFIED Requirements

### Requirement: Concesión administrativa de rol

El sistema SHALL permitir que un Administrator asigne un rol reconocido a un usuario existente. SHALL rechazar al solicitante sin ese rol con `403` y conservar la identidad del usuario destinatario.

Cada cambio de rol efectivo SHALL quedar registrado con el actor, el usuario destinatario, el rol anterior, el rol nuevo y el instante UTC, en la misma operación que el cambio. Un intento rechazado o una asignación del rol que el usuario ya tiene SHALL NOT dejar registro.

#### Scenario: Cambio autorizado
- **WHEN** un administrador asigna Researcher a un usuario existente
- **THEN** el usuario recibe ese rol para sus siguientes tokens

#### Scenario: Intento desde registro público
- **WHEN** un anónimo registra una cuenta solicitando Administrator
- **THEN** recibe `403` sin crear la cuenta; un registro sin rol privilegiado crea Participant

#### Scenario: Cambio sin privilegios
- **WHEN** un Participant intenta conceder un rol
- **THEN** recibe `403` y el rol destinatario no cambia

#### Scenario: Concesión auditada
- **WHEN** un administrador cambia el rol de un Participant a Researcher
- **THEN** queda una entrada con el administrador como actor, el usuario como destinatario, `Participant` como rol anterior, `Researcher` como rol nuevo y el instante UTC

#### Scenario: Intento rechazado sin entrada
- **WHEN** un Participant intenta conceder un rol, o un administrador pide un rol desconocido
- **THEN** no se crea ninguna entrada de auditoría

#### Scenario: Rol sin cambios
- **WHEN** un administrador asigna a un usuario el rol que ya tiene
- **THEN** no se crea ninguna entrada de auditoría
