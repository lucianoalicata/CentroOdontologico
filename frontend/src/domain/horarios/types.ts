export type DiaSemana = 1 | 2 | 3 | 4 | 5 | 6 | 7 // 1 = Lunes ... 7 = Domingo

export interface FranjaHorariaDto {
  id: number
  odontologoId: number
  diaSemana: DiaSemana
  horaInicio: string // "HH:mm"
  horaFin: string // "HH:mm"
  duracionTurnoMinutos: number
}

export interface GuardarFranjaHorariaDto {
  diaSemana: DiaSemana
  horaInicio: string // "HH:mm"
  horaFin: string // "HH:mm"
  duracionTurnoMinutos: number
}

export const DIAS_SEMANA: { valor: DiaSemana; etiqueta: string }[] = [
  { valor: 1, etiqueta: 'Lunes' },
  { valor: 2, etiqueta: 'Martes' },
  { valor: 3, etiqueta: 'Miércoles' },
  { valor: 4, etiqueta: 'Jueves' },
  { valor: 5, etiqueta: 'Viernes' },
  { valor: 6, etiqueta: 'Sábado' },
  { valor: 7, etiqueta: 'Domingo' },
]

const NOMBRES_API: Record<string, DiaSemana> = {
  Lunes: 1,
  Martes: 2,
  Miercoles: 3,
  Jueves: 4,
  Viernes: 5,
  Sabado: 6,
  Domingo: 7,
}

/** La API envía el día por nombre del enum ("Miercoles"); el frontend trabaja con el número. */
export function diaSemanaDesdeApi(valor: string | number): DiaSemana {
  if (typeof valor === 'number') return valor as DiaSemana
  const dia = NOMBRES_API[valor] ?? (Number(valor) as DiaSemana)
  if (!dia || dia < 1 || dia > 7) throw new Error(`Día de la semana desconocido: ${valor}`)
  return dia
}
