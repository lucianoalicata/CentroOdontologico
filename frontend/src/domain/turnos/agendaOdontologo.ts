export type EstadoTurnoAgenda =
  | 'Programado'
  | 'Confirmado'
  | 'EnAtencion'
  | 'Finalizado'
  | 'Cancelado'
  | 'Ausente';

export interface TurnoAgendaOdontologo {
  id: string;
  horaInicio: string; // "09:00"
  horaFin: string; // "09:30"
  estado: EstadoTurnoAgenda;
  motivo: string;
  pacienteId: string | null;
  pacienteNombre: string | null;
  pacienteDni: string | null;
  fichaClinicaId: string | null;
  tieneFichaClinica: boolean;
}

export interface PacienteResumenFicha {
  id: string;
  nombreCompleto: string;
  dni: string;
  fichaClinicaId: string;
}

export interface NuevaFichaRapidaInput {
  nombreCompleto: string;
  dni: string;
  motivoConsulta?: string;
}

export type ResultadoInicioAtencion =
  | { estado: 'LISTO'; turno: TurnoAgendaOdontologo }
  | { estado: 'REQUIERE_FICHA'; turno: TurnoAgendaOdontologo };

const ESTADOS_INICIABLES: ReadonlySet<EstadoTurnoAgenda> = new Set([
  'Programado',
  'Confirmado',
  'EnAtencion',
]);

export function puedeIniciarAtencion(turno: TurnoAgendaOdontologo): boolean {
  return ESTADOS_INICIABLES.has(turno.estado);
}

export function turnoRequiereFicha(turno: TurnoAgendaOdontologo): boolean {
  return !turno.pacienteId || !turno.fichaClinicaId || !turno.tieneFichaClinica;
}