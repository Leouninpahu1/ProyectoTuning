# authentication

## Purpose

Registrar usuarios, autenticarlos con JWT y exponer la identidad del usuario en
curso. Es la base del aislamiento por propietario y del control por rol que
aplican el resto de capacidades.

Esta capacidad no tenía spec previa: se redactó desde el código durante la
migración a OpenSpec del 2026-09-12.

## Requirements

### Requirement: Registro de usuario

El sistema SHALL exponer `POST /api/auth/register` anónimo, exigiendo nombre, correo y contraseña. SHALL crear un Participant y devolver un JWT utilizable de inmediato; el cliente no decide privilegios.

#### Scenario: Registro exitoso
- **WHEN** se registra un correo nuevo con datos válidos
- **THEN** se persiste un Participant y se devuelve su JWT e identidad

#### Scenario: Correo ya registrado
- **WHEN** se registra un correo existente
- **THEN** se devuelve `409 Conflict`

#### Scenario: Datos inválidos
- **WHEN** falta nombre, correo o contraseña válida
- **THEN** se devuelve `400 Bad Request`

### Requirement: Roles reconocidos

El sistema SHALL reconocer exactamente tres roles: `Participant`, que accede solo
a sus propias sesiones; `Researcher`, que accede a sesiones ajenas para análisis;
y `Administrator`, que además puede cancelar sesiones de cualquier participante.

Un rol no reconocido SHALL rechazarse.

#### Scenario: Rol desconocido

- **WHEN** el registro indica un rol que no es `Participant`, `Researcher` ni `Administrator`
- **THEN** la respuesta es `400 Bad Request`
- **AND** el mensaje enumera los roles válidos

### Requirement: Inicio de sesión

El sistema SHALL exponer `POST /api/auth/login` de acceso anónimo, devolviendo un
token JWT cuando las credenciales son correctas.

#### Scenario: Credenciales válidas

- **WHEN** se envían correo y contraseña correctos
- **THEN** la respuesta es `200 OK` con un token JWT

#### Scenario: Credenciales inválidas

- **WHEN** el correo no existe o la contraseña no coincide
- **THEN** la respuesta es `401 Unauthorized`
- **AND** el mensaje no revela cuál de los dos datos falló

### Requirement: Identidad del usuario en curso

El sistema SHALL exponer `GET /api/auth/me` para un usuario autenticado,
resolviendo su identificador desde la claim `NameIdentifier` o `sub` del token.

#### Scenario: Token válido

- **WHEN** un usuario autenticado consulta su identidad
- **THEN** la respuesta es `200 OK` con sus datos y su rol

#### Scenario: Token sin identificador utilizable

- **WHEN** el token no contiene un identificador de usuario interpretable como `Guid`
- **THEN** la respuesta es `401 Unauthorized`

### Requirement: Clave de firma fuera del código

El sistema SHALL tomar `Jwt:SigningKey` de la configuración por entorno —
`dotnet user-secrets` o la variable `Jwt__SigningKey` — y SHALL NOT incluirla en
`appsettings*.json` ni en el código.

Fuera de `Development` la API SHALL NOT arrancar sin esa clave. En `Development`
SHALL usar una clave efímera y advertirlo.

El sistema SHALL rechazar las claves revocadas listadas en
`JwtOptions.RevokedSigningKeys`.

#### Scenario: Arranque sin clave en producción

- **WHEN** la aplicación arranca fuera de `Development` sin `Jwt:SigningKey` configurada
- **THEN** la aplicación no arranca

#### Scenario: Arranque sin clave en desarrollo

- **WHEN** la aplicación arranca en `Development` sin la clave configurada
- **THEN** usa una clave efímera
- **AND** registra una advertencia

#### Scenario: Clave revocada

- **WHEN** se configura una clave incluida en `RevokedSigningKeys`
- **THEN** la configuración se rechaza

### Requirement: Contraseñas no recuperables

El sistema SHALL persistir las contraseñas con un algoritmo de hash y SHALL NOT
devolverlas en ninguna respuesta ni escribirlas en logs.

#### Scenario: La contraseña nunca sale

- **WHEN** se consulta cualquier endpoint de autenticación
- **THEN** la respuesta no contiene la contraseña ni su hash

### Requirement: Concesión administrativa de rol

El sistema SHALL permitir que un Administrator asigne un rol reconocido a un usuario existente. SHALL rechazar al solicitante sin ese rol con `403` y conservar la identidad del usuario destinatario.

#### Scenario: Cambio autorizado
- **WHEN** un administrador asigna Researcher a un usuario existente
- **THEN** el usuario recibe ese rol para sus siguientes tokens

#### Scenario: Intento desde registro público
- **WHEN** un anónimo registra una cuenta solicitando Administrator
- **THEN** recibe `403` sin crear la cuenta; un registro sin rol privilegiado crea Participant

#### Scenario: Cambio sin privilegios
- **WHEN** un Participant intenta conceder un rol
- **THEN** recibe `403` y el rol destinatario no cambia

### Requirement: Listado de cuentas para administración

El sistema SHALL exponer `GET /api/auth/users`, solo para el rol `Administrator`, con una lista paginada de cuentas no eliminadas (identificador, nombre, correo y rol) ordenada por correo, que admite filtrar por un texto contenido en el nombre o el correo. La respuesta SHALL NOT incluir contraseñas ni hashes.

#### Scenario: Administrador lista cuentas

- **WHEN** un Administrator consulta el listado
- **THEN** la respuesta es `200 OK` con la página de cuentas, su total y el rol de cada una
- **AND** ninguna cuenta incluye contraseña ni hash

#### Scenario: Búsqueda por nombre o correo

- **WHEN** un Administrator consulta el listado con un texto de búsqueda
- **THEN** solo aparecen las cuentas cuyo nombre o correo lo contienen, sin distinguir mayúsculas

#### Scenario: Rol sin privilegio

- **WHEN** un Participant o un Researcher consulta el listado
- **THEN** la respuesta es `403 Forbidden`

#### Scenario: Paginación inválida

- **WHEN** se pide una página menor que 1 o un tamaño fuera de 1 a 50
- **THEN** la respuesta es `400 Bad Request`

### Requirement: Segmento de roles en Administración

La Web SHALL mostrar en `/admin`, solo al Administrator, un segmento «Roles de usuario» con buscador, la lista de cuentas con su rol actual y, por cada una, un selector de rol y un botón para guardarlo. Tras guardar SHALL avisar que la persona debe volver a iniciar sesión.

#### Scenario: Cambiar el rol desde Administración

- **WHEN** el Administrator elige otro rol para una cuenta y pulsa «Guardar»
- **THEN** el rol queda actualizado en la lista
- **AND** la página avisa que esa persona debe volver a iniciar sesión

#### Scenario: Investigador en Administración

- **WHEN** un Researcher abre `/admin`
- **THEN** ve las estadísticas pero no el segmento de roles

#### Scenario: Quitarse el propio rol de administrador

- **WHEN** el Administrator intenta cambiar su propia cuenta a otro rol
- **THEN** la página muestra el rechazo de la API y su rol no cambia
