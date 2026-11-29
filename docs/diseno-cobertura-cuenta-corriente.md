# Diseño: cobertura y cuenta corriente

Modelo de los módulos `ObrasSociales` y `Pagos` (S1-48 a S1-50). Sigue `CONVENCIONES-DOMINIO.md`: los módulos se referencian solo por Id, los datos financieros nunca se borran y los importes son `decimal`.

## 1. Los tres circuitos relevados

| Circuito | Ejemplo | Cómo cobra la clínica | En el sistema |
|---|---|---|---|
| Obra social sin plataforma | Galeno | Planilla en papel que se presenta en el Círculo Odontológico | `ModalidadPresentacion.PlanillaCirculo`: presentación mensual con planilla imprimible |
| Obra social con plataforma | OSDE, Sancor | Carga manual de cada prestación en el portal de la obra social | `ModalidadPresentacion.PortalWeb`: cada ítem se marca como cargado, con su código de autorización |
| Particular | Sin cobertura | El paciente paga el total, al contado o en cuotas | Cargo sin obra social: el 100 % va a la cuenta corriente del paciente |

## 2. Módulo ObrasSociales

- **`ObraSocial`** (borrado lógico): código (sigla única), nombre, modalidad de presentación, porcentaje de cobertura general (0 a 100) y URL del portal (solo informativa).
- **`Afiliacion`** (borrado lógico): paciente, obra social, número de afiliado y plan. Guarda el resultado de la última verificación (`SinVerificar`, `Activa`, `Suspendida`, `Inexistente`) y su fecha. Solo una afiliación verificada como `Activa` puede usarse para facturar. Cambiar el número vuelve el estado a `SinVerificar`.
- **Verificación de afiliación simulada**: la conexión con las obras sociales es manual, así que la verificación se modela detrás del puerto `IVerificadorAfiliacion`. La implementación de desarrollo es determinística: un número con menos de 6 o más de 15 dígitos no existe; uno que termina en 0 está suspendido; el resto está activo. Reemplazarla por una integración real no cambia el dominio.
- **`Presentacion`**: una por obra social y período (año y mes). Se arma con los cargos cubiertos del período que todavía no se presentaron. Estados: `Abierta`, `Presentada` y `Cerrada`.
  - Planilla: se imprime y se marca como presentada en el Círculo.
  - Portal: cada ítem se marca como cargado (con su código de autorización); solo se presenta cuando están todos cargados.
  - Después de presentada se registra, por ítem, si la obra social lo aceptó o lo rechazó (con motivo). Cuando no quedan ítems pendientes, la presentación se cierra. Los totales muestran lo presentado, lo aceptado y lo rechazado.

## 3. Módulo Pagos

- **`Presupuesto`**: lo arma el odontólogo con prestaciones del catálogo (código, título y precio del momento, como `PrestacionRealizada`). Vence a los 30 días. Estados: `Pendiente`, `Aceptado` y `Rechazado`. Al aceptarlo se genera el cargo.
- **`Cargo`**: la deuda, con la fecha de la prestación (define el período de presentación). Se origina en una atención (las prestaciones de una entrada de historia clínica), en un presupuesto aceptado o en una carga manual. Copia sus ítems y, si hay cobertura, la obra social, el número de afiliado y el porcentaje vigente en ese momento.
  - `MontoObraSocial = redondeo(Total × porcentaje / 100, 2)` y `MontoPaciente = Total − MontoObraSocial`.
  - `Saldo = MontoPaciente − pagos`. Un cargo está saldado cuando su saldo es 0.
  - Se anula con motivo y autor, solo si no tiene pagos y no se incluyó en una presentación a la obra social. Nunca se borra.
  - Una entrada de historia clínica genera a lo sumo un cargo vigente.
- **`Cuota`**: plan de pagos de un cargo (2 a 24 cuotas mensuales). Se arma solo si el cargo no tiene pagos. El importe se reparte en partes iguales y la diferencia de redondeo va a la última cuota.
- **`Pago`**: cada cobro contra un cargo, con medio de pago, fecha y autor. No puede superar el saldo. Si el cargo tiene cuotas, los pagos las cancelan en orden (la más antigua primero) y el pago guarda el número de la cuota en la que empieza (no su Id, que puede no existir todavía). El primer vencimiento no puede ser anterior a hoy.
- **Cuenta corriente**: por paciente, los cargos con sus cuotas y pagos, y los totales de lo facturado al paciente, lo pagado y el saldo (deuda).

## 4. Integración entre módulos

| Necesita | Puerto (en su capa de Aplicación) | Implementación |
|---|---|---|
| Pagos: prestaciones de una entrada | `IConsultaAtenciones` | Lee las entradas de historia clínica |
| Pagos: cobertura de una afiliación | `IConsultaCoberturas` | Lee afiliaciones y obras sociales |
| ObrasSociales: cargos cubiertos de un período | `IConsultaCargosCubiertos` | Lee cargos y sus ítems |
| ObrasSociales: verificar una afiliación | `IVerificadorAfiliacion` | Simulada (sección 2) |
| Pagos: saber si un cargo ya se presentó | `IConsultaPresentaciones` | Lee los ítems de las presentaciones |

## 5. Autorización

| Operación | Roles |
|---|---|
| Alta, edición y baja de obras sociales | Administrador |
| Consultar obras sociales; afiliaciones y su verificación | Personal (secretaría, odontólogo, administrador) |
| Crear presupuestos | Odontólogo |
| Aceptar o rechazar presupuestos; generar cargos | Personal |
| Registrar pagos, armar cuotas, anular cargos, presentaciones | Secretaría y administrador (política `GestionCobros`) |

## 6. Privacidad

La secretaría factura sin acceder a datos clínicos: las atenciones pendientes de facturar muestran solo las prestaciones, nunca el comentario de la entrada de historia clínica.

## 7. Fuera de alcance

Cobertura distinta por prestación (hoy es un porcentaje general por obra social), copagos fijos, refacturar al paciente lo que la obra social rechaza, anulación de pagos, pasarela de pago online (`TransaccionPago`) y liquidación a profesionales (`DetalleLiquidacion`).
