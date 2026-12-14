// Formatos para la UI: siempre Intl con locale es-CO (ver skill `ui-design`).
const locale = 'es-CO'

const dateFormatter = new Intl.DateTimeFormat(locale, { dateStyle: 'medium' })
const dateTimeFormatter = new Intl.DateTimeFormat(locale, {
  dateStyle: 'medium',
  timeStyle: 'short',
})
const numberFormatter = new Intl.NumberFormat(locale)
const percentFormatter = new Intl.NumberFormat(locale, {
  style: 'percent',
  maximumFractionDigits: 1,
})

export const formatDate = (value: string | Date) =>
  dateFormatter.format(new Date(value))

export const formatDateTime = (value: string | Date) =>
  dateTimeFormatter.format(new Date(value))

export const formatNumber = (value: number) => numberFormatter.format(value)

export const formatPercent = (value: number) => percentFormatter.format(value)
