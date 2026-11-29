import { useState } from 'react';
import { Badge, Box, Group, Paper, Stack, Text } from '@mantine/core';
import { MARCAS_ODONTOGRAMA_PRUEBA } from '../../../domain/odontograma/datosPrueba';
import {
  COLOR_ETAPA,
  condicionPorId,
  NOMBRE_CARA,
  type CaraDental,
  type Denticion,
  type MarcaOdontograma,
} from '../../../domain/odontograma/types';
import { BocaOdontogramaSvg } from './BocaOdontogramaSvg';
import { LeyendaOdontograma } from './LeyendaOdontograma';

export interface OdontogramaVisorProps {
  marcas?: MarcaOdontograma[];
  denticion?: Denticion;
  soloLectura?: boolean;
  modoCara?: boolean;
  onCaraClick?: (pieza: number, cara: CaraDental) => void;
  onPiezaClick?: (pieza: number) => void;
}

export function OdontogramaVisor({
  marcas = MARCAS_ODONTOGRAMA_PRUEBA,
  denticion = 'permanente',
  soloLectura = true,
  modoCara = false,
  onCaraClick,
  onPiezaClick,
}: OdontogramaVisorProps) {
  const [piezaSeleccionada, setPiezaSeleccionada] = useState<number | null>(null);

  const marcasPiezaSeleccionada = piezaSeleccionada
    ? marcas.filter((m) => m.pieza === piezaSeleccionada)
    : [];

  return (
    <Stack gap="md">
      <Paper withBorder p="md" radius="md" bg="gray.0">
        <Box maw={540} mx="auto">
          <BocaOdontogramaSvg
            marcas={marcas}
            denticion={denticion}
            piezaSeleccionada={piezaSeleccionada}
            soloLectura={soloLectura}
            modoCara={modoCara}
            onCaraClick={(pieza, cara) => {
              setPiezaSeleccionada(pieza);
              onCaraClick?.(pieza, cara);
            }}
            onPiezaClick={(pieza) => {
              setPiezaSeleccionada(pieza);
              onPiezaClick?.(pieza);
            }}
          />
        </Box>
      </Paper>

      {piezaSeleccionada !== null && (
        <Paper withBorder p="sm" radius="md">
          <Group justify="space-between" mb={marcasPiezaSeleccionada.length > 0 ? 'xs' : 0}>
            <Text size="sm" fw={700}>
              Pieza FDI #{piezaSeleccionada}
            </Text>
            <Text size="xs" c="dimmed">
              {marcasPiezaSeleccionada.length} registro(s)
            </Text>
          </Group>
          {marcasPiezaSeleccionada.length === 0 ? (
            <Text size="xs" c="dimmed">
              Sin condiciones registradas en esta pieza.
            </Text>
          ) : (
            <Group gap="xs" wrap="wrap">
              {marcasPiezaSeleccionada.map((m, idx) => {
                const def = condicionPorId(m.condicion);
                return (
                  <Badge
                    key={m.id ?? `${m.pieza}-${idx}`}
                    size="sm"
                    variant="outline"
                    style={{ borderColor: def.color, color: def.color }}
                    rightSection={
                      <Box
                        w={7}
                        h={7}
                        style={{ borderRadius: '50%', backgroundColor: COLOR_ETAPA[m.etapa] }}
                      />
                    }
                  >
                    {def.nombre}
                    {m.cara ? ` (${NOMBRE_CARA[m.cara]})` : ''} · {m.etapa}
                  </Badge>
                );
              })}
            </Group>
          )}
        </Paper>
      )}

      <LeyendaOdontograma />
    </Stack>
  );
}