import { Button, Container, Paper, Stack, Text, ThemeIcon, Title } from '@mantine/core'
import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'

interface Props {
  icono: ReactNode
  titulo: string
  mensaje: string
}

/** Aviso de pantalla completa (página inexistente o sin permiso) con el regreso al inicio. */
export function PantallaAviso({ icono, titulo, mensaje }: Props) {
  return (
    <Container size={460} py={80}>
      <Paper withBorder p="xl" shadow="xs">
        <Stack align="center" gap="sm" ta="center">
          <ThemeIcon variant="light" size={56} radius="xl">
            {icono}
          </ThemeIcon>
          <Title order={2}>{titulo}</Title>
          <Text c="dimmed">{mensaje}</Text>
          <Button component={Link} to="/" mt="sm">
            Volver al inicio
          </Button>
        </Stack>
      </Paper>
    </Container>
  )
}
