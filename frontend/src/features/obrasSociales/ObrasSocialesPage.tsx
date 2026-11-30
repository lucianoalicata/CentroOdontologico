import { useState } from 'react'
import { Stack } from '@mantine/core'
import { IconPlus } from '@tabler/icons-react'
import { useObrasSocialesAdmin } from '../../application/obrasSociales/useObrasSocialesAdmin'
import type { ObraSocialDto } from '../../domain/obrasSociales/types'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'
import { ModalConfirmacion } from '../../ui/molecules/ModalConfirmacion/ModalConfirmacion'
import { ObraSocialFormModal } from '../../ui/organisms/ObraSocialFormModal/ObraSocialFormModal'
import { TablaObrasSociales } from '../../ui/organisms/TablaObrasSociales/TablaObrasSociales'

/** Page: obras sociales con las que trabaja la clínica (administrador). */
export function ObrasSocialesPage() {
  const { obrasSociales, cargando, guardar, darDeBaja, reactivar } = useObrasSocialesAdmin()
  const [aDarDeBaja, setADarDeBaja] = useState<ObraSocialDto | null>(null)
  const [modal, setModal] = useState<{ abierto: boolean; obraSocial: ObraSocialDto | null }>({
    abierto: false,
    obraSocial: null,
  })

  return (
    <Stack>
      <CabeceraPagina
        titulo="Obras sociales"
        descripcion="Cobertura y forma de presentación de cada obra social: planilla para el Círculo Odontológico o carga en su portal."
        etiquetaAccion="Nueva obra social"
        iconoAccion={<IconPlus size={16} />}
        onAccion={() => setModal({ abierto: true, obraSocial: null })}
      />
      <TablaObrasSociales
        obrasSociales={obrasSociales}
        cargando={cargando}
        onEditar={(o) => setModal({ abierto: true, obraSocial: o })}
        onDarDeBaja={setADarDeBaja}
        onReactivar={(o) => void reactivar(o)}
      />
      <ModalConfirmacion
        abierto={aDarDeBaja !== null}
        titulo="Dar de baja la obra social"
        mensaje={aDarDeBaja ? `¿Das de baja ${aDarDeBaja.nombre}?` : ''}
        detalle="Ya no se podrán registrar afiliaciones nuevas. Las afiliaciones, cargos y presentaciones existentes se conservan."
        etiquetaConfirmar="Dar de baja"
        onConfirmar={() => {
          if (aDarDeBaja) void darDeBaja(aDarDeBaja)
          setADarDeBaja(null)
        }}
        onCerrar={() => setADarDeBaja(null)}
      />
      {modal.abierto && (
        <ObraSocialFormModal
          abierto
          obraSocial={modal.obraSocial}
          onCerrar={() => setModal({ abierto: false, obraSocial: null })}
          onGuardar={guardar}
        />
      )}
    </Stack>
  )
}
