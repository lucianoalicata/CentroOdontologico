import type { ReactNode } from 'react'
import { useParams } from 'react-router-dom'
import { Alert, Container } from '@mantine/core'
import {
  useComprobantePago,
  useHistoriaClinicaImprimible,
  useMiHistoriaClinicaImprimible,
  usePresupuestoImprimible,
} from '../../application/documentos/useDocumentos'
import { useDatosClinica } from '../../application/clinica/useDatosClinica'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { ComprobantePago } from '../../ui/organisms/Documentos/ComprobantePago'
import { HistoriaClinicaImprimible } from '../../ui/organisms/Documentos/HistoriaClinicaImprimible'
import { PresupuestoImprimible } from '../../ui/organisms/Documentos/PresupuestoImprimible'

/**
 * Pages de documentos imprimibles. Se abren en una pestaña aparte, sin el menú de la aplicación;
 * los datos y los permisos los resuelve la API.
 */

function idDeRuta(valor: string | undefined): number {
  const id = Number(valor)
  return Number.isInteger(id) && id > 0 ? id : 0
}

function Estado<T>({
  consulta,
  children,
}: {
  consulta: { datos: T | null; cargando: boolean; error: string | null }
  children: (datos: T) => ReactNode
}) {
  return (
    <Container size="md" py="md">
      {consulta.cargando && !consulta.datos ? (
        <EstadoCargando filas={6} alto={24} />
      ) : !consulta.datos ? (
        <Alert color="red" variant="light">
          {consulta.error ?? 'No se pudo preparar el documento.'}
        </Alert>
      ) : (
        children(consulta.datos)
      )}
    </Container>
  )
}

export function ComprobantePagoPage() {
  const clinica = useDatosClinica()
  const { pacienteId, pagoId } = useParams()
  const consulta = useComprobantePago(idDeRuta(pacienteId), idDeRuta(pagoId))
  return (
    <Estado consulta={consulta}>
      {(d) => (
        <ComprobantePago clinica={clinica} paciente={d.paciente} cargo={d.cargo} pago={d.pago} />
      )}
    </Estado>
  )
}

export function PresupuestoImprimiblePage() {
  const clinica = useDatosClinica()
  const { pacienteId, presupuestoId } = useParams()
  const consulta = usePresupuestoImprimible(idDeRuta(pacienteId), idDeRuta(presupuestoId))
  return (
    <Estado consulta={consulta}>
      {(d) => (
        <PresupuestoImprimible
          clinica={clinica}
          paciente={d.paciente}
          presupuesto={d.presupuesto}
          odontologo={d.odontologo}
        />
      )}
    </Estado>
  )
}

export function HistoriaClinicaImprimiblePage() {
  const clinica = useDatosClinica()
  const { pacienteId } = useParams()
  const consulta = useHistoriaClinicaImprimible(idDeRuta(pacienteId))
  return (
    <Estado consulta={consulta}>
      {(d) => (
        <HistoriaClinicaImprimible
          clinica={clinica}
          paciente={d.paciente}
          entradas={d.entradas}
          alertasMedicas={d.alertasMedicas}
        />
      )}
    </Estado>
  )
}

export function MiHistoriaClinicaImprimiblePage() {
  const clinica = useDatosClinica()
  const consulta = useMiHistoriaClinicaImprimible()
  return (
    <Estado consulta={consulta}>
      {(d) => (
        <HistoriaClinicaImprimible clinica={clinica} paciente={d.paciente} entradas={d.entradas} />
      )}
    </Estado>
  )
}
