import { Table, Text, Title } from '@mantine/core'
import { lineaContacto, type DatosClinicaDto } from '../../../domain/clinica/types'
import { nombrePeriodo } from '../../../domain/obrasSociales/reglas'
import type { PresentacionDto } from '../../../domain/obrasSociales/types'
import { formatearFechaCalendario } from '../../../shared/utils/fechas'
import { formatearPrecio } from '../../../shared/utils/moneda'

/**
 * Organism: planilla para presentar en el Círculo Odontológico. Solo se ve al imprimir
 * (clase planilla-imprimible en index.css).
 */
export function PlanillaCirculo({
  presentacion,
  clinica,
}: {
  presentacion: PresentacionDto
  /** Prestador que presenta la planilla (datos de la clínica). */
  clinica: DatosClinicaDto
}) {
  const contacto = lineaContacto(clinica)
  return (
    <div className="planilla-imprimible">
      <Text fw={700}>{clinica.nombre}</Text>
      {contacto && <Text size="xs">{contacto}</Text>}
      <Title order={3}>Planilla de prestaciones · {presentacion.obraSocialNombre}</Title>
      <Text mb="md">
        Período: {nombrePeriodo(presentacion.anio, presentacion.mes)} · Presentación N.º{' '}
        {presentacion.id}
      </Text>
      <Table withTableBorder withColumnBorders>
        <Table.Thead>
          <Table.Tr>
            <Table.Th>Fecha</Table.Th>
            <Table.Th>Paciente</Table.Th>
            <Table.Th>N.º de afiliado</Table.Th>
            <Table.Th>Código</Table.Th>
            <Table.Th>Prestación</Table.Th>
            <Table.Th>Pieza</Table.Th>
            <Table.Th>Cant.</Table.Th>
            <Table.Th ta="right">Importe</Table.Th>
            <Table.Th>Firma del afiliado</Table.Th>
          </Table.Tr>
        </Table.Thead>
        <Table.Tbody>
          {presentacion.items.map((i) => (
            <Table.Tr key={i.itemCargoId}>
              <Table.Td>{formatearFechaCalendario(i.fecha)}</Table.Td>
              <Table.Td>{i.nombrePaciente}</Table.Td>
              <Table.Td>{i.numeroAfiliado}</Table.Td>
              <Table.Td>{i.codigo}</Table.Td>
              <Table.Td>{i.titulo}</Table.Td>
              <Table.Td>{i.piezaDental ?? ''}</Table.Td>
              <Table.Td>{i.cantidad}</Table.Td>
              <Table.Td ta="right">{formatearPrecio(i.monto)}</Table.Td>
              <Table.Td w={140} />
            </Table.Tr>
          ))}
        </Table.Tbody>
      </Table>
      <Text mt="md" fw={700}>
        Total presentado: {formatearPrecio(presentacion.totalPresentado)}
      </Text>
      <Text mt="xl">Firma y sello del profesional: ______________________________</Text>
    </div>
  )
}
