import { IconLock } from '@tabler/icons-react'
import { PantallaAviso } from '../components/PantallaAviso'

/** Page: acceso denegado (403). */
export function ProhibidoPage() {
  return (
    <PantallaAviso
      icono={<IconLock size={28} stroke={1.6} />}
      titulo="Acceso restringido"
      mensaje="Tu usuario no tiene permiso para ver esta sección."
    />
  )
}
