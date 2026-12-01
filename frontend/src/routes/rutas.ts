import type { Rol } from '../auth/tipos'

export const RUTAS = {
  login: '/login',
  registro: '/registro',
  odontologo: '/odontologo',
  inicioOdontologo: '/odontologo/inicio',
  atencion: '/atencion/:turnoId',
  secretaria: '/secretaria',
  agendaRecepcion: '/recepcion/agenda',
  historialTurnos: '/turnos/historial',
  administrador: '/administrador',
  adminPersonal: '/administrador/personal',
  adminClinica: '/administrador/clinica',
  adminIndicadores: '/administrador/indicadores',
  paciente: '/paciente',
  portalTurnos: '/paciente/turnos',
  portalReservar: '/paciente/turnos/nuevo',
  portalSalud: '/paciente/salud',
  portalCuenta: '/paciente/cuenta',
  portalMisDatos: '/paciente/mis-datos',
  pacientes: '/pacientes',
  disponibilidad: '/disponibilidad',
  prestaciones: '/prestaciones',
  obrasSociales: '/obras-sociales',
  presentaciones: '/presentaciones',
  caja: '/caja',
  fichaPaciente: '/pacientes/:pacienteId',
  cuentaPaciente: '/pacientes/:pacienteId/cuenta',
  historiaClinica: '/pacientes/:pacienteId/historia-clinica',
  odontograma: '/pacientes/:pacienteId/odontograma',
  prohibido: '/prohibido',
  // Documentos imprimibles (se abren en otra pestaña, sin el menú)
  imprimirComprobante: '/imprimir/pacientes/:pacienteId/pagos/:pagoId',
  imprimirPresupuesto: '/imprimir/pacientes/:pacienteId/presupuestos/:presupuestoId',
  imprimirHistoriaClinica: '/imprimir/pacientes/:pacienteId/historia-clinica',
  imprimirMiHistoriaClinica: '/imprimir/mi-historia-clinica',
} as const

export const rutaHistoriaClinica = (pacienteId: number) =>
  `/pacientes/${pacienteId}/historia-clinica`

/** Ficha del paciente; con `pestana`, abre esa sección (si el rol la puede ver). */
export const rutaFichaPaciente = (pacienteId: number, pestana?: string) =>
  `/pacientes/${pacienteId}${pestana ? `?pestana=${pestana}` : ''}`

export const rutaCuentaPaciente = (pacienteId: number) => `/pacientes/${pacienteId}/cuenta`

export const rutaImprimirComprobante = (pacienteId: number, pagoId: number) =>
  `/imprimir/pacientes/${pacienteId}/pagos/${pagoId}`

export const rutaImprimirPresupuesto = (pacienteId: number, presupuestoId: number) =>
  `/imprimir/pacientes/${pacienteId}/presupuestos/${presupuestoId}`

export const rutaImprimirHistoriaClinica = (pacienteId: number) =>
  `/imprimir/pacientes/${pacienteId}/historia-clinica`

export const rutaAtencion = (turnoId: number) => `/atencion/${turnoId}`

export const rutaOdontograma = (pacienteId: number) => `/pacientes/${pacienteId}/odontograma`

// Si un usuario tiene varios roles, se usa el primero de esta lista
const PRIORIDAD: { rol: Rol; ruta: string }[] = [
  { rol: 'Odontologo', ruta: RUTAS.inicioOdontologo },
  { rol: 'Secretaria', ruta: RUTAS.secretaria },
  { rol: 'Administrador', ruta: RUTAS.administrador },
  { rol: 'Paciente', ruta: RUTAS.paciente },
]

// Pantalla inicial según los roles del usuario
export function rutaInicial(roles: Rol[]): string {
  return PRIORIDAD.find((p) => roles.includes(p.rol))?.ruta ?? RUTAS.login
}
