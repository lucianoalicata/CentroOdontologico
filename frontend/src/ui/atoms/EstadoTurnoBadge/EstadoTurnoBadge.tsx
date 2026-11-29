import { Badge } from '@mantine/core'
import { ETIQUETA_ESTADO } from '../../../domain/turnos/reglas'
import type { EstadoTurno } from '../../../domain/turnos/types'

interface EstadoTurnoBadgeProps {
  estado: EstadoTurno
}

/** Atom: estado del turno con su color. */
export function EstadoTurnoBadge({ estado }: EstadoTurnoBadgeProps) {
  const { etiqueta, color } = ETIQUETA_ESTADO[estado]
  return (
    <Badge color={color} variant="light">
      {etiqueta}
    </Badge>
  )
}
