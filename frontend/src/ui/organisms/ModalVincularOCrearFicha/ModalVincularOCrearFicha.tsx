import { useState } from 'react'
import { Alert, Button, Group, Loader, Modal, Paper, Stack, Text } from '@mantine/core'
import { IconLink, IconUserPlus } from '@tabler/icons-react'
import { useBuscarPacientes } from '../../../application/pacientes/useBuscarPacientes'
import { valoresInicialesDesdeTurno } from '../../../domain/turnos/reglas'
import type { TurnoAgendaItemDto } from '../../../domain/turnos/types'
import { EstadoVacio } from '../../atoms/EstadoVacio/EstadoVacio'
import { BuscadorTexto } from '../../molecules/BuscadorTexto/BuscadorTexto'
import { PacienteFormModal } from '../PacienteFormModal/PacienteFormModal'

interface ModalVincularOCrearFichaProps {
  item: TurnoAgendaItemDto | null
  enviando: boolean
  onClose: () => void
  /** Vincula la ficha al turno e inicia la atención. */
  onVincular: (turnoId: number, pacienteId: number) => Promise<void>
}

/**
 * Organism: un turno sin ficha no se puede atender. Ofrece vincular una ficha
 * existente o crear una nueva con los datos provisorios del entre-turno precargados.
 */
export function ModalVincularOCrearFicha({
  item,
  enviando,
  onClose,
  onVincular,
}: ModalVincularOCrearFichaProps) {
  const [filtro, setFiltro] = useState(item?.turno.pacienteWalkInDni ?? '')
  const [crearAbierto, setCrearAbierto] = useState(false)
  const { resultados, buscando, error } = useBuscarPacientes(filtro, item !== null)

  if (!item) return null
  const { turno } = item

  return (
    <>
      <Modal
        opened={!crearAbierto}
        onClose={onClose}
        title="Vincular ficha antes de atender"
        size="lg"
        centered
      >
        <Stack>
          <Alert color="orange" variant="light">
            Para iniciar la atención el turno necesita una ficha de paciente. Buscá una existente o
            creá una nueva con los datos provisorios.
          </Alert>

          <Paper withBorder p="sm" radius="md" bg="gray.0">
            <Text size="sm" fw={600}>
              {item.nombrePaciente}
            </Text>
            <Text size="xs" c="dimmed">
              {turno.pacienteWalkInTelefono
                ? `Tel. ${turno.pacienteWalkInTelefono}`
                : 'Sin teléfono'}
              {turno.pacienteWalkInDni ? ` · DNI ${turno.pacienteWalkInDni}` : ''}
            </Text>
          </Paper>

          <BuscadorTexto
            value={filtro}
            onChange={setFiltro}
            placeholder="Buscar ficha por DNI o apellido..."
          />

          {error && (
            <Alert color="red" variant="light">
              {error}
            </Alert>
          )}

          {buscando ? (
            <Group justify="center" py="md">
              <Loader size="sm" />
            </Group>
          ) : resultados.length === 0 ? (
            <EstadoVacio mensaje="No hay fichas que coincidan con la búsqueda." />
          ) : (
            <Stack gap="xs">
              {resultados.map((p) => (
                <Paper key={p.id} withBorder p="xs" radius="md">
                  <Group justify="space-between" wrap="nowrap">
                    <div>
                      <Text size="sm" fw={500}>
                        {p.apellido}, {p.nombre}
                      </Text>
                      <Text size="xs" c="dimmed">
                        DNI {p.dni} · Tel. {p.telefono}
                      </Text>
                    </div>
                    <Button
                      size="xs"
                      variant="light"
                      leftSection={<IconLink size={14} />}
                      loading={enviando}
                      onClick={() => void onVincular(turno.id, p.id)}
                    >
                      Vincular
                    </Button>
                  </Group>
                </Paper>
              ))}
            </Stack>
          )}

          <Group justify="space-between">
            <Button variant="default" onClick={onClose} disabled={enviando}>
              Cancelar
            </Button>
            <Button
              leftSection={<IconUserPlus size={16} />}
              onClick={() => setCrearAbierto(true)}
              disabled={enviando}
            >
              Crear ficha
            </Button>
          </Group>
        </Stack>
      </Modal>

      <PacienteFormModal
        abierto={crearAbierto}
        onCerrar={() => setCrearAbierto(false)}
        valoresIniciales={valoresInicialesDesdeTurno(turno)}
        onGuardado={(paciente) => {
          setCrearAbierto(false)
          void onVincular(turno.id, paciente.id)
        }}
      />
    </>
  )
}
