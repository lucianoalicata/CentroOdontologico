import { defineConfig } from 'vitest/config';

// Las pruebas corren con la zona horaria de la clínica para detectar
// corrimientos de fecha al convertir entre UTC y hora local.
export default defineConfig({
  test: {
    environment: 'node',
    include: ['src/**/*.test.ts'],
    env: { TZ: 'America/Argentina/Buenos_Aires' },
  },
});
