import { useState } from 'react'
import {
  Alert,
  Avatar,
  Button,
  Chip,
  Group,
  Paper,
  ScrollArea,
  SegmentedControl,
  SimpleGrid,
  Stack,
  Text,
  Textarea,
  UnstyledButton,
} from '@mantine/core'
import { IconCalendarCheck, IconCalendarOff, IconStethoscope } from '@tabler/icons-react'
import { useNavigate } from 'react-router-dom'
import { DIAS_RESERVA, useReservaTurno } from '../../application/portal/useReservaTurno'
import { nombreProfesional } from '../../domain/portal/reglas'
import { RUTAS } from '../../routes/rutas'
import { avisarExito } from '../../shared/utils/avisos'
import { formatearDiaCalendario } from '../../shared/utils/fechas'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { TarjetaSeccion } from '../../ui/molecules/TarjetaSeccion/TarjetaSeccion'

const TODAS = '__todas__'

/** Page: reserva de turno en línea en tres pasos (profesional, horario y confirmación). */
export function ReservarTurnoPage() {
  const navigate = useNavigate()
  const reserva = useReservaTurno()
  const [motivo, setMotivo] = useState('')

  async function confirmar() {
    if (await reserva.reservar(motivo)) {
      avisarExito('Te esperamos. Podés ver el turno en "Mis turnos".', 'Turno reservado')
      navigate(RUTAS.portalTurnos)
    }
  }

  const listo = reserva.profesional && reserva.fecha && reserva.horaInicio

  return (
    <Stack gap="lg">
      <CabeceraPagina
        titulo="Reservar turno"
        descripcion={`Elegí profesional, día y horario. Se muestran los próximos ${DIAS_RESERVA} días con lugar.`}
      />

      <TarjetaSeccion titulo="1. Profesional" icono={<IconStethoscope size={18} />}>
        {reserva.profesionales.cargando ? (
          <EstadoCargando filas={2} alto={48} />
        ) : reserva.profesionales.error ? (
          <Alert color="red" variant="light">
            {reserva.profesionales.error}
          </Alert>
        ) : (
          <Stack>
            {reserva.especialidades.length > 1 && (
              <ScrollArea type="auto" offsetScrollbars>
                <SegmentedControl
                  value={reserva.especialidad ?? TODAS}
                  onChange={(v) => reserva.elegirEspecialidad(v === TODAS ? null : v)}
                  data={[
                    { label: 'Todas', value: TODAS },
                    ...reserva.especialidades.map((e) => ({ label: e, value: e })),
                  ]}
                />
              </ScrollArea>
            )}
            <SimpleGrid cols={{ base: 1, sm: 2, lg: 3 }} spacing="sm">
              {reserva.profesionalesFiltrados.map((p) => {
                const elegido = reserva.profesional?.id === p.id
                return (
                  <UnstyledButton
                    key={p.id}
                    onClick={() => reserva.elegirProfesional(p.id)}
                    aria-pressed={elegido}
                  >
                    <Paper
                      withBorder
                      p="sm"
                      style={{
                        borderColor: elegido ? 'var(--mantine-color-clinica-6)' : undefined,
                        background: elegido ? 'var(--mantine-color-clinica-0)' : undefined,
                      }}
                    >
                      <Group wrap="nowrap">
                        <Avatar color="clinica" radius="xl">
                          {p.nombre[0]}
                          {p.apellido[0]}
                        </Avatar>
                        <div>
                          <Text fw={600} size="sm">
                            {nombreProfesional(p)}
                          </Text>
                          <Text size="xs" c="dimmed">
                            {p.especialidad} · Mat. {p.matricula}
                          </Text>
                        </div>
                      </Group>
                    </Paper>
                  </UnstyledButton>
                )
              })}
            </SimpleGrid>
          </Stack>
        )}
      </TarjetaSeccion>

      {reserva.profesional && (
        <TarjetaSeccion
          titulo="2. Día y horario"
          descripcion="Los horarios se reservan con al menos 2 horas de anticipación."
          icono={<IconCalendarCheck size={18} />}
        >
          {reserva.disponibilidad.cargando ? (
            <EstadoCargando filas={2} alto={32} />
          ) : reserva.disponibilidad.error ? (
            <Alert color="red" variant="light">
              {reserva.disponibilidad.error}
            </Alert>
          ) : reserva.dias.length === 0 ? (
            <EstadoVacio
              icono={<IconCalendarOff size={24} stroke={1.6} />}
              mensaje="No hay horarios libres en los próximos días."
              descripcion="Probá con otro profesional o comunicate con la clínica."
            />
          ) : (
            <Stack>
              <ScrollArea type="auto" offsetScrollbars>
                <Chip.Group
                  value={reserva.fecha}
                  onChange={(v) => reserva.elegirFecha(v as string)}
                >
                  <Group gap="xs" wrap="nowrap">
                    {reserva.dias.map((d) => (
                      <Chip key={d.fecha} value={d.fecha} variant="outline">
                        {formatearDiaCalendario(d.fecha, 'corto')} · {d.franjas.length}
                      </Chip>
                    ))}
                  </Group>
                </Chip.Group>
              </ScrollArea>
              {reserva.fecha ? (
                <SimpleGrid cols={{ base: 3, xs: 4, sm: 6, lg: 8 }} spacing="xs">
                  {reserva.franjas.map((f) => (
                    <Button
                      key={f.horaInicio}
                      variant={reserva.horaInicio === f.horaInicio ? 'filled' : 'default'}
                      onClick={() => reserva.setHoraInicio(f.horaInicio)}
                    >
                      {f.horaInicio}
                    </Button>
                  ))}
                </SimpleGrid>
              ) : (
                <Text size="sm" c="dimmed">
                  Elegí un día para ver sus horarios.
                </Text>
              )}
            </Stack>
          )}
        </TarjetaSeccion>
      )}

      {listo && (
        <TarjetaSeccion titulo="3. Confirmación" icono={<IconCalendarCheck size={18} />}>
          <Stack>
            <Text>
              <Text span fw={600}>
                {formatearDiaCalendario(reserva.fecha)}
              </Text>{' '}
              a las{' '}
              <Text span fw={600}>
                {reserva.horaInicio}
              </Text>{' '}
              con{' '}
              <Text span fw={600}>
                {nombreProfesional(reserva.profesional!)}
              </Text>
              .
            </Text>
            <Textarea
              label="Motivo de la consulta (opcional)"
              placeholder="Ej. control, dolor en una muela, limpieza..."
              maxLength={500}
              value={motivo}
              onChange={(e) => setMotivo(e.currentTarget.value)}
            />
            {reserva.error && (
              <Alert color="red" variant="light">
                {reserva.error}
              </Alert>
            )}
            <Group justify="flex-end">
              <Button loading={reserva.reservando} onClick={() => void confirmar()}>
                Confirmar reserva
              </Button>
            </Group>
          </Stack>
        </TarjetaSeccion>
      )}
    </Stack>
  )
}
