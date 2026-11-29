import { useState } from 'react'
import {
  ActionIcon,
  Badge,
  Button,
  Group,
  Paper,
  Select,
  Stack,
  Table,
  Text,
  TextInput,
  Tooltip,
} from '@mantine/core'
import { IconPlus, IconShieldCheck, IconTrash } from '@tabler/icons-react'
import { ETIQUETA_MODALIDAD, ETIQUETA_VERIFICACION } from '../../../domain/obrasSociales/reglas'
import type {
  AfiliacionDto,
  GuardarAfiliacionDto,
  ObraSocialDto,
} from '../../../domain/obrasSociales/types'
import { formatearFechaHora } from '../../../shared/utils/fechas'
import { EstadoVacio } from '../../atoms/EstadoVacio/EstadoVacio'

interface Props {
  afiliaciones: AfiliacionDto[]
  disponibles: ObraSocialDto[]
  procesandoId: number | null
  onRegistrar: (dto: GuardarAfiliacionDto) => Promise<boolean>
  onVerificar: (a: AfiliacionDto) => void
  onDarDeBaja: (a: AfiliacionDto) => void
}

/**
 * Organism: coberturas del paciente. Solo una afiliación verificada como activa se usa para
 * facturar; la verificación consulta a la obra social (hoy, simulada).
 */
export function PanelAfiliaciones({
  afiliaciones,
  disponibles,
  procesandoId,
  onRegistrar,
  onVerificar,
  onDarDeBaja,
}: Props) {
  const [obraSocialId, setObraSocialId] = useState<string | null>(null)
  const [numero, setNumero] = useState('')
  const [plan, setPlan] = useState('')
  const [guardando, setGuardando] = useState(false)

  async function registrar() {
    if (!obraSocialId || !numero.trim()) return
    setGuardando(true)
    const ok = await onRegistrar({
      obraSocialId: Number(obraSocialId),
      numeroAfiliado: numero.trim(),
      plan: plan.trim() || null,
    })
    setGuardando(false)
    if (ok) {
      setObraSocialId(null)
      setNumero('')
      setPlan('')
    }
  }

  return (
    <Stack>
      <Paper withBorder radius="md" p="md">
        <Text fw={600} mb="xs">
          Agregar cobertura
        </Text>
        <Group align="flex-end" wrap="wrap">
          <Select
            label="Obra social"
            placeholder={disponibles.length ? 'Elegir' : 'Sin obras sociales disponibles'}
            data={disponibles.map((o) => ({
              value: String(o.id),
              label: `${o.nombre} (${o.porcentajeCobertura} %)`,
            }))}
            value={obraSocialId}
            onChange={setObraSocialId}
            disabled={disponibles.length === 0}
            w={240}
          />
          <TextInput
            label="Número de afiliado"
            value={numero}
            onChange={(e) => setNumero(e.currentTarget.value)}
            maxLength={30}
          />
          <TextInput
            label="Plan"
            value={plan}
            onChange={(e) => setPlan(e.currentTarget.value)}
            maxLength={60}
            w={120}
          />
          <Button
            leftSection={<IconPlus size={16} />}
            onClick={() => void registrar()}
            loading={guardando}
            disabled={!obraSocialId || !numero.trim()}
          >
            Agregar
          </Button>
        </Group>
      </Paper>

      <Paper withBorder radius="md" p="md">
        {afiliaciones.length === 0 ? (
          <EstadoVacio mensaje="El paciente no tiene coberturas: se factura como particular." />
        ) : (
          <Table verticalSpacing="sm">
            <Table.Thead>
              <Table.Tr>
                <Table.Th>Obra social</Table.Th>
                <Table.Th>Afiliado</Table.Th>
                <Table.Th>Presentación</Table.Th>
                <Table.Th>Verificación</Table.Th>
                <Table.Th ta="right">Acciones</Table.Th>
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {afiliaciones.map((a) => {
                const estado = ETIQUETA_VERIFICACION[a.estadoVerificacion]
                return (
                  <Table.Tr key={a.id}>
                    <Table.Td>
                      <Text fw={500}>{a.obraSocialNombre}</Text>
                      <Text size="xs" c="dimmed">
                        Cubre {a.porcentajeCobertura} %
                      </Text>
                    </Table.Td>
                    <Table.Td>
                      {a.numeroAfiliado}
                      {a.plan && (
                        <Text span size="xs" c="dimmed">
                          {' '}
                          · Plan {a.plan}
                        </Text>
                      )}
                    </Table.Td>
                    <Table.Td>
                      <Text size="sm">{ETIQUETA_MODALIDAD[a.modalidad]}</Text>
                    </Table.Td>
                    <Table.Td>
                      <Badge color={estado.color} variant="light">
                        {estado.etiqueta}
                      </Badge>
                      {a.fechaVerificacion && (
                        <Text size="xs" c="dimmed">
                          {formatearFechaHora(a.fechaVerificacion)}
                        </Text>
                      )}
                    </Table.Td>
                    <Table.Td>
                      <Group gap="xs" justify="flex-end" wrap="nowrap">
                        <Button
                          size="xs"
                          variant="light"
                          leftSection={<IconShieldCheck size={14} />}
                          loading={procesandoId === a.id}
                          onClick={() => onVerificar(a)}
                        >
                          Verificar
                        </Button>
                        <Tooltip label="Dar de baja">
                          <ActionIcon
                            variant="subtle"
                            color="red"
                            aria-label="Dar de baja"
                            onClick={() => onDarDeBaja(a)}
                          >
                            <IconTrash size={16} />
                          </ActionIcon>
                        </Tooltip>
                      </Group>
                    </Table.Td>
                  </Table.Tr>
                )
              })}
            </Table.Tbody>
          </Table>
        )}
      </Paper>
    </Stack>
  )
}
