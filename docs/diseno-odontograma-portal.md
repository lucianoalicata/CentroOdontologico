# Diseño: odontogramas pasados en el portal del paciente

Bloque S1-57. Complementa `diseno-portal-paciente.md` (sección 3) y sigue `CONVENCIONES-DOMINIO.md`.

## 1. Objetivo

El paciente, como titular de su historia clínica (Ley 26.529), puede ver cómo estaba su boca después de
cada atención, qué se registró en cada pieza y cara, y qué cambió en el odontograma en cada consulta. La
vista es siempre de lectura y nunca crea un odontograma que la clínica todavía no cargó.

## 2. Operaciones del portal

Todas actúan sobre el paciente de la sesión: el id de perfil sale del token y nunca de la solicitud.

| Operación | Descripción |
|---|---|
| `GET /api/portal/odontograma?tipo=&hasta=AAAA-MM-DD` | Odontograma inicial o evolutivo; con `hasta`, tal como quedó al final de ese día. 204 si no existe. La fecha no puede ser futura. |
| `GET /api/portal/odontograma/piezas/{codigoFdi}/historial` | Registros de una pieza propia en el inicial y el evolutivo, del más reciente al más antiguo. |
| `GET /api/portal/odontograma/cambios-por-atencion` | Para cada atención (entrada de historia clínica) los registros de odontograma asociados: pieza, cara, condición, etapa y observaciones. |

Los cambios se agrupan por `EntradaHistoriaClinicaId`. El módulo de Odontograma no lee la historia
clínica: el frontend une cada grupo con su atención por ese Id (los módulos se referencian solo por Id).

## 3. Reglas

- El paciente solo ve sus odontogramas; una pieza inexistente en la notación FDI responde 400.
- La vista a una fecha toma los registros creados hasta el final de ese día en la zona horaria de la
  clínica (misma regla que la consulta del odontólogo).
- Los registros que no se cargaron desde una atención (sin entrada asociada) aparecen en el historial
  de la pieza pero no en los cambios por atención.

## 4. Frontend

- `DetallePiezaPanel` (organism compartido): observaciones vigentes de la pieza por cara y su historial.
  Lo usan el portal y la vista de lectura del odontólogo.
- Pantalla "Mi salud bucal": selector "Ver como estaba" con las fechas de las atenciones, el odontograma a
  esa fecha, los cambios registrados en cada atención y estados vacíos y de carga explícitos.
