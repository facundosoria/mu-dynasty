import { createMockApp } from './app';

const DEFAULT_PORT = 4010;
const port = Number(process.env['MU_MOCK_PORT'] ?? DEFAULT_PORT);

createMockApp().listen(port, (error) => {
  if (error) throw error;
  console.log(`Mock server listening on http://localhost:${String(port)}`);
});
