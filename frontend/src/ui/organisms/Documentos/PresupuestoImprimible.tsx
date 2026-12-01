import { Group, Stack, Table, Text } from '@mantine/core'
import { numeroPresupuesto } from '../../../domain/documentos/documentos'
import type { PresupuestoDto } from '../../../domain/pagos/types'
import type { PacienteDto } from '../../../domain/pacientes/types'
import { formatearFechaCalendario } from '../../../shared/utils/fechas'
import { formatearPrecio } from '../../../shared/utils/moneda'
import type { DatosClinicaDto } from '../../../domain/clinica/types'
import { DocumentoImprimible } from './DocumentoImprimible'

interface Props {
  clinica: DatosClinicaDto
  paciente: PacienteDto
  presupuesto: PresupuestoDto
  /** Nombre del profesional que lo confeccionó. */
  odontologo?: string | null
}

/** Organism: presupuesto para entregar al paciente, con su vigencia. */
export function PresupuestoImprimible({ clinica, paciente, presupuesto, odontologo }: Props) {
  return (
    <DocumentoImprimible
      clinica={clinica}
      titulo="Presupuesto"
      numero={numeroPresupuesto(presupuesto.id)}
      destinatario={
        <Stack gap={2}>
          <Text size="sm">
            Paciente:{' '}
            <strong>
              {paciente.apellido}, {paciente.nombre}
            </strong>{' '}
            (DNI {paciente.dni})
          </Text>
          <Text size="sm">
            Fecha: {formatearFechaCalendario(presupuesto.fecha)} · Válido hasta el{' '}
            {formatearFechaCalendario(presupuesto.vencimiento)}
          </Text>
          {odontologo && <Text size="sm">Profesional: {odontologo}</Text>}
        </Stack>
      }
      pie="Los importes son a valores particulares y pueden variar si cambia la cobertura del paciente o vence el presupuesto."
    >
      <Stack gap="sm">
        <Table striped withTableBorder>
          <Table.Thead>
            <Table.Tr>
              <Table.Th>Prestación</Table.Th>
              <Table.Th>Pieza</Table.Th>
              <Table.Th ta="right">Cantidad</Table.Th>
              <Table.Th ta="right">Precio</Table.Th>
              <Table.Th ta="right">Subtotal</Table.Th>
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {presupuesto.items.map((item, i) => (
              <Table.Tr key={`${item.codigo}-${i}`}>
                <Table.Td>
                  {item.titulo}
                  <Text span size="xs" c="dimmed">
                    {' '}
                    ({item.codigo})
                  </Text>
                </Table.Td>
                <Table.Td>{item.piezaDental ?? '—'}</Table.Td>
                <Table.Td ta="right">{item.cantidad}</Table.Td>
                <Table.Td ta="right">{formatearPrecio(item.precioUnitario)}</Table.Td>
                <Table.Td ta="right">
                  {formatearPrecio(item.precioUnitario * item.cantidad)}
                </Table.Td>
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
        <Group justify="flex-end">
          <Text fw={700}>Total: {formatearPrecio(presupuesto.total)}</Text>
        </Group>
        {presupuesto.observaciones && (
          <Text size="sm">Observaciones: {presupuesto.observaciones}</Text>
        )}
      </Stack>
    </DocumentoImprimible>
  )
}
