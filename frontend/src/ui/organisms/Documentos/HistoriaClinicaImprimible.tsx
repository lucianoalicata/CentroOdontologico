import { Badge, Group, List, Stack, Text } from '@mantine/core'
import { entradasEnOrdenCronologico } from '../../../domain/documentos/documentos'
import type { EntradaHistoriaClinicaDto } from '../../../domain/historiaClinica/types'
import { formatearFechaCalendario, formatearFechaHora } from '../../../shared/utils/fechas'
import type { DatosClinicaDto } from '../../../domain/clinica/types'
import { DocumentoImprimible } from './DocumentoImprimible'

interface Props {
  clinica: DatosClinicaDto
  paciente: { nombre: string; apellido: string; dni: string; fechaNacimiento: string }
  entradas: EntradaHistoriaClinicaDto[]
  alertasMedicas?: string | null
  /** Resuelve el nombre del profesional cuando la entrada no lo trae. */
  nombreProfesional?: (odontologoId: number) => string
}

/**
 * Organism: copia de la historia clínica para el paciente (Ley 26.529). Incluye todas las
 * atenciones en orden cronológico; las corregidas se señalan junto a la que las corrige.
 */
export function HistoriaClinicaImprimible({
  clinica,
  paciente,
  entradas,
  alertasMedicas,
  nombreProfesional,
}: Props) {
  const ordenadas = entradasEnOrdenCronologico(entradas)
  return (
    <DocumentoImprimible
      clinica={clinica}
      titulo="Copia de historia clínica"
      destinatario={
        <Stack gap={2}>
          <Text size="sm">
            Paciente:{' '}
            <strong>
              {paciente.apellido}, {paciente.nombre}
            </strong>{' '}
            (DNI {paciente.dni})
          </Text>
          <Text size="sm">Nacimiento: {formatearFechaCalendario(paciente.fechaNacimiento)}</Text>
          {alertasMedicas && <Text size="sm">Alertas médicas: {alertasMedicas}</Text>}
        </Stack>
      }
      pie="Copia entregada al titular de la historia clínica (Ley 26.529, art. 14). Documento de carácter confidencial."
    >
      {ordenadas.length === 0 ? (
        <Text size="sm">No hay atenciones registradas.</Text>
      ) : (
        <Stack gap="md">
          {ordenadas.map((e) => (
            <Stack key={e.id} gap={4} style={{ breakInside: 'avoid' }}>
              <Group gap="xs">
                <Text size="sm" fw={700}>
                  {formatearFechaHora(e.fechaCreacion)}
                </Text>
                <Text size="sm" c="dimmed">
                  {e.odontologo ??
                    nombreProfesional?.(e.odontologoId) ??
                    `Profesional #${e.odontologoId}`}
                </Text>
                {e.corrigeEntradaId && (
                  <Badge size="xs" variant="outline" color="gray">
                    Corrige una atención anterior
                  </Badge>
                )}
                {(e.corregidaPorEntradaId || e.fueCorregida) && (
                  <Badge size="xs" variant="outline" color="gray">
                    Corregida
                  </Badge>
                )}
              </Group>
              {e.comentario && (
                <Text size="sm" style={{ whiteSpace: 'pre-line' }}>
                  {e.comentario}
                </Text>
              )}
              {e.prestaciones.length > 0 && (
                <List size="sm" spacing={0}>
                  {e.prestaciones.map((p) => (
                    <List.Item key={p.id}>
                      {p.titulo}
                      {p.piezaDental ? ` · pieza ${p.piezaDental}` : ''}
                      {p.cantidad > 1 ? ` · x${p.cantidad}` : ''}
                    </List.Item>
                  ))}
                </List>
              )}
            </Stack>
          ))}
        </Stack>
      )}
    </DocumentoImprimible>
  )
}
