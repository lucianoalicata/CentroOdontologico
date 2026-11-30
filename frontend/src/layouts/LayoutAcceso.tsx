import { Box, Group, List, Stack, Text, ThemeIcon, Title } from '@mantine/core'
import { IconCalendarCheck, IconFileText, IconShieldCheck } from '@tabler/icons-react'
import type { ReactNode } from 'react'
import { LogoSigo } from '../ui/atoms/LogoSigo/LogoSigo'

interface Props {
  titulo: string
  descripcion: string
  children: ReactNode
}

/**
 * Template: pantallas de acceso (inicio de sesión y registro). A la izquierda, la presentación
 * de la clínica; a la derecha, el formulario. En pantallas chicas solo se ve el formulario.
 */
export function LayoutAcceso({ titulo, descripcion, children }: Props) {
  return (
    <Box style={{ display: 'flex', minHeight: '100vh' }}>
      <Box
        visibleFrom="md"
        p={56}
        style={{
          flex: '0 0 44%',
          color: 'white',
          background:
            'linear-gradient(160deg, var(--mantine-color-clinica-8) 0%, var(--mantine-color-clinica-9) 70%, #033f45 100%)',
          display: 'flex',
          flexDirection: 'column',
          justifyContent: 'space-between',
        }}
      >
        <LogoSigo conNombre invertido tamanio={40} />

        <Stack gap="lg" maw={420}>
          <Title order={1} c="white" fw={650}>
            Tu atención odontológica, ordenada en un solo lugar.
          </Title>
          <List
            spacing="md"
            c="clinica.0"
            icon={
              <ThemeIcon color="white" variant="white" radius="xl" size={26}>
                <IconCalendarCheck size={15} color="var(--mantine-color-clinica-8)" />
              </ThemeIcon>
            }
          >
            <List.Item>Reservá y cancelá turnos con los profesionales de la clínica.</List.Item>
            <List.Item
              icon={
                <ThemeIcon color="white" variant="white" radius="xl" size={26}>
                  <IconFileText size={15} color="var(--mantine-color-clinica-8)" />
                </ThemeIcon>
              }
            >
              Consultá tus atenciones, tu odontograma y tu estado de cuenta.
            </List.Item>
            <List.Item
              icon={
                <ThemeIcon color="white" variant="white" radius="xl" size={26}>
                  <IconShieldCheck size={15} color="var(--mantine-color-clinica-8)" />
                </ThemeIcon>
              }
            >
              Tus datos clínicos solo los ven vos y tus profesionales.
            </List.Item>
          </List>
        </Stack>

        <Text size="xs" c="clinica.2">
          SIGO · Sistema Integral de Gestión Odontológica
        </Text>
      </Box>

      <Box
        style={{ flex: 1, display: 'flex', alignItems: 'center', justifyContent: 'center' }}
        p={{ base: 'md', sm: 'xl' }}
        bg="white"
      >
        <Stack w="100%" maw={440} gap="lg">
          <Group hiddenFrom="md">
            <LogoSigo conNombre />
          </Group>
          <div>
            <Title order={2} c="gray.9">
              {titulo}
            </Title>
            <Text c="dimmed" size="sm" mt={4}>
              {descripcion}
            </Text>
          </div>
          {children}
        </Stack>
      </Box>
    </Box>
  )
}
