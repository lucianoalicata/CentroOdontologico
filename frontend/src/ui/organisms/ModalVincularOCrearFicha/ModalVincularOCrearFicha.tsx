import { useEffect, useState } from 'react';
import {
  Alert,
  Button,
  Group,
  Modal,
  Stack,
  Tabs,
  Text,
  TextInput,
} from '@mantine/core';
import type {
  NuevaFichaRapidaInput,
  PacienteResumenFicha,
  TurnoAgendaOdontologo,
} from '../../../domain/turnos/agendaOdontologo';
import { agendaOdontologoRepository } from '../../../infrastructure/turnos/agendaOdontologoRespository';

interface ModalVincularOCrearFichaProps {
  turno: TurnoAgendaOdontologo | null;
  enviando: boolean;
  onClose: () => void;
  onVincular: (turnoId: string, ficha: PacienteResumenFicha) => Promise<void>;
  onCrearYVincular: (
    turnoId: string,
    input: NuevaFichaRapidaInput,
  ) => Promise<void>;
}

export function ModalVincularOCrearFicha({
  turno,
  enviando,
  onClose,
  onVincular,
  onCrearYVincular,
}: ModalVincularOCrearFichaProps) {
  const [busqueda, setBusqueda] = useState('');
  const [resultados, setResultados] = useState<PacienteResumenFicha[]>([]);
  const [fichaSeleccionadaId, setFichaSeleccionadaId] = useState<string | null>(
    null,
  );
  const [nombreCompleto, setNombreCompleto] = useState('');
  const [dni, setDni] = useState('');
  const [errorLocal, setErrorLocal] = useState<string | null>(null);

  useEffect(() => {
    if (!turno) return;
    setErrorLocal(null);
    setBusqueda('');
    setFichaSeleccionadaId(null);
    setNombreCompleto('');
    setDni('');
    void agendaOdontologoRepository
      .buscarFichasExistentes('')
      .then(setResultados);
  }, [turno]);

  const handleBuscar = async (valor: string) => {
    setBusqueda(valor);
    const items = await agendaOdontologoRepository.buscarFichasExistentes(valor);
    setResultados(items);
  };

  const handleConfirmarVinculacion = async () => {
    if (!turno) return;
    const ficha = resultados.find((r) => r.id === fichaSeleccionadaId);
    if (!ficha) {
      setErrorLocal('Seleccioná una ficha clínica existente para vincular.');
      return;
    }
    setErrorLocal(null);
    await onVincular(turno.id, ficha);
  };

  const handleConfirmarCreacion = async () => {
    if (!turno) return;
    if (!nombreCompleto.trim() || !dni.trim()) {
      setErrorLocal('Completá nombre completo y DNI para crear la ficha.');
      return;
    }
    setErrorLocal(null);
    await onCrearYVincular(turno.id, {
      nombreCompleto,
      dni,
      motivoConsulta: turno.motivo,
    });
  };

  return (
    <Modal
      opened={Boolean(turno)}
      onClose={onClose}
      title="Ficha clínica requerida para iniciar atención"
      centered
    >
      <Stack gap="md">
        <Text size="sm" c="dimmed">
          El turno de {turno?.horaInicio} a {turno?.horaFin} no tiene ficha
          clínica vinculada. Elegí una existente o creá una nueva para iniciar.
        </Text>

        {errorLocal && (
          <Alert color="red" variant="light">
            {errorLocal}
          </Alert>
        )}

        <Tabs defaultValue="vincular">
          <Tabs.List>
            <Tabs.Tab value="vincular">Vincular ficha</Tabs.Tab>
            <Tabs.Tab value="crear">Crear nueva ficha</Tabs.Tab>
          </Tabs.List>

          <Tabs.Panel value="vincular" pt="md">
            <Stack gap="sm">
              <TextInput
                label="Buscar por apellido, nombre o DNI"
                placeholder="Ej. Camila Pereyra o 38452910"
                value={busqueda}
                onChange={(e) => void handleBuscar(e.currentTarget.value)}
              />

              <Stack gap="xs">
                {resultados.map((ficha) => {
                  const activa = ficha.id === fichaSeleccionadaId;
                  return (
                    <Button
                      key={ficha.id}
                      variant={activa ? 'filled' : 'light'}
                      justify="space-between"
                      onClick={() => setFichaSeleccionadaId(ficha.id)}
                    >
                      <span>{ficha.nombreCompleto}</span>
                      <span>DNI {ficha.dni}</span>
                    </Button>
                  );
                })}
              </Stack>

              <Group justify="flex-end" mt="xs">
                <Button variant="subtle" onClick={onClose} disabled={enviando}>
                  Cancelar
                </Button>
                <Button
                  onClick={() => void handleConfirmarVinculacion()}
                  loading={enviando}
                >
                  Vincular e iniciar
                </Button>
              </Group>
            </Stack>
          </Tabs.Panel>

          <Tabs.Panel value="crear" pt="md">
            <Stack gap="sm">
              <TextInput
                label="Nombre y apellido"
                placeholder="Ej. Lucas Fernández"
                value={nombreCompleto}
                onChange={(e) => setNombreCompleto(e.currentTarget.value)}
              />
              <TextInput
                label="DNI"
                placeholder="Ej. 39112233"
                value={dni}
                onChange={(e) => setDni(e.currentTarget.value)}
              />
              <Group justify="flex-end" mt="xs">
                <Button variant="subtle" onClick={onClose} disabled={enviando}>
                  Cancelar
                </Button>
                <Button
                  onClick={() => void handleConfirmarCreacion()}
                  loading={enviando}
                >
                  Crear e iniciar
                </Button>
              </Group>
            </Stack>
          </Tabs.Panel>
        </Tabs>
      </Stack>
    </Modal>
  );
}