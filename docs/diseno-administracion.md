# Diseño: administración

Bloque S1-60. Sigue `CONVENCIONES-DOMINIO.md`: reglas en el dominio, permisos finos en la capa de
aplicación con `IUsuarioActual` y módulos referenciados solo por Id.

## 1. Gestión del personal (`/api/personal`, solo administrador)

| Operación | Reglas |
|---|---|
| `GET ?inactivos=` | Odontólogos, secretarías y administradores, activos o dados de baja. Los pacientes no figuran: sus cuentas son del portal. |
| `POST /odontologos` | Cuenta (email único, contraseña según `PoliticaContrasena`) y perfil con matrícula única y especialidad, en una transacción. |
| `POST /secretarias` | Cuenta y perfil con legajo único, en una transacción. |
| `POST /{id}/baja` | Baja lógica de la cuenta y su perfil: no puede ingresar y el odontólogo deja de figurar en agendas y reservas. No se permite la propia baja ni la de un odontólogo con turnos pendientes desde hoy. |
| `POST /{id}/reactivar` | Reactiva la cuenta y su perfil. |
| `POST /{id}/restablecer-contrasena` | Contraseña provisoria que cumple la política; no aplica a la propia cuenta ni a una dada de baja. |

Los registros históricos (turnos, atenciones, cobros) se conservan siempre: la baja es lógica.

## 2. Datos de la clínica (`/api/clinica`)

- Registro único `DatosClinica` (módulo Configuración): nombre, teléfono, dirección, email y CUIT.
- El CUIT se acepta con o sin guiones, se guarda como `XX-XXXXXXXX-X` y se valida con su dígito
  verificador (módulo 11).
- `GET`: cualquier usuario con sesión (también el paciente, porque encabeza sus documentos). Si
  todavía no se cargaron, devuelve los predeterminados ("Centro Odontológico").
- `PUT`: solo el administrador.
- Se usan en los documentos imprimibles (comprobante, presupuesto, copia de historia clínica), en la
  planilla del Círculo y en el texto de los recordatorios (nombre y teléfono).
- El logo no se incluye en este bloque: requiere almacenamiento de archivos para la clínica.

## 3. Indicadores del mes (`GET /api/paneles/indicadores?anio=&mes=`, solo administrador)

- **Atendidos**: turnos finalizados con fecha en el mes. **Ausentes** y **cancelados** por separado.
- **Ausentismo**: ausentes / (atendidos + ausentes). Los cancelados no cuentan porque liberaron el
  turno a tiempo.
- **Facturado**: cargos vigentes con fecha en el mes (total, parte de obras sociales y del paciente).
- **Cobrado**: pagos registrados en el mes (hora de la clínica), por medio de pago. Incluye pagos de
  cargos de meses anteriores.
- Detalle por profesional con su ausentismo. No admite meses futuros.
