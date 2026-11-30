import { Box, Button, Divider, Group, Paper, Stack, Text, Title } from '@mantine/core'
import { IconPrinter } from '@tabler/icons-react'
import type { ReactNode } from 'react'
import { DATOS_CLINICA } from '../../../domain/documentos/documentos'
import { formatearFechaHora } from '../../../shared/utils/fechas'

interface Props {
  titulo: string
  /** Número del documento (por ejemplo, "R-000123"). */
  numero?: string
  /** Datos de a quién corresponde (paciente, DNI). */
  destinatario: ReactNode
  /** Leyenda al pie del documento. */
  pie?: ReactNode
  children: ReactNode
}

/**
 * Organism: hoja imprimible con el encabezado de la clínica, el número y la fecha de emisión.
 * La barra con el botón "Imprimir" no sale en papel. Solo presentación.
 */
export function DocumentoImprimible({ titulo, numero, destinatario, pie, children }: Props) {
  return (
    <Stack maw={820} mx="auto" p="md" gap="md">
      <Group justify="flex-end" className="no-imprimir">
        <Button leftSection={<IconPrinter size={16} />} onClick={() => window.print()}>
          Imprimir
        </Button>
      </Group>

      <Paper withBorder p="xl" className="documento-imprimible">
        <Stack gap="md">
          <Group justify="space-between" align="flex-start">
            <div>
              <Title order={3}>{DATOS_CLINICA.nombre}</Title>
              <Text size="xs" c="dimmed">
                {DATOS_CLINICA.sistema}
              </Text>
            </div>
            <Box ta="right">
              <Text fw={700}>{titulo}</Text>
              {numero && <Text size="sm">N.º {numero}</Text>}
              <Text size="xs" c="dimmed">
                Emitido el {formatearFechaHora(new Date())}
              </Text>
            </Box>
          </Group>
          <Divider />
          <div>{destinatario}</div>
          <Divider />
          {children}
          {pie && (
            <>
              <Divider />
              <Text size="xs" c="dimmed">
                {pie}
              </Text>
            </>
          )}
        </Stack>
      </Paper>
    </Stack>
  )
}
