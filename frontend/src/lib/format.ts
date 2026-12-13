import { toast } from 'sonner'
import { ApiError, type CarCode } from '@/api/client'

const eurFormat = new Intl.NumberFormat('pl-PL', { style: 'currency', currency: 'EUR', minimumFractionDigits: 2 })
const dateFormat = new Intl.DateTimeFormat('pl-PL', { weekday: 'short', day: '2-digit', month: '2-digit', year: 'numeric' })
const dateTimeFormat = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'short', timeStyle: 'short' })
const monthFormat = new Intl.DateTimeFormat('pl-PL', { month: 'long', year: 'numeric' })

export const eur = (value: number) => eurFormat.format(value)

/** "2026-11-16" → "pon., 16.11.2026" (data bez strefy, żeby nie przesunęła się o dzień). */
export const day = (iso: string) => dateFormat.format(new Date(`${iso}T00:00:00`))

/** Backend zapisuje czas w UTC (datetime2 bez strefy). */
export const dateTime = (isoUtc: string) => dateTimeFormat.format(new Date(`${isoUtc}Z`))

export const monthName = (month: string) => monthFormat.format(new Date(`${month}-01T00:00:00`))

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

export function currentMonth(): string {
  const now = new Date()
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}`
}
