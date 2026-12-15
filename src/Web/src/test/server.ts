import { setupServer } from 'msw/node'

// Servidor MSW global. Cada test agrega sus handlers con server.use(...) (skill `frontend-tests`).
export const server = setupServer()
