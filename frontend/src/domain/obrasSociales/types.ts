// Tipos del módulo de obras sociales. Coinciden con los DTOs del backend.

export type ModalidadPresentacion = 'PlanillaCirculo' | 'PortalWeb'
export type EstadoVerificacion = 'SinVerificar' | 'Activa' | 'Suspendida' | 'Inexistente'
export type EstadoPresentacion = 'Abierta' | 'Presentada' | 'Cerrada'
export type EstadoItemPresentacion = 'Pendiente' | 'CargadoEnPortal' | 'Aceptado' | 'Rechazado'

export interface ObraSocialDto {
  id: number
  codigo: string
  nombre: string
  modalidad: ModalidadPresentacion
  porcentajeCobertura: number
  urlPortal: string | null
  activo: boolean
}

export interface GuardarObraSocialDto {
  codigo?: string
  nombre: string
  modalidad: ModalidadPresentacion
  porcentajeCobertura: number
  urlPortal: string | null
}

export interface AfiliacionDto {
  id: number
  pacienteId: number
  obraSocialId: number
  obraSocialCodigo: string
  obraSocialNombre: string
  modalidad: ModalidadPresentacion
  porcentajeCobertura: number
  numeroAfiliado: string
  plan: string | null
  estadoVerificacion: EstadoVerificacion
  fechaVerificacion: string | null // ISO UTC
  detalleVerificacion: string | null
  puedeFacturarse: boolean
}

export interface GuardarAfiliacionDto {
  obraSocialId?: number
  numeroAfiliado: string
  plan: string | null
}

export interface ItemPresentacionDto {
  itemCargoId: number
  cargoId: number
  pacienteId: number
  nombrePaciente: string
  numeroAfiliado: string
  fecha: string // YYYY-MM-DD
  codigo: string
  titulo: string
  cantidad: number
  piezaDental: number | null
  monto: number
  estado: EstadoItemPresentacion
  codigoAutorizacion: string | null
  motivoRechazo: string | null
}

export interface PresentacionDto {
  id: number
  obraSocialId: number
  obraSocialNombre: string
  modalidad: ModalidadPresentacion
  anio: number
  mes: number
  estado: EstadoPresentacion
  fechaPresentacion: string | null // YYYY-MM-DD
  pendientes: number
  totalPresentado: number
  totalAceptado: number
  totalRechazado: number
  items: ItemPresentacionDto[]
}
