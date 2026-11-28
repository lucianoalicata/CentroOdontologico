import { Badge } from '@mantine/core';
import type { EstadoTurnoAgenda } from '../../../domain/turnos/agendaOdontologo';

interface EstadoTurnoBadgeProps {
  estado: EstadoTurnoAgenda;
}

const CONFIG_ESTADO: Record<
  EstadoTurnoAgenda,
  { label: string; color: string }
> = {
  Programado: { label: 'Programado', color: 'blue' },
  Confirmado: { label: 'Confirmado', color: 'teal' },
  EnAtencion: { label: 'En atención', color: 'orange' },
  Finalizado: { label: 'Finalizado', color: 'green' },
  Cancelado: { label: 'Cancelado', color: 'red' },
  Ausente: { label: 'Ausente', color: 'gray' },
};

export function EstadoTurnoBadge({ estado }: EstadoTurnoBadgeProps) {
  const cfg = CONFIG_ESTADO[estado];
  return (
    <Badge color={cfg.color} variant="light">
      {cfg.label}
    </Badge>
  );
}