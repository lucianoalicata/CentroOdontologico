import { useState } from 'react'
import { Alert, Button, Group, Modal, Stack, Text, Textarea, Title } from '@mantine/core'
import { IconCalendarOff, IconCalendarPlus } from '@tabler/icons-react'
import { Link } from 'react-router-dom'
import { useMisTurnos } from '../../application/portal/usePortalPaciente'
import { separarTurnos } from '../../domain/portal/reglas'
import type { TurnoPacienteDto } from '../../domain/portal/types'
import { RUTAS } from '../../routes/rutas'
import { formatearDiaCalendario } from '../../shared/utils/fechas'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { EstadoVacio } from '../../ui/atoms/EstadoVacio/EstadoVacio'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { TarjetaTurno } from '../../ui/molecules/TarjetaTurno/TarjetaTurno'

/** Page: turnos del paciente (próximos y anteriores) con la cancelación en línea. */
export function MisTurnosPage() {
  const { turnos, cargando, error, recargar, cancelar, cancelando } = useMisTurnos()
  const [aCancelar, setACancelar] = useState<TurnoPacienteDto | null>(null)
  const [motivo, setMotivo] = useState('')
  const { proximos, anteriores } = separarTurnos(turnos)

  async function confirmar() {
    if (!aCancelar) return
    if (await cancelar(aCancelar, motivo)) {
      setACancelar(null)
      setMotivo('')
    }
  }

  const botonReservar = (
    <Button component={Link} to={RUTAS.portalReservar} leftSection={<IconCalendarPlus size={18} />}>
      Reservar turno
    </Button>
  )

  return (
    <Stack gap="lg">
      <CabeceraPagina
        titulo="Mis turnos"
        descripcion="Podés cancelar en línea con al menos 24 horas de anticipación."
        extra={botonReservar}
      />

      {cargando && turnos.length === 0 ? (
        <EstadoCargando filas={4} alto={56} />
      ) : error ? (
        <Alert color="red" variant="light" title="No se pudieron cargar tus turnos">
          <Group justify="space-between">
            {error}
            <Button size="xs" variant="light" color="red" onClick={recargar}>
              Reintentar
            </Button>
          </Group>
        </Alert>
      ) : (
        <>
          <Stack gap="sm">
            <Title order={4}>Próximos</Title>
            {proximos.length === 0 ? (
              <EstadoVacio
                icono={<IconCalendarOff size={24} stroke={1.6} />}
                mensaje="No tenés turnos próximos."
                descripcion="Elegí profesional, día y horario en pocos pasos."
                accion={botonReservar}
              />
            ) : (
              proximos.map((turno) => (
                <TarjetaTurno
                  key={turno.id}
                  turno={turno}
                  acciones={
                    turno.puedeCancelar ? (
                      <Button
                        variant="light"
                        color="red"
                        size="xs"
                        onClick={() => setACancelar(turno)}
                      >
                        Cancelar
                      </Button>
                    ) : undefined
                  }
                  nota={
                    !turno.puedeCancelar && turno.estado === 'Pendiente' ? (
                      <Text size="xs" c="orange.8">
                        Faltan menos de 24 horas: para cancelarlo, comunicate con la clínica.
                      </Text>
                    ) : undefined
                  }
                />
              ))
            )}
          </Stack>

          {anteriores.length > 0 && (
            <Stack gap="sm">
              <Title order={4}>Anteriores</Title>
              {anteriores.map((turno) => (
                <TarjetaTurno key={turno.id} turno={turno} />
              ))}
            </Stack>
          )}
        </>
      )}

      <Modal opened={aCancelar !== null} onClose={() => setACancelar(null)} title="Cancelar turno">
        {aCancelar && (
          <Stack>
            <Text size="sm">
              ¿Cancelás tu turno del {formatearDiaCalendario(aCancelar.fecha)} a las{' '}
              {aCancelar.horaInicio} con {aCancelar.odontologo}? El horario quedará libre para otro
              paciente.
            </Text>
            <Textarea
              label="Motivo (opcional)"
              placeholder="Ej. viaje, cambio de horario laboral..."
              maxLength={500}
              value={motivo}
              onChange={(e) => setMotivo(e.currentTarget.value)}
            />
            <Group justify="flex-end">
              <Button variant="default" onClick={() => setACancelar(null)} disabled={cancelando}>
                Volver
              </Button>
              <Button color="red" loading={cancelando} onClick={() => void confirmar()}>
                Cancelar turno
              </Button>
            </Group>
          </Stack>
        )}
      </Modal>
    </Stack>
  )
}
