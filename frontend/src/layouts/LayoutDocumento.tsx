import { Suspense } from 'react'
import { Outlet } from 'react-router-dom'
import { EstadoCargando } from '../ui/atoms/EstadoCargando/EstadoCargando'

/** Layout de los documentos imprimibles: sin menú ni encabezado, solo la hoja. */
export function LayoutDocumento() {
  return (
    <Suspense fallback={<EstadoCargando filas={6} alto={22} />}>
      <Outlet />
    </Suspense>
  )
}
