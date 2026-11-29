import { apiClient } from '../http/apiClient';
import type {
  NuevaFichaRapidaInput,
  PacienteResumenFicha,
  TurnoAgendaOdontologo,
} from '../../domain/turnos/agendaOdontologo';

export interface AgendaOdontologoRepository {
  obtenerAgendaDia(fechaIso: string): Promise<TurnoAgendaOdontologo[]>;
  iniciarAtencion(turnoId: string): Promise<TurnoAgendaOdontologo>;
  buscarFichasExistentes(filtro: string): Promise<PacienteResumenFicha[]>;
  vincularFichaATurno(
    turnoId: string,
    ficha: PacienteResumenFicha,
  ): Promise<TurnoAgendaOdontologo>;
  crearYVincularFicha(
    turnoId: string,
    input: NuevaFichaRapidaInput,
  ): Promise<TurnoAgendaOdontologo>;
}

const USE_MOCK_AGENDA = true;

const mockTurnosPorFecha: Record<string, TurnoAgendaOdontologo[]> = {};

const MOCK_FICHAS: PacienteResumenFicha[] = [
  {
    id: 'pac-101',
    nombreCompleto: 'Camila Pereyra',
    dni: '38452910',
    fichaClinicaId: 'fc-501',
  },
  {
    id: 'pac-102',
    nombreCompleto: 'Martín Gómez',
    dni: '35118904',
    fichaClinicaId: 'fc-502',
  },
  {
    id: 'pac-103',
    nombreCompleto: 'Sofía Benítez',
    dni: '40982311',
    fichaClinicaId: 'fc-503',
  },
];

function construirTurnosIniciales(fechaIso: string): TurnoAgendaOdontologo[] {
  return [
    {
      id: `${fechaIso}-t1`,
      horaInicio: '09:00',
      horaFin: '09:30',
      estado: 'Confirmado',
      motivo: 'Control odontológico y limpieza',
      pacienteId: 'pac-101',
      pacienteNombre: 'Camila Pereyra',
      pacienteDni: '38452910',
      fichaClinicaId: 'fc-501',
      tieneFichaClinica: true,
    },
    {
      id: `${fechaIso}-t2`,
      horaInicio: '09:30',
      horaFin: '10:00',
      estado: 'Programado',
      motivo: 'Consulta por molestia en molar superior',
      pacienteId: null,
      pacienteNombre: 'Paciente sin ficha asignada',
      pacienteDni: null,
      fichaClinicaId: null,
      tieneFichaClinica: false,
    },
    {
      id: `${fechaIso}-t3`,
      horaInicio: '10:30',
      horaFin: '11:00',
      estado: 'Programado',
      motivo: 'Revisión de odontograma y presupuesto',
      pacienteId: 'pac-102',
      pacienteNombre: 'Martín Gómez',
      pacienteDni: '35118904',
      fichaClinicaId: 'fc-502',
      tieneFichaClinica: true,
    },
  ];
}

function getMockDia(fechaIso: string): TurnoAgendaOdontologo[] {
  if (!mockTurnosPorFecha[fechaIso]) {
    mockTurnosPorFecha[fechaIso] = construirTurnosIniciales(fechaIso);
  }
  return mockTurnosPorFecha[fechaIso];
}

class HttpAgendaOdontologoRepository implements AgendaOdontologoRepository {
  async obtenerAgendaDia(fechaIso: string): Promise<TurnoAgendaOdontologo[]> {
    if (USE_MOCK_AGENDA) {
      return [...getMockDia(fechaIso)];
    }
    const { data } = await apiClient.get<TurnoAgendaOdontologo[]>(
      '/api/turnos/mi-agenda',
      { params: { fecha: fechaIso } },
    );
    return data;
  }

  async iniciarAtencion(turnoId: string): Promise<TurnoAgendaOdontologo> {
    if (USE_MOCK_AGENDA) {
      for (const fecha of Object.keys(mockTurnosPorFecha)) {
        const idx = mockTurnosPorFecha[fecha].findIndex((t) => t.id === turnoId);
        if (idx !== -1) {
          const actualizado: TurnoAgendaOdontologo = {
            ...mockTurnosPorFecha[fecha][idx],
            estado: 'EnAtencion',
          };
          mockTurnosPorFecha[fecha][idx] = actualizado;
          return actualizado;
        }
      }
      throw new Error('Turno no encontrado en la agenda del día.');
    }

    const { data } = await apiClient.post<TurnoAgendaOdontologo>(
      `/api/turnos/${turnoId}/iniciar-atencion`,
    );
    return data;
  }

  async buscarFichasExistentes(filtro: string): Promise<PacienteResumenFicha[]> {
    if (USE_MOCK_AGENDA) {
      const q = filtro.trim().toLowerCase();
      if (!q) return MOCK_FICHAS;
      return MOCK_FICHAS.filter(
        (f) =>
          f.nombreCompleto.toLowerCase().includes(q) || f.dni.includes(q),
      );
    }

    const { data } = await apiClient.get<PacienteResumenFicha[]>(
      '/api/fichas-clinicas',
      { params: { q: filtro } },
    );
    return data;
  }

  async vincularFichaATurno(
    turnoId: string,
    ficha: PacienteResumenFicha,
  ): Promise<TurnoAgendaOdontologo> {
    if (USE_MOCK_AGENDA) {
      for (const fecha of Object.keys(mockTurnosPorFecha)) {
        const idx = mockTurnosPorFecha[fecha].findIndex((t) => t.id === turnoId);
        if (idx !== -1) {
          const actualizado: TurnoAgendaOdontologo = {
            ...mockTurnosPorFecha[fecha][idx],
            pacienteId: ficha.id,
            pacienteNombre: ficha.nombreCompleto,
            pacienteDni: ficha.dni,
            fichaClinicaId: ficha.fichaClinicaId,
            tieneFichaClinica: true,
          };
          mockTurnosPorFecha[fecha][idx] = actualizado;
          return actualizado;
        }
      }
      throw new Error('No se pudo vincular la ficha al turno.');
    }

    const { data } = await apiClient.post<TurnoAgendaOdontologo>(
      `/api/turnos/${turnoId}/vincular-ficha`,
      { fichaClinicaId: ficha.fichaClinicaId },
    );
    return data;
  }

  async crearYVincularFicha(
    turnoId: string,
    input: NuevaFichaRapidaInput,
  ): Promise<TurnoAgendaOdontologo> {
    if (USE_MOCK_AGENDA) {
      const nuevaFicha: PacienteResumenFicha = {
        id: `pac-${Date.now()}`,
        nombreCompleto: input.nombreCompleto.trim(),
        dni: input.dni.trim(),
        fichaClinicaId: `fc-${Date.now()}`,
      };
      MOCK_FICHAS.unshift(nuevaFicha);
      return this.vincularFichaATurno(turnoId, nuevaFicha);
    }

    const { data } = await apiClient.post<TurnoAgendaOdontologo>(
      `/api/turnos/${turnoId}/crear-ficha`,
      input,
    );
    return data;
  }
}

export const agendaOdontologoRepository: AgendaOdontologoRepository =
  new HttpAgendaOdontologoRepository();