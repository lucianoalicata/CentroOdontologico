# Diseño: operación diaria y documentos

Bloque S1-59. Sigue `CONVENCIONES-DOMINIO.md`: las reglas viven en el dominio, los permisos finos en la
capa de aplicación con `IUsuarioActual` y los módulos se referencian solo por Id.

## 1. Llegada del paciente

- `Turno.RegistrarLlegada(hora)`: solo un turno pendiente y una sola vez. La hora queda en la hora de
  la clínica (`HoraLlegada`), porque la llegada siempre es del mismo día del turno.
- `POST /api/turnos/{id}/llegada`: personal; el odontólogo solo en su agenda. Solo turnos del día.
- El panel de recepción ordena las próximas llegadas así: en atención, en sala de espera (llegaron) y
  pendientes; e informa cuántos pacientes están en sala (`EnEspera`).

## 2. Reprogramación

- El turno original queda **cancelado con el motivo "Reprogramado"** y apunta al nuevo
  (`ReprogramadoATurnoId`); el nuevo apunta al original (`TurnoOriginalId`). Así el historial conserva
  ambos turnos y su relación.
- `POST /api/turnos/{id}/reprogramar` con fecha y hora (y opcionalmente otro profesional): personal; el
  odontólogo solo en su agenda. Solo turnos programados pendientes con paciente.
- El turno nuevo se crea con las mismas reglas que una reserva (`ProgramarTurnoUseCase`: franja libre y
  sin superposición para el paciente). El original se cancela primero para liberar su horario, así se
  puede correr un turno unos minutos. Todo ocurre en una transacción: si el horario nuevo no es válido,
  no cambia nada.

## 3. Caja y saldos

| Operación | Contenido | Roles |
|---|---|---|
| `GET /api/caja?fecha=` | Pagos del día (hora, paciente, concepto, medio, importe, quién lo registró) y totales por medio. No admite días futuros. | Secretaría, administrador |
| `GET /api/cuentas/saldos?soloVencidas=` | Pacientes con saldo: saldo total, cuotas vencidas impagas, monto vencido y vencimiento más antiguo. | Secretaría, administrador |

Las cuotas vencidas se calculan con la regla del dominio (`Cargo.EstadoDeCuotas`: los pagos cancelan
las cuotas en orden). La lista se ordena por monto vencido y después por saldo.

## 4. Documentos imprimibles

Se abren en una pestaña aparte, sin el menú, y se imprimen desde el navegador (al imprimir sale solo
la hoja). Usan las mismas consultas de la API, que siguen aplicando los permisos.

| Documento | Ruta | Roles |
|---|---|---|
| Comprobante de pago (constancia interna, no factura) | `/imprimir/pacientes/{id}/pagos/{pagoId}` | Secretaría, administrador |
| Presupuesto | `/imprimir/pacientes/{id}/presupuestos/{presupuestoId}` | Personal |
| Copia de historia clínica | `/imprimir/pacientes/{id}/historia-clinica` | Odontólogo, administrador |
| Mi historia clínica | `/imprimir/mi-historia-clinica` | Paciente (la propia) |

La copia de la historia clínica incluye todas las atenciones en orden cronológico, con las correcciones
señaladas (Ley 26.529, art. 14: el paciente tiene derecho a una copia).
