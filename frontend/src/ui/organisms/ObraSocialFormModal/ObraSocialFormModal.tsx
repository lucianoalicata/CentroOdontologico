import { useState } from 'react'
import { Button, Group, Modal, NumberInput, Select, Stack, Text, TextInput } from '@mantine/core'
import { useForm } from '@mantine/form'
import { ETIQUETA_MODALIDAD } from '../../../domain/obrasSociales/reglas'
import type {
  GuardarObraSocialDto,
  ModalidadPresentacion,
  ObraSocialDto,
} from '../../../domain/obrasSociales/types'

interface Props {
  abierto: boolean
  obraSocial: ObraSocialDto | null
  onCerrar: () => void
  onGuardar: (dto: GuardarObraSocialDto, id?: number) => Promise<boolean>
}

interface Valores {
  codigo: string
  nombre: string
  modalidad: ModalidadPresentacion
  porcentajeCobertura: number | string
  urlPortal: string
}

/** Organism: alta y edición de una obra social. El código no se edita: la identifica. */
export function ObraSocialFormModal({ abierto, obraSocial, onCerrar, onGuardar }: Props) {
  const [guardando, setGuardando] = useState(false)
  const form = useForm<Valores>({
    initialValues: {
      codigo: obraSocial?.codigo ?? '',
      nombre: obraSocial?.nombre ?? '',
      modalidad: obraSocial?.modalidad ?? 'PlanillaCirculo',
      porcentajeCobertura: obraSocial?.porcentajeCobertura ?? 50,
      urlPortal: obraSocial?.urlPortal ?? '',
    },
    validate: {
      codigo: (v) => (!obraSocial && !v.trim() ? 'El código es obligatorio.' : null),
      nombre: (v) => (!v.trim() ? 'El nombre es obligatorio.' : null),
      porcentajeCobertura: (v) =>
        Number(v) < 0 || Number(v) > 100 ? 'Debe estar entre 0 y 100.' : null,
    },
  })

  async function guardar(valores: Valores) {
    setGuardando(true)
    const dto: GuardarObraSocialDto = {
      codigo: obraSocial ? undefined : valores.codigo.trim(),
      nombre: valores.nombre.trim(),
      modalidad: valores.modalidad,
      porcentajeCobertura: Number(valores.porcentajeCobertura),
      urlPortal: valores.modalidad === 'PortalWeb' ? valores.urlPortal.trim() || null : null,
    }
    const ok = await onGuardar(dto, obraSocial?.id)
    setGuardando(false)
    if (ok) onCerrar()
  }

  return (
    <Modal
      opened={abierto}
      onClose={onCerrar}
      title={obraSocial ? 'Editar obra social' : 'Nueva obra social'}
      centered
    >
      <form onSubmit={form.onSubmit(guardar)}>
        <Stack>
          <Group grow>
            <TextInput
              label="Código"
              description="Sigla, por ejemplo OSDE"
              withAsterisk={!obraSocial}
              disabled={Boolean(obraSocial)}
              maxLength={20}
              {...form.getInputProps('codigo')}
            />
            <NumberInput
              label="Cobertura (%)"
              min={0}
              max={100}
              decimalScale={2}
              {...form.getInputProps('porcentajeCobertura')}
            />
          </Group>
          <TextInput
            label="Nombre"
            withAsterisk
            maxLength={100}
            {...form.getInputProps('nombre')}
          />
          <Select
            label="Cómo se presentan las prestaciones"
            allowDeselect={false}
            data={(Object.keys(ETIQUETA_MODALIDAD) as ModalidadPresentacion[]).map((m) => ({
              value: m,
              label: ETIQUETA_MODALIDAD[m],
            }))}
            {...form.getInputProps('modalidad')}
          />
          {form.values.modalidad === 'PortalWeb' ? (
            <TextInput
              label="URL del portal"
              placeholder="https://"
              maxLength={200}
              {...form.getInputProps('urlPortal')}
            />
          ) : (
            <Text size="xs" c="dimmed">
              Las prestaciones se imprimen en una planilla mensual para presentar en el Círculo
              Odontológico.
            </Text>
          )}
          <Group justify="flex-end">
            <Button variant="default" onClick={onCerrar} disabled={guardando}>
              Cancelar
            </Button>
            <Button type="submit" loading={guardando}>
              Guardar
            </Button>
          </Group>
        </Stack>
      </form>
    </Modal>
  )
}
