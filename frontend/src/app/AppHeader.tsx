import type { ReactNode } from 'react'
import { useAppData } from '@/app/app-data'
import { MonthPicker } from '@/components/MonthPicker'
import { monthName } from '@/lib/format'

/** Zdjęcie w tle pasa (public/stock/header.jpg); bez pliku zostaje sam gradient. */
const photo = '/stock/header.jpg'

/**
 * Ciemny pas nagłówka: zdjęcie drogi przyciemnione gradientem, nazwa i zasada wyliczenia,
 * wybór miesiąca, a na dole zakładki ([tabs]).
 */
export function AppHeader({ month, onMonthChange, tabs }: { month: string; onMonthChange: (month: string) => void; tabs: ReactNode }) {
  const { payrollMonths } = useAppData()
  return (
    <header
      className="relative isolate overflow-hidden bg-ink bg-cover bg-center text-ink-foreground"
      style={{
        backgroundImage: `linear-gradient(100deg, var(--ink) 0%, color-mix(in oklch, var(--ink) 88%, transparent) 45%, color-mix(in oklch, var(--ink) 45%, transparent) 100%), url(${photo})`,
      }}
    >
      <div className="mx-auto max-w-6xl px-6">
        <div className="flex flex-wrap items-end justify-between gap-6 pt-8 pb-7">
          <div className="max-w-xl">
            <p className="flex items-center gap-2 font-mono text-[0.6875rem] tracking-[0.18em] text-signal uppercase">
              <span className="inline-block h-0.5 w-6 bg-signal" aria-hidden />
              Rozliczenie · {monthName(month)}
            </p>
            <h1 className="mt-3 font-heading text-4xl leading-[1.05] font-semibold tracking-tight sm:text-5xl">Bonus za auto</h1>
            <p className="mt-3 text-sm text-ink-foreground/70">
              Za każdy dzień roboczy na projekcie: <span className="text-ink-foreground">+ za prywatne auto</span>,{' '}
              <span className="text-ink-foreground">− za służbowe</span>.
            </p>
          </div>
          <div className="text-foreground">
            <MonthPicker value={month} onChange={onMonthChange} months={payrollMonths} />
          </div>
        </div>
        <div className="border-t border-ink-foreground/15">{tabs}</div>
      </div>
    </header>
  )
}
