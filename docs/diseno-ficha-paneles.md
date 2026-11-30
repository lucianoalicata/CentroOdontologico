# Diseño: ficha del paciente, paneles por rol y "Mis datos"

Bloque S1-58. Sigue `CONVENCIONES-DOMINIO.md`: los módulos se referencian solo por Id, las reglas viven en
el dominio y los permisos finos se aplican en la capa de aplicación con `IUsuarioActual`.

## 1. Ficha unificada del paciente

Ruta `/pacientes/{id}`, enlazada desde el nombre de cada fila de la tabla de pacientes. Reúne en
pestañas lo que antes estaba en pantallas separadas; cada pestaña consulta su propia API, que sigue
aplicando los permisos.

| Pestaña | Contenido | Roles |
|---|---|---|
| Datos | Datos personales y de contacto, edición | Secretaría, odontólogo, administrador |
| Turnos | Próximos y anteriores, con profesional y estado | Secretaría, odontólogo, administrador |
| Historia clínica | Alertas médicas y atenciones | Odontólogo, administrador |
| Odontograma | Inicial y evolutivo | Odontólogo, administrador |
| Cuenta y cobertura | Cuenta corriente y obras sociales | Secretaría, odontólogo, administrador (cobrar: secretaría y administrador) |
| Presupuestos | Presupuestos del paciente | Secretaría, odontólogo, administrador |

La secretaría no ve las pestañas clínicas (mismo criterio que la política `ConsultaHistoriaClinica`).

Nueva operación: `GET /api/pacientes/{id}/turnos` (personal). Devuelve los turnos de la ficha sin datos
clínicos: fecha, horario, profesional, estado y motivo; primero los próximos y después los anteriores.

## 2. Paneles de inicio por rol

Son consultas de solo lectura que reúnen datos de varios módulos; se resuelven en Infraestructura con
consultas de lectura, como el historial de turnos.

**Recepción** (`GET /api/paneles/recepcion`, secretaría y administrador):

- Turnos del día por profesional: total y cantidad por estado.
- Próximas llegadas: turnos pendientes y en curso del día, por horario.
- Atenciones pendientes de facturar: turnos finalizados de los últimos 30 días sin cargo vigente.
- Cobros del día: cantidad, total y total por medio de pago (excluye cargos anulados).

**Odontólogo** (`GET /api/paneles/odontologo`, solo el odontólogo de la sesión):

- Agenda del día con el estado de cada turno.
- Pacientes atendidos recientemente (últimos distintos, con la fecha de la última atención).
- Alertas médicas de los pacientes del día. La secretaría nunca recibe este dato.

## 3. "Mis datos" en el portal

Operaciones sobre la cuenta de la sesión (`/api/portal/mis-datos`):

| Operación | Reglas |
|---|---|
| `GET` | Nombre, DNI, fecha de nacimiento y domicilio (los mantiene la clínica), teléfono y email. |
| `PUT .../contacto` | Cambia el teléfono y el email. Cambiar el email exige la contraseña actual y que el email no esté usado por otra cuenta. |
| `POST .../contrasena` | Exige la contraseña actual; la nueva cumple `PoliticaContrasena` y debe ser distinta de la actual. |

El nombre, el DNI y la fecha de nacimiento no los cambia el paciente: identifican la ficha y prueban
la titularidad de la cuenta.
