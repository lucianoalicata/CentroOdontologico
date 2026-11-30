import { IconMapOff } from '@tabler/icons-react'
import { PantallaAviso } from '../components/PantallaAviso'

/** Page: recurso no encontrado (404). */
export function NoEncontradoPage() {
  return (
    <PantallaAviso
      icono={<IconMapOff size={28} stroke={1.6} />}
      titulo="Página no encontrada"
      mensaje="La dirección ingresada no existe o cambió de lugar."
    />
  )
}
