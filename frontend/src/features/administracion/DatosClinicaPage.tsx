import { useState } from 'react'
import { Alert, Button, Group, Paper, SimpleGrid, Stack, Text, TextInput } from '@mantine/core'
import { useEditarDatosClinica } from '../../application/clinica/useDatosClinica'
import type { DatosClinicaDto } from '../../domain/clinica/types'
import { EstadoCargando } from '../../ui/atoms/EstadoCargando/EstadoCargando'
import { CabeceraPagina } from '../../ui/molecules/CabeceraPagina/CabeceraPagina'

function Formulario({
  datos,
  guardando,
  onGuardar,
}: {
  datos: DatosClinicaDto
  guardando: boolean
  onGuardar: (datos: DatosClinicaDto) => Promise<boolean>
}) {
  const [campos, setCampos] = useState({
    nombre: datos.nombre,
    telefono: datos.telefono ?? '',
    direccion: datos.direccion ?? '',
    email: datos.email ?? '',
    cuit: datos.cuit ?? '',
  })
  const cambiar = (campo: keyof typeof campos) => (e: React.ChangeEvent<HTMLInputElement>) =>
    setCampos({ ...campos, [campo]: e.currentTarget.value })
  const opcional = (valor: string) => (valor.trim() ? valor.trim() : null)

  return (
    <form
      onSubmit={(e) => {
        e.preventDefault()
        void onGuardar({
          nombre: campos.nombre,
          telefono: opcional(campos.telefono),
          direccion: opcional(campos.direccion),
          email: opcional(campos.email),
          cuit: opcional(campos.cuit),
        })
      }}
    >
      <Stack>
        <SimpleGrid cols={{ base: 1, sm: 2 }}>
          <TextInput
            label="Nombre de la clínica"
            required
            value={campos.nombre}
            onChange={cambiar('nombre')}
          />
          <TextInput label="Teléfono" value={campos.telefono} onChange={cambiar('telefono')} />
          <TextInput label="Dirección" value={campos.direccion} onChange={cambiar('direccion')} />
          <TextInput label="Email" type="email" value={campos.email} onChange={cambiar('email')} />
          <TextInput
            label="CUIT"
            placeholder="30-12345678-9"
            description="Se valida el dígito verificador."
            value={campos.cuit}
            onChange={cambiar('cuit')}
          />
        </SimpleGrid>
        <Group justify="flex-end">
          <Button type="submit" loading={guardando}>
            Guardar
          </Button>
        </Group>
      </Stack>
    </form>
  )
}

/** Page: datos institucionales de la clínica (administrador). */
export function DatosClinicaPage() {
  const { datos, cargando, error, guardar, guardando } = useEditarDatosClinica()

  return (
    <Stack gap="lg">
      <CabeceraPagina
        titulo="Datos de la clínica"
        descripcion="Encabezan los comprobantes, presupuestos, copias de historia clínica y planillas, y se usan en los recordatorios."
      />
      <Paper withBorder p="lg">
        {cargando && !datos ? (
          <EstadoCargando filas={4} alto={28} />
        ) : !datos ? (
          <Alert color="red" variant="light">
            {error ?? 'No se pudieron cargar los datos de la clínica.'}
          </Alert>
        ) : (
          <Stack>
            <Formulario
              key={JSON.stringify(datos)}
              datos={datos}
              guardando={guardando}
              onGuardar={guardar}
            />
            <Text size="xs" c="dimmed">
              Mientras no se carguen, los documentos muestran "Centro Odontológico".
            </Text>
          </Stack>
        )}
      </Paper>
    </Stack>
  )
}
