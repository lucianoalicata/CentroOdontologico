# Matriz de autorización de la API

Qué rol puede usar cada endpoint. La verifica automáticamente `MatrizAutorizacionTests` (proyecto `Clinica.Tests.Integracion`): sin token cada endpoint responde 401, un rol no permitido recibe 403 y un rol permitido recibe cualquier otra respuesta. Si se agrega o modifica un endpoint, se actualizan la prueba y esta tabla.

Referencias: **S** secretaría, **O** odontólogo, **A** administrador, **P** paciente. "Sí" significa que el rol pasa la autorización; el caso de uso puede igualmente rechazar la operación por reglas de negocio.

## Políticas

| Política | Roles | Dónde se usa |
|---|---|---|
| `SoloPersonal` | S, O, A | Pacientes, odontólogos y horarios, catálogo de prestaciones y obras sociales (lectura), afiliaciones |
| `ConsultaHistoriaClinica` | O, A | Lectura de historia clínica, adjuntos y odontograma |
| `SoloOdontologo` | O | Registrar entradas, editar alertas, subir adjuntos, cargar, corregir y cerrar el odontograma |
| `SoloAdministrador` | A | Prestaciones y obras sociales (alta, edición, baja y reactivación), personal, datos de la clínica, indicadores del mes y recordatorios |
| `GestionCobros` | S, A | Pagos, cuotas, cargos manuales y anulaciones; presentaciones a obras sociales; caja, saldos y panel de recepción |
| `SoloPaciente` | P | Portal del paciente (`/api/portal`), siempre sobre su propio perfil |
| Autenticado | S, O, A, P | Turnos: la regla por rol y pertenencia está en cada caso de uso |

## Límite de intentos

El inicio de sesión y el registro no exigen sesión, por eso se limitan por dirección IP en ventanas fijas
(`LimiteIntentos` en la configuración): 10 intentos de login por minuto y 5 registros cada 15 minutos.
Al superarlos, la API responde **429** con `Retry-After` y un `ProblemDetails` en español. Lo verifica
`LimiteIntentosTests`. Si la API se publica detrás de un proxy inverso, hay que configurar los encabezados
reenviados para que la IP sea la del cliente.

## Endpoints

