import type { Rol } from '../auth/tipos'
import { RUTAS } from '../routes/rutas'

export interface ItemMenu {
  etiqueta: string
  ruta: string
}

// Cada módulo agrega acá sus pantallas, en la sección del rol que corresponda.
const MENU_POR_ROL: Record<Rol, ItemMenu[]> = {
  Odontologo: [
    { etiqueta: 'Mi agenda', ruta: RUTAS.odontologo },
    { etiqueta: 'Pacientes', ruta: RUTAS.pacientes },
    { etiqueta: 'Horarios', ruta: RUTAS.disponibilidad },
  ],
  Secretaria: [
    { etiqueta: 'Agenda del día', ruta: RUTAS.agendaRecepcion },
    { etiqueta: 'Pacientes', ruta: RUTAS.pacientes },
    { etiqueta: 'Presentaciones', ruta: RUTAS.presentaciones },
    { etiqueta: 'Horarios', ruta: RUTAS.disponibilidad },
  ],
  Administrador: [
    { etiqueta: 'Administración', ruta: RUTAS.administrador },
    { etiqueta: 'Prestaciones', ruta: RUTAS.prestaciones },
    { etiqueta: 'Obras sociales', ruta: RUTAS.obrasSociales },
    { etiqueta: 'Presentaciones', ruta: RUTAS.presentaciones },
    { etiqueta: 'Pacientes', ruta: RUTAS.pacientes },
    { etiqueta: 'Horarios', ruta: RUTAS.disponibilidad },
  ],
  Paciente: [{ etiqueta: 'Mi portal', ruta: RUTAS.paciente }],
}

// El menú de un usuario une los de todos sus roles, sin repetir pantallas.
export function menuParaRoles(roles: Rol[]): ItemMenu[] {
  const items = roles.flatMap((rol) => MENU_POR_ROL[rol])
  return items.filter((item, i) => items.findIndex((otro) => otro.ruta === item.ruta) === i)
}