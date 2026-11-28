import { useNavigate } from 'react-router-dom';
import { Container, Stack, Title } from '@mantine/core';
import type { TurnoAgendaOdontologo } from '../../domain/turnos/agendaOdontologo';
import { useAgendaOdontologo } from '../../application/turnos/useAgendaOdontologo';
import { AgendaDiaOdontologo } from '../../ui/organisms/AgendaDiaOdontologo/AgendaDiaOdontologo';
import { ModalVincularOCrearFicha } from '../../ui/organisms/ModalVincularOCrearFicha/ModalVincularOCrearFicha';

export function AgendaOdontologoPage() {
  const navigate = useNavigate();
  const {
    fechaIso,
    setFechaIso,
    turnos,
    cargando,
    procesandoTurnoId,
    error,
    turnoPendienteFicha,
    solicitarInicioAtencion,
    vincularFichaEIniciar,
    crearFichaEIniciar,
    cerrarModalFicha,
  } = useAgendaOdontologo();

  const navegarAAtencion = (turno: TurnoAgendaOdontologo) => {
    navigate(`/atencion/${turno.id}`, { state: { turno } });
  };

  const handleIniciarAtencion = async (turno: TurnoAgendaOdontologo) => {
    const resultado = await solicitarInicioAtencion(turno);
    if (resultado?.estado === 'LISTO') {
      navegarAAtencion(resultado.turno);
    }
  };

  return (
    <Container size="md" py="md">
      <Stack gap="lg">
        <Title order={2}>Agenda del odontólogo</Title>

        <AgendaDiaOdontologo
          fechaIso={fechaIso}
          onCambiarFecha={setFechaIso}
          turnos={turnos}
          cargando={cargando}
          procesandoTurnoId={procesandoTurnoId}
          error={error}
          onIniciarAtencion={(turno) => void handleIniciarAtencion(turno)}
        />

        <ModalVincularOCrearFicha
          turno={turnoPendienteFicha}
          enviando={
            Boolean(turnoPendienteFicha) &&
            procesandoTurnoId === turnoPendienteFicha?.id
          }
          onClose={cerrarModalFicha}
          onVincular={async (turnoId, ficha) => {
            const iniciado = await vincularFichaEIniciar(turnoId, ficha);
            if (iniciado) navegarAAtencion(iniciado);
          }}
          onCrearYVincular={async (turnoId, input) => {
            const iniciado = await crearFichaEIniciar(turnoId, input);
            if (iniciado) navegarAAtencion(iniciado);
          }}
        />
      </Stack>
    </Container>
  );
}