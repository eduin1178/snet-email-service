import { createFileRoute } from '@tanstack/react-router'

type WeatherForecast = {
  date: string
  temperatureC: number
  temperatureF: number
  summary: string | null
}

export const Route = createFileRoute('/weather')({
  loader: async (): Promise<WeatherForecast[]> => {
    const response = await fetch('/api/weatherforecast')
    if (!response.ok) {
      throw new Error(`Error ${response.status} al consultar la API`)
    }
    return response.json()
  },
  pendingComponent: () => <p className="text-slate-600">Cargando…</p>,
  errorComponent: ({ error }) => (
    <p className="text-red-600">
      No se pudo cargar el pronóstico:{' '}
      {error instanceof Error ? error.message : String(error)}
    </p>
  ),
  component: WeatherPage,
})

function WeatherPage() {
  const forecasts = Route.useLoaderData()

  return (
    <section className="space-y-4">
      <h1 className="text-3xl font-bold tracking-tight">Pronóstico</h1>
      <div className="overflow-hidden rounded-lg border border-slate-200 bg-white">
        <table className="w-full text-left text-sm">
          <thead className="bg-slate-100 text-slate-600">
            <tr>
              <th className="px-4 py-2 font-medium">Fecha</th>
              <th className="px-4 py-2 font-medium">Temp. (°C)</th>
              <th className="px-4 py-2 font-medium">Temp. (°F)</th>
              <th className="px-4 py-2 font-medium">Resumen</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-200">
            {forecasts.map((forecast) => (
              <tr key={forecast.date}>
                <td className="px-4 py-2">{forecast.date}</td>
                <td className="px-4 py-2">{forecast.temperatureC}</td>
                <td className="px-4 py-2">{forecast.temperatureF}</td>
                <td className="px-4 py-2">{forecast.summary}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </section>
  )
}
