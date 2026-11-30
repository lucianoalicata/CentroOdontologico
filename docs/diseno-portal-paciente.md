# Diseño: portal del paciente y consulta clínica

Bloque S1-52 a S1-54. Sigue `CONVENCIONES-DOMINIO.md`: los módulos se referencian solo por Id, las reglas viven en el dominio y la pertenencia ("un paciente solo ve lo suyo") se aplica en la capa de aplicación con `IUsuarioActual`.

## 1. Registro e inicio de sesión del paciente

- El paciente crea su cuenta con email, contraseña y los datos de su ficha (nombre, apellido, DNI, teléfono y fecha de nacimiento). La cuenta se crea con el rol `Paciente` y queda vinculada a un `PacientePerfil`.
- Si la clínica ya tiene una ficha con ese DNI, la cuenta se vincula a ella. Para evitar que alguien tome la historia clínica de otra persona, la fecha de nacimiento debe coincidir con la de la ficha. Si no coincide, el mensaje no revela qué dato falló e invita a acercarse a recepción. Los datos de la ficha existente no se modifican: los mantiene la clínica.
- Si la ficha estaba dada de baja, se reactiva al vincular la cuenta.
- Un DNI solo puede tener una cuenta y un email solo puede usarse una vez (incluidas las cuentas dadas de baja).
- Contraseña: al menos 8 caracteres, con letras y números (`PoliticaContrasena`).
- Usuario y perfil se guardan en una transacción (`IEjecutorTransacciones`): o se crean los dos o ninguno. Al terminar, el paciente queda con la sesión iniciada.

## 2. Reserva de turnos en línea

- El paciente elige especialidad y odontólogo, ve los días con franjas libres (calculadas con la disponibilidad cargada por cada profesional) y reserva una franja. El turno se crea con origen `Web`.
- Reglas (`ReglasReservaPaciente`):
  - Anticipación mínima de 2 horas para reservar.
  - Hasta 3 turnos pendientes a la vez por paciente.
  - Cancelación en línea con al menos 24 horas de anticipación; con menos, la cancelación se pide a la clínica.
- Regla general (cualquier origen): un paciente no puede tener dos turnos programados que se superpongan, aunque sean con distintos odontólogos.

## 3. Portal: consultas, odontograma, cuenta y cobertura

| Sección | Contenido | Origen de los datos |
|---|---|---|
| Turnos | Próximos y anteriores, con odontólogo, estado y cancelación | Turnos |
| Atenciones | Consultas anteriores: fecha, profesional, prestaciones y observaciones; las corregidas se señalan | Historia clínica |
| Odontograma | Inicial y evolutivo en modo lectura, también a la fecha de cada atención, con el detalle y el historial de cada pieza (ver `diseno-odontograma-portal.md`); si no existe no se crea | Odontograma |
| Cuenta | Cargos saldados y pendientes, cuotas, pagos y saldo total | Pagos |
| Cobertura | Obras sociales, número de afiliado y estado de verificación | Obras sociales |
| Mis datos | Datos de la ficha en lectura; cambio de teléfono, email (con contraseña) y contraseña (ver `diseno-ficha-paneles.md`) | Identidad |

La Ley 26.529 reconoce al paciente como titular de su historia clínica, por eso el portal muestra las observaciones de cada atención. Los adjuntos quedan fuera de este bloque.

## 4. Integraciones futuras (contratos preparados)

- **Pago en línea** (`IPasarelaPago`, módulo Pagos): crea una intención de pago por el saldo de un cargo y devuelve la URL de pago. La implementación actual (`PasarelaPagoDeshabilitada`) informa que no está habilitada. Una integración con Mercado Pago u otra billetera solo agrega un adaptador en Infraestructura.
- **Recordatorios de turno** (`INotificador`, módulo Notificaciones): `EnviarRecordatoriosUseCase` busca los turnos pendientes del día siguiente, arma el mensaje (`PlantillaRecordatorio`) y lo entrega al notificador. La implementación actual (`NotificadorRegistro`) lo deja en el registro de la aplicación. El administrador puede dispararlo a mano; una tarea programada o un proveedor de WhatsApp o email se agregan como adaptadores.

## 5. Consulta clínica del odontólogo

- En la atención de un turno, el odontólogo ve las atenciones anteriores del paciente (fecha, profesional y prestaciones) y puede abrir el odontograma tal como estaba después de cada una (`GET /api/odontograma/pacientes/{id}?tipo=Evolutivo&hasta=AAAA-MM-DD`).
- Las entradas de historia clínica siguen siendo inmutables. Una corrección es una entrada nueva que referencia a la anterior, con estas reglas:
  - Solo el odontólogo que escribió la entrada la corrige.
  - La corrección exige un comentario que explique el cambio.
  - No se corrige una entrada ya corregida: se corrige la última versión, para que no queden dos correcciones en paralelo.
  - Una corrección no se vincula a un turno.
- Cada entrada informa el nombre del profesional y, si fue corregida, la entrada que la corrige.

## 6. Autorización

| Operación | Roles |
|---|---|
| `POST /api/auth/registro` | Anónimo |
| `/api/portal/*` | Paciente (política `SoloPaciente`); siempre sobre su propio perfil |
| Enviar recordatorios a mano | Administrador |

## 7. Fuera de alcance

Recuperación de contraseña por email, verificación del email, adjuntos en el portal, pago en línea real y envío real de recordatorios.
