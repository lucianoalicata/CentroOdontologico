import { Group, Stack, Table, Text } from '@mantine/core'
import { numeroComprobante, saldoLuegoDelPago } from '../../../domain/documentos/documentos'
import { ETIQUETA_MEDIO_PAGO } from '../../../domain/pagos/reglas'
import type { CargoDto, PagoDto } from '../../../domain/pagos/types'
import type { PacienteDto } from '../../../domain/pacientes/types'
import { formatearFechaCalendario, formatearFechaHora } from '../../../shared/utils/fechas'
import { formatearPrecio } from '../../../shared/utils/moneda'
import type { DatosClinicaDto } from '../../../domain/clinica/types'
import { DocumentoImprimible } from './DocumentoImprimible'

interface Props {
  clinica: DatosClinicaDto
  paciente: PacienteDto
  cargo: CargoDto
  pago: PagoDto
}

/** Organism: comprobante de un pago registrado (constancia interna, no es factura fiscal). */
export function ComprobantePago({ clinica, paciente, cargo, pago }: Props) {
  return (
    <DocumentoImprimible
      clinica={clinica}
      titulo="Comprobante de pago"
      numero={numeroComprobante(pago.id)}
      destinatario={
        <Text size="sm">
          Recibimos de{' '}
          <strong>
            {paciente.apellido}, {paciente.nombre}
          </strong>{' '}
          (DNI {paciente.dni}) la suma de <strong>{formatearPrecio(pago.monto)}</strong>.
        </Text>
      }
      pie="Constancia de pago emitida por la clínica. No es válida como factura."
    >
      <Stack gap="sm">
        <Table withRowBorders={false} verticalSpacing={4}>
          <Table.Tbody>
            <Table.Tr>
              <Table.Td c="dimmed" w={200}>
                Fecha del pago
              </Table.Td>
              <Table.Td>{formatearFechaHora(pago.fecha)}</Table.Td>
            </Table.Tr>
            <Table.Tr>
              <Table.Td c="dimmed">Medio de pago</Table.Td>
              <Table.Td>{ETIQUETA_MEDIO_PAGO[pago.medio]}</Table.Td>
            </Table.Tr>
            <Table.Tr>
              <Table.Td c="dimmed">Concepto</Table.Td>
              <Table.Td>
                {cargo.concepto} (cargo del {formatearFechaCalendario(cargo.fecha)})
              </Table.Td>
            </Table.Tr>
            {pago.numeroCuota && (
              <Table.Tr>
                <Table.Td c="dimmed">Cuota</Table.Td>
                <Table.Td>
                  {pago.numeroCuota} de {cargo.cuotas.length}
                </Table.Td>
              </Table.Tr>
            )}
            {cargo.obraSocialNombre && (
              <Table.Tr>
                <Table.Td c="dimmed">Cobertura</Table.Td>
                <Table.Td>
                  {cargo.obraSocialNombre} ({cargo.porcentajeCobertura}%) · a cargo del paciente{' '}
                  {formatearPrecio(cargo.montoPaciente)}
                </Table.Td>
              </Table.Tr>
            )}
          </Table.Tbody>
        </Table>
        <Group justify="space-between">
          <Text size="sm">
            Importe a cargo del paciente: {formatearPrecio(cargo.montoPaciente)}
          </Text>
          <Text size="sm" fw={600}>
            Saldo luego de este pago: {formatearPrecio(saldoLuegoDelPago(cargo, pago.id))}
          </Text>
        </Group>
      </Stack>
    </DocumentoImprimible>
  )
}
