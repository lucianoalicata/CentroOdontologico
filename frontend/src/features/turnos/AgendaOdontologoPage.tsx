import { useNavigate } from 'react-router-dom'
import { Alert, Container, Stack } from '@mantine/core'
import {
  obtenerFechaHoyIso,
  useAgendaOdontologo,
} from '../../application/turnos/useAgendaOdontologo'
import { rutaAtencion } from '../../routes/rutas'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { AgendaDiaOdontologo } from '../../ui/organisms/AgendaDiaOdontologo/AgendaDiaOdontologo'
import { ModalVincularOCrearFicha } from '../../ui/organisms/ModalVincularOCrearFicha/ModalVincularOCrearFicha'

/** Page: agenda del día del odontólogo logueado, desde donde inicia cada atención. */
export function AgendaOdontologoPage() {
  const navigate = useNavigate()
  const hoyIso = obtenerFechaHoyIso()
  const {
    odontologoId,
    fechaIso,
    setFechaIso,
    turnos,
    cargando,
    error,
    procesandoTurnoId,
    turnoPendienteFicha,
    cerrarModalFicha,
    iniciarAtencion,
    vincularEIniciar,
  } = useAgendaOdontologo()

  const irAAtencion = (turnoId: number) => navigate(rutaAtencion(turnoId))

  if (odontologoId === null) {
    return (
      <Alert color="red" variant="light">
        Tu usuario no tiene un perfil de odontólogo asociado.
      </Alert>
    )
  }

  return (
    <Container size="md" py="md">
      <Stack gap="lg">
        <CabeceraPagina
          titulo="Mi agenda"
          descripcion="Iniciá la atención de cada turno del día. Los entre-turnos se atienden por orden de llegada."
        />

        <AgendaDiaOdontologo
          fechaIso={fechaIso}
          hoyIso={hoyIso}
          onCambiarFecha={setFechaIso}
          turnos={turnos}
          cargando={cargando}
          procesandoTurnoId={procesandoTurnoId}
          error={error}
          onIniciarAtencion={async (item) => {
            const turnoId = await iniciarAtencion(item)
            if (turnoId) irAAtencion(turnoId)
          }}
          onContinuarAtencion={(item) => irAAtencion(item.turno.id)}
        />

        <ModalVincularOCrearFicha
          key={turnoPendienteFicha?.turno.id ?? 'cerrado'}
          item={turnoPendienteFicha}
          enviando={
            turnoPendienteFicha !== null && procesandoTurnoId === turnoPendienteFicha.turno.id
          }
          onClose={cerrarModalFicha}
          onVincular={async (turnoId, pacienteId) => {
            const iniciado = await vincularEIniciar(turnoId, pacienteId)
            if (iniciado) irAAtencion(iniciado)
          }}
        />
      </Stack>
    </Container>
  )
}
