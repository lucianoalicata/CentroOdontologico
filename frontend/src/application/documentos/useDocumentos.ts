import { useConsulta } from '../comun/useConsulta'
import { buscarPago } from '../../domain/documentos/documentos'
import { historiaClinicaRepository } from '../../infrastructure/historiaClinica/historiaClinicaRepository'
import { odontologosRepository } from '../../infrastructure/odontologos/odontologosRepository'
import { pacientesRepository } from '../../infrastructure/pacientes/pacientesRepository'
import {
  cuentaCorrienteRepository,
  presupuestosRepository,
} from '../../infrastructure/pagos/pagosRepository'
import { portalRepository } from '../../infrastructure/portal/portalRepository'

/** Casos de uso de los documentos imprimibles: cada uno reúne los datos de un documento. */

export function useComprobantePago(pacienteId: number, pagoId: number) {
  return useConsulta(async () => {
    const [paciente, cuenta] = await Promise.all([
      pacientesRepository.obtenerPorId(pacienteId),
      cuentaCorrienteRepository.obtener(pacienteId),
    ])
    const encontrado = buscarPago(cuenta, pagoId)
    if (!encontrado) throw new Error('El pago no corresponde a este paciente.')
    return { paciente, ...encontrado }
  }, [pacienteId, pagoId])
}

export function usePresupuestoImprimible(pacienteId: number, presupuestoId: number) {
  return useConsulta(async () => {
    const [paciente, presupuestos, odontologos] = await Promise.all([
      pacientesRepository.obtenerPorId(pacienteId),
      presupuestosRepository.listar(pacienteId),
      odontologosRepository.listarActivos().catch(() => []),
    ])
    const presupuesto = presupuestos.find((p) => p.id === presupuestoId)
    if (!presupuesto) throw new Error('El presupuesto no corresponde a este paciente.')
    const odontologo = odontologos.find((o) => o.id === presupuesto.odontologoId)
    return {
      paciente,
      presupuesto,
      odontologo: odontologo ? `${odontologo.apellido}, ${odontologo.nombre}` : null,
    }
  }, [pacienteId, presupuestoId])
}

/** Copia de la historia clínica que imprime el personal clínico para entregar al paciente. */
export function useHistoriaClinicaImprimible(pacienteId: number) {
  return useConsulta(async () => {
    const [paciente, historia] = await Promise.all([
      pacientesRepository.obtenerPorId(pacienteId),
      historiaClinicaRepository.obtener(pacienteId),
    ])
    const entradas = await historiaClinicaRepository.listarEvolucion(pacienteId)
    return { paciente, alertasMedicas: historia.alertasMedicas, entradas }
  }, [pacienteId])
}

/** Copia de la historia clínica que imprime el propio paciente desde el portal. */
export function useMiHistoriaClinicaImprimible() {
  return useConsulta(async () => {
    const [datos, entradas] = await Promise.all([
      portalRepository.obtenerMisDatos(),
      portalRepository.listarAtenciones(),
    ])
    return { paciente: datos, entradas }
  }, [])
}
