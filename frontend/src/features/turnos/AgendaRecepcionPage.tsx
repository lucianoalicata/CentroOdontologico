import { useState } from 'react'
import { Button, Checkbox, Group, Paper, Select, SimpleGrid, Stack, TextInput } from '@mantine/core'
import { IconCalendarPlus, IconRefresh } from '@tabler/icons-react'
import { useOdontologos } from '../../application/odontologos/useOdontologos'
import { useAgendaRecepcion } from '../../application/turnos/useAgendaRecepcion'
import type { TurnoAgendaItemDto } from '../../domain/turnos/types'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { AgendaDiaRecepcion } from '../../ui/organisms/AgendaDiaRecepcion/AgendaDiaRecepcion'
import { ModalCancelarTurno } from '../../ui/organisms/ModalCancelarTurno/ModalCancelarTurno'
import { ModalReprogramarTurno } from '../../ui/organisms/ModalReprogramarTurno/ModalReprogramarTurno'
import { TurnoFormModal } from '../../ui/organisms/TurnoFormModal/TurnoFormModal'

function obtenerFechaHoyLocal(): string {
  const ahora = new Date()
  const year = ahora.getFullYear()
  const month = String(ahora.getMonth() + 1).padStart(2, '0')
  const day = String(ahora.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

function nombreOdontologo(od: { id: number; nombre?: string | null; apellido?: string | null }) {
  return `${od.nombre ?? ''} ${od.apellido ?? ''}`.trim() || `Odontólogo #${od.id}`
}

export function AgendaRecepcionPage() {
  const { odontologos, cargando: cargandoOdontologos } = useOdontologos(true)

  const [odontologoSeleccionadoId, setOdontologoSeleccionadoId] = useState<number | null>(null)
  const [fecha, setFecha] = useState<string>(() => obtenerFechaHoyLocal())
  const [incluirCancelados, setIncluirCancelados] = useState(false)
  const [turnoACancelar, setTurnoACancelar] = useState<TurnoAgendaItemDto | null>(null)
  const [altaAbierta, setAltaAbierta] = useState(false)
  const [turnoAReprogramar, setTurnoAReprogramar] = useState<TurnoAgendaItemDto | null>(null)

  const odontologoId = odontologoSeleccionadoId ?? odontologos[0]?.id ?? null

  const {
    turnosProgramados,
    entreTurnos,
    cargando,
    error,
    accionandoTurnoId,
    recargar,
    cancelarTurno,
    marcarAusente,
    registrarLlegada,
    reprogramar,
  } = useAgendaRecepcion({ odontologoId, fecha, incluirCancelados })

  async function handleConfirmarCancelacion(turnoId: number, motivo: string) {
    await cancelarTurno(turnoId, motivo)
    setTurnoACancelar(null)
  }

  return (
    <Stack gap="lg">
      <CabeceraPagina
        titulo="Agenda del día"
        descripcion="Turnos programados y entre-turnos por odontólogo y fecha."
        etiquetaAccion="Nuevo turno"
        iconoAccion={<IconCalendarPlus size={18} />}
        onAccion={() => setAltaAbierta(true)}
      />

      <Paper withBorder radius="md" p="md">
        <SimpleGrid cols={{ base: 1, sm: 4 }} spacing="md" style={{ alignItems: 'end' }}>
          <Select
            label="Odontólogo"
            placeholder={
              cargandoOdontologos ? 'Cargando odontólogos...' : 'Sin odontólogos activos'
            }
            data={odontologos.map((od) => ({ value: String(od.id), label: nombreOdontologo(od) }))}
            value={odontologoId ? String(odontologoId) : null}
            onChange={(valor) => setOdontologoSeleccionadoId(valor ? Number(valor) : null)}
            disabled={cargandoOdontologos || odontologos.length === 0}
            allowDeselect={false}
          />
          <TextInput
            label="Fecha"
            type="date"
            value={fecha}
            onChange={(e) => setFecha(e.currentTarget.value || obtenerFechaHoyLocal())}
          />
          <Checkbox
            label="Mostrar cancelados"
            checked={incluirCancelados}
            onChange={(e) => setIncluirCancelados(e.currentTarget.checked)}
            mb={8}
          />
          <Group justify="flex-end">
            <Button
              variant="default"
              leftSection={<IconRefresh size={16} />}
              onClick={() => void recargar()}
              disabled={cargando || !odontologoId}
            >
              Actualizar
            </Button>
          </Group>
        </SimpleGrid>
      </Paper>

      <AgendaDiaRecepcion
        turnosProgramados={turnosProgramados}
        entreTurnos={entreTurnos}
        cargando={cargando}
        error={error}
        accionandoTurnoId={accionandoTurnoId}
        onSolicitarCancelar={(item) => setTurnoACancelar(item)}
        onMarcarAusente={(turnoId) => void marcarAusente(turnoId)}
        onRegistrarLlegada={(turnoId) => void registrarLlegada(turnoId)}
        onSolicitarReprogramar={setTurnoAReprogramar}
        hoyIso={obtenerFechaHoyLocal()}
      />

      <ModalReprogramarTurno
        key={turnoAReprogramar?.turno.id ?? 'cerrado-reprogramar'}
        item={turnoAReprogramar}
        enviando={turnoAReprogramar ? accionandoTurnoId === turnoAReprogramar.turno.id : false}
        onCerrar={() => setTurnoAReprogramar(null)}
        onConfirmar={reprogramar}
      />

      <ModalCancelarTurno
        key={turnoACancelar?.turno.id ?? 'cerrado'}
        item={turnoACancelar}
        enviando={turnoACancelar ? accionandoTurnoId === turnoACancelar.turno.id : false}
        onCerrar={() => setTurnoACancelar(null)}
        onConfirmar={handleConfirmarCancelacion}
      />

      {altaAbierta && (
        <TurnoFormModal
          abierto
          odontologoInicialId={odontologoId ?? undefined}
          fechaInicial={fecha}
          onCerrar={() => setAltaAbierta(false)}
          onGuardado={() => void recargar()}
        />
      )}
    </Stack>
  )
}