| Endpoint | S | O | A | P |
|---|---|---|---|---|
| `POST /api/auth/login`, `POST /api/auth/registro` (con límite de intentos por IP) | Anónimo | Anónimo | Anónimo | Anónimo |
| `GET /api/auth/me` | Sí | Sí | Sí | Sí |
| `GET, POST /api/pacientes` (con `?inactivos=true`, los dados de baja) | Sí | Sí | Sí | No |
| `GET, PUT, DELETE /api/pacientes/{id}`, `PATCH .../reactivar` | Sí | Sí | Sí | No |
| `GET /api/pacientes/{id}/turnos` (sin datos clínicos) | Sí | Sí | Sí | No |
| `GET /api/paneles/recepcion` | Sí | No | Sí | No |
| `GET /api/caja`, `GET /api/cuentas/saldos` | Sí | No | Sí | No |
| `GET /api/paneles/indicadores` | No | No | Sí | No |
| `GET /api/personal`, `POST .../odontologos`, `.../secretarias`, `.../{id}/baja`, `/reactivar`, `/restablecer-contrasena` | No | No | Sí | No |
| `GET /api/clinica` | Sí | Sí | Sí | Sí |
| `PUT /api/clinica` | No | No | Sí | No |
| `GET /api/paneles/odontologo` (incluye alertas médicas) | No | Solo el propio | No | No |
| `GET /api/odontologos`, `GET, POST .../{id}/horarios` | Sí | Sí | Sí | No |
| `GET /api/prestaciones`, `GET /api/prestaciones/{id}` | Sí | Sí | Sí | No |
| `GET /api/prestaciones/todas`, `POST`, `PUT`, `DELETE`, `PATCH .../reactivar` | No | No | Sí | No |
| `GET /api/pacientes/{id}/historia-clinica` (`/evolucion`, `/prestaciones`) | No | Sí | Sí | No |
| `POST .../historia-clinica/entradas`, `PUT .../historia-clinica/alertas` | No | Sí | No | No |
| `GET /api/historia-clinica/entradas/{id}/adjuntos`, `GET .../adjuntos/{id}/contenido` | No | Sí | Sí | No |
| `POST /api/historia-clinica/entradas/{id}/adjuntos` | No | Sí | No | No |
| `GET /api/odontograma/condiciones`, `GET .../pacientes/{id}`, `GET .../piezas/{fdi}/historial` | No | Sí | Sí | No |
| `POST /api/odontograma/pacientes/{id}/piezas/estados`, `POST .../inicial/cerrar`, `DELETE .../inicial/piezas/{fdi}/estados/{id}` | No | Sí | No | No |
| `GET /api/obras-sociales`, `GET /api/obras-sociales/{id}` | Sí | Sí | Sí | No |
| `GET /api/obras-sociales/todas`, `POST`, `PUT`, `DELETE`, `PATCH .../reactivar` | No | No | Sí | No |
| `GET, POST /api/pacientes/{id}/afiliaciones` | Sí | Sí | Sí | No |
| `PUT, DELETE /api/afiliaciones/{id}`, `POST .../verificar` | Sí | Sí | Sí | No |
| `GET /api/pacientes/{id}/cuenta-corriente`, `GET .../atenciones-pendientes` | Sí | Sí | Sí | No |
| `POST /api/cargos/atencion` | Sí | Sí | Sí | No |
| `POST /api/pacientes/{id}/cargos`, `POST /api/cargos/{id}/cuotas`, `/pagos`, `/anular` | Sí | No | Sí | No |
| `GET /api/pacientes/{id}/presupuestos` | Sí | Sí | Sí | No |
| `POST /api/pacientes/{id}/presupuestos` | No | Sí | No | No |
| `POST /api/presupuestos/{id}/aceptar`, `/rechazar` | Sí | Sí | Sí | No |
| `GET /api/presentaciones`, `GET .../{id}`, `POST .../armar`, `.../presentar`, `.../items/{id}/cargado-en-portal`, `.../items/{id}/resultado` | Sí | No | Sí | No |
| `GET /api/turnos/agenda` | Sí | Solo la propia | Sí | No |
| `GET /api/turnos/franjas-libres` | Sí | Sí | Sí | Sí |
| `GET /api/turnos/historial` | Sí | Solo los propios | Sí | No |
| `GET /api/turnos/{id}/detalle-administrativo` (sin datos clínicos) | Sí | Turnos propios | Sí | No |
| `POST /api/turnos/programados` | Sí | Solo en su agenda | Sí | Solo para sí mismo |
| `POST /api/turnos/entre-turnos` | Sí | Solo en su agenda | Sí | No |
| `GET /api/turnos/{id}` | Sí | Turnos propios | Sí | Turnos propios |
| `POST /api/turnos/{id}/iniciar`, `/finalizar`, `/ausente`, `/vincular-paciente` | Sí | Turnos propios | Sí | No |
| `POST /api/turnos/{id}/cancelar` | Sí | Turnos propios | Sí | Turnos propios (24 h antes) |
| `POST /api/turnos/{id}/llegada`, `POST /api/turnos/{id}/reprogramar` | Sí | Turnos propios | Sí | No |
| `POST /api/notificaciones/recordatorios` | No | No | Sí | No |
| `GET /api/portal/odontologos`, `GET .../odontologos/{id}/disponibilidad` | No | No | No | Sí |
| `GET, POST /api/portal/turnos`, `POST .../turnos/{id}/cancelar` | No | No | No | Sí (propios) |
| `GET /api/portal/atenciones`, `/odontograma`, `/cuenta`, `/cobertura` | No | No | No | Sí (propios) |
| `GET /api/portal/odontograma/piezas/{fdi}/historial`, `/odontograma/cambios-por-atencion` | No | No | No | Sí (propios) |
| `POST /api/portal/cargos/{id}/pago-en-linea` | No | No | No | Sí (cargos propios) |
| `GET /api/portal/mis-datos`, `PUT .../contacto`, `POST .../contrasena` | No | No | No | Sí (su cuenta) |

Las restricciones "propios" las aplican los casos de uso (`AccionesTurnoService`, `ObtenerTurnoUseCase`, `ConsultarAgendaUseCase`, `CrearEntreTurnoUseCase`, `OdontogramaPacienteService`, `ReprogramarTurnoUseCase`) y están cubiertas por sus pruebas unitarias.
