# Diseño: historial de turnos atendidos

Bloque S1-56. Permite a la secretaría, al odontólogo y al administrador buscar turnos ya atendidos (o en cualquier estado) y abrir su detalle, sin exponer datos clínicos a quien no corresponde.

## Búsqueda

`GET /api/turnos/historial` (política `SoloPersonal`), paginada y ordenada del más reciente al más antiguo.

| Filtro | Regla |
|---|---|
| `desde`, `hasta` | Obligatorios; `hasta` no anterior a `desde`; rango de hasta 92 días |
| `odontologoId` | Opcional. El odontólogo solo ve sus turnos: si indica otro, se rechaza |
| `paciente` | Texto: palabras en nombre y apellido (de la ficha o los datos provisorios) y números en el DNI |
| `estado` | Opcional (`Finalizado` por defecto en la pantalla) |
| `cobertura` | `Particular`, `ObraSocial` (con `obraSocialId` opcional) o `SinFacturar` |

Cada fila informa: fecha y horario, tipo, estado, paciente, profesional, motivo, si tiene la atención registrada, y los datos de facturación del turno (cobertura, importe a cargo del paciente y saldo, sumando los cargos vigentes vinculados al turno). Con el filtro `SinFacturar` la pantalla funciona como bandeja de atenciones pendientes de facturar.

## Detalle

- **Odontólogo:** abre la atención del turno en modo consulta (pantalla de atención existente).
- **Secretaría y administrador:** `GET /api/turnos/{id}/detalle-administrativo` devuelve el turno, las prestaciones realizadas (código, título, cantidad y pieza) y los cargos con sus pagos. Nunca incluye los comentarios clínicos de la historia (la secretaría no accede a datos clínicos).
- El odontólogo puede pedir el detalle administrativo solo de sus turnos.

## Lectura entre módulos

La búsqueda y el detalle combinan Turnos, Identidad, Historia clínica y Pagos. Se resuelven con consultas de solo lectura en Infraestructura detrás de puertos del módulo Turnos (`IConsultaHistorialTurnos`), sin navegación entre entidades de distintos módulos.
