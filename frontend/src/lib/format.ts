import { addMonths, format, parseISO } from 'date-fns'
import { pl } from 'date-fns/locale'
import { toast } from 'sonner'
import { ApiError, type CarCode } from '@/api/client'

const eurFormat = new Intl.NumberFormat('pl-PL', { style: 'currency', currency: 'EUR', minimumFractionDigits: 2 })

export const eur = (value: number) => eurFormat.format(value)

// Daty z API to tekst: dzień "2026-11-16", miesiąc "2026-11". parseISO czyta je jako czas lokalny,
// więc dzień nie przesuwa się przez strefę czasową.

/** "2026-11-16" → "pon., 16.11.2026" */
export const day = (iso: string) => format(parseISO(iso), 'EEE, dd.MM.yyyy', { locale: pl })

/** Backend zapisuje czas w UTC (datetime2 bez strefy): "2026-12-13T12:05:37" → czas lokalny. */
export const dateTime = (isoUtc: string) => format(parseISO(`${isoUtc}Z`), 'dd.MM.yyyy HH:mm')

/** "2026-11" → "listopad 2026" */
export const monthName = (month: string) => format(monthStart(month), 'LLLL yyyy', { locale: pl })

/** "2026-11" → Date 1.11.2026 */
export const monthStart = (month: string) => parseISO(`${month}-01`)

/** Date → "2026-11" */
export const toMonth = (date: Date) => format(date, 'yyyy-MM')

/** Date → "2026-11-16" */
export const toIsoDate = (date: Date) => format(date, 'yyyy-MM-dd')

/** "2026-11" przesunięty o [delta] miesięcy */
export const shiftMonth = (month: string, delta: number) => toMonth(addMonths(monthStart(month), delta))

export const carLabels: Record<CarCode, string> = {
  OWN_CAR: 'Prywatne',
  COMPANY_CAR: 'Służbowe',
  NONE: 'Bez auta',
}

/** Błąd API jako toast: każdy problem z domeny w osobnej linii. */
export function showError(error: unknown) {
  if (error instanceof ApiError) {
    toast.error(error.problems.length ? error.problems.map((p) => p.detail).join('\n') : error.message)
  } else {
    toast.error(error instanceof Error ? error.message : String(error))
  }
}

export const currentMonth = () => toMonth(new Date())
