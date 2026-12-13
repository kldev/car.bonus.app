import { CarIcon } from 'lucide-react'
import { useAppData } from '@/app/app-data'
import { MonthPicker } from '@/components/MonthPicker'

/** Nazwa aplikacji i wybór miesiąca (ze stanem miesięcy: przeliczony / zamknięty). */
export function AppHeader({ month, onMonthChange }: { month: string; onMonthChange: (month: string) => void }) {
  const { payrollMonths } = useAppData()
  return (
    <header className="border-b bg-background">
      <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-4 px-6 py-4">
        <div className="flex items-center gap-3">
          <div className="flex size-9 items-center justify-center rounded-lg bg-primary text-primary-foreground">
            <CarIcon className="size-5" />
          </div>
          <div>
            <h1 className="font-heading text-lg leading-tight font-semibold">Bonus za auto</h1>
            <p className="text-xs text-muted-foreground">+ za prywatne auto, − za służbowe, za każdy dzień na projekcie</p>
          </div>
        </div>
        <MonthPicker value={month} onChange={onMonthChange} months={payrollMonths} />
      </div>
    </header>
  )
}
