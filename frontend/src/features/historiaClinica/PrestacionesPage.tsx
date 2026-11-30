import { useState } from 'react'
import { IconPlus } from '@tabler/icons-react'
import { Stack } from '@mantine/core'
import { usePrestacionesAdmin } from '../../application/prestaciones/usePrestacionesAdmin'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { ModalConfirmacion } from '../../ui/molecules/ModalConfirmacion/ModalConfirmacion'
import { PrestacionFormModal } from '../../ui/organisms/PrestacionFormModal/PrestacionFormModal'
import { TablaPrestaciones } from '../../ui/organisms/TablaPrestaciones/TablaPrestaciones'
import type { PrestacionDto } from '../../domain/prestaciones/types'

/**
 * Page: ABM del catálogo de prestaciones (solo administrador).
 * Compone organisms y los conecta con los hooks de caso de uso.
 */
export function PrestacionesPage() {
  const {
    prestaciones,
    totalActivas,
    cargando,
    filtro,
    categoria,
    mostrarInactivas,
    cambiarFiltro,
    cambiarCategoria,
    cambiarMostrarInactivas,
    forzarRecarga,
    darDeBaja,
    reactivar,
  } = usePrestacionesAdmin()

  const [modalAbierto, setModalAbierto] = useState(false)
  const [prestacionEditar, setPrestacionEditar] = useState<PrestacionDto | null>(null)

  function abrirNueva() {
    setPrestacionEditar(null)
    setModalAbierto(true)
  }

  function abrirEditar(prestacion: PrestacionDto) {
    setPrestacionEditar(prestacion)
    setModalAbierto(true)
  }

  const [aDarDeBaja, setADarDeBaja] = useState<PrestacionDto | null>(null)

  async function confirmarBaja() {
    if (!aDarDeBaja) return
    await darDeBaja(aDarDeBaja)
    setADarDeBaja(null)
  }

  return (
    <Stack>
      <CabeceraPagina
        titulo="Prestaciones"
        descripcion={`Nomenclador de la clínica (${totalActivas} activas)`}
        etiquetaAccion="Nueva prestación"
        iconoAccion={<IconPlus size={16} />}
        onAccion={abrirNueva}
      />

      <TablaPrestaciones
        prestaciones={prestaciones}
        cargando={cargando}
        filtro={filtro}
        categoria={categoria}
        mostrarInactivas={mostrarInactivas}
        onCambiarFiltro={cambiarFiltro}
        onCambiarCategoria={cambiarCategoria}
        onCambiarMostrarInactivas={cambiarMostrarInactivas}
        onEditar={abrirEditar}
        onDarDeBaja={setADarDeBaja}
        onReactivar={reactivar}
      />

      <PrestacionFormModal
        abierto={modalAbierto}
        onCerrar={() => setModalAbierto(false)}
        onGuardado={forzarRecarga}
        prestacionEditar={prestacionEditar}
      />

      <ModalConfirmacion
        abierto={aDarDeBaja !== null}
        titulo="Dar de baja la prestación"
        mensaje={aDarDeBaja ? `¿Das de baja ${aDarDeBaja.codigo} · ${aDarDeBaja.titulo}?` : ''}
        detalle="Dejará de ofrecerse al registrar atenciones y presupuestos. El historial no se modifica y se puede reactivar."
        etiquetaConfirmar="Dar de baja"
        onConfirmar={() => void confirmarBaja()}
        onCerrar={() => setADarDeBaja(null)}
      />
    </Stack>
  )
}
