import { defineConfig } from 'orval'

// Genera el cliente de la API desde el OpenAPI que produce `dotnet build` (skill `data-fetching`).
export default defineConfig({
  api: {
    input: { target: './openapi/Api.json' },
    output: {
      mode: 'tags-split',
      target: './src/api/generated',
      schemas: './src/api/generated/model',
      client: 'react-query',
      httpClient: 'fetch',
      mock: true,
      clean: true,
      override: {
        mutator: { path: './src/api/http.ts', name: 'customFetch' },
        fetch: { includeHttpResponseReturnType: false },
        // useQuery y useMutation quedan por defecto: GET → query, el resto → mutación.
        query: { useSuspenseQuery: true },
      },
    },
  },
  apiZod: {
    input: { target: './openapi/Api.json' },
    output: {
      mode: 'tags-split',
      target: './src/api/generated',
      client: 'zod',
      fileExtension: '.zod.ts',
    },
  },
})
