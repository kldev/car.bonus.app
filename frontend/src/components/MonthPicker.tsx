import { useState } from 'react'
import { format } from 'date-fns'
import { pl } from 'date-fns/locale'
import { CalendarDaysIcon, ChevronDownIcon, ChevronLeftIcon, ChevronRightIcon, LockIcon } from 'lucide-react'
import { cn } from 'cn'
import type { PayrollMonth } from '@/api/client'
import { Button } from '@/components/ui/button'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { currentMonth, eur, monthName, shiftMonth, toMonth } from '@/lib/format'

const monthKey = (year: number, index: number) => toMonth(new Date(year, index, 1))
/** krótka nazwa bez kropki: "lis", "gru" */
const shortMonth = (year: number, index: number) => format(new Date(year, index, 1), 'LLL', { locale: pl }).replace('.', '')

type Status = 'closed' | 'calculated' | 'none'
const statusOf = (m: PayrollMonth | undefined): Status => (!m ? 'none' : m.closed ? 'closed' : 'calculated')
const statusLabel: Record<Status, string> = { closed: 'zamknięty', calculated: 'przeliczony, otwarty', none: 'nieliczony' }

function StatusMark({ status, className }: { status: Status; className?: string }) {
  if (status === 'closed') return <LockIcon aria-hidden className={cn('size-3 text-muted-foreground', className)} />
  if (status === 'calculated') return <span aria-hidden className={cn('size-1.5 rounded-full bg-emerald-500', className)} />
  return null
}

/**
 * Wybór miesiąca rozliczeniowego: strzałki poprzedni/następny, a po kliknięciu siatka 12 miesięcy roku.
 * Przy miesiącu widać jego stan z hr.payroll_month: kropka = przeliczony i otwarty, kłódka = zamknięty.
 */
export function MonthPicker({
  value,
  onChange,
  months = [],
}: {
  value: string
  onChange: (month: string) => void
  months?: PayrollMonth[]
}) {
  const [open, setOpen] = useState(false)
  const [year, setYear] = useState(() => Number(value.slice(0, 4)))
  const byMonth = new Map(months.map((m) => [m.month, m]))
  const today = currentMonth()
  const selected = byMonth.get(value)

  const pick = (month: string) => {
    onChange(month)
    setOpen(false)
  }

  return (
    <div className="flex items-center gap-1">
      <Button variant="ghost" size="icon" aria-label="Poprzedni miesiąc" onClick={() => onChange(shiftMonth(value, -1))}>
        <ChevronLeftIcon />
      </Button>

      <Popover
        open={open}
        onOpenChange={(next) => {
          if (next) setYear(Number(value.slice(0, 4))) // otwiera się zawsze na roku wybranego miesiąca
          setOpen(next)
        }}
      >
        <PopoverTrigger
          render={
            <Button variant="outline" className="h-9 min-w-52 justify-between gap-2 px-3" aria-label={`Miesiąc: ${monthName(value)}`} />
          }
        >
          <span className="flex items-center gap-2">
            <CalendarDaysIcon className="text-muted-foreground" />
            <span className="font-medium capitalize">{monthName(value)}</span>
          </span>
          <span className="flex items-center gap-1.5">
            <StatusMark status={statusOf(selected)} />
            <ChevronDownIcon className="text-muted-foreground" />
          </span>
        </PopoverTrigger>

        <PopoverContent align="end" className="w-80 gap-3 p-3">
          <div className="flex items-center justify-between">
            <Button variant="ghost" size="icon-sm" aria-label="Poprzedni rok" onClick={() => setYear((y) => y - 1)}>
              <ChevronLeftIcon />
            </Button>
            <span className="font-heading text-sm font-semibold tabular-nums">{year}</span>
            <Button variant="ghost" size="icon-sm" aria-label="Następny rok" onClick={() => setYear((y) => y + 1)}>
              <ChevronRightIcon />
            </Button>
          </div>

          <div className="grid grid-cols-3 gap-1.5" role="group" aria-label={`Miesiące ${year}`}>
            {Array.from({ length: 12 }, (_, index) => {
              const key = monthKey(year, index)
              const info = byMonth.get(key)
              const status = statusOf(info)
              const isSelected = key === value
              return (
                <button
                  key={key}
                  type="button"
                  onClick={() => pick(key)}
                  aria-pressed={isSelected}
                  aria-label={`${monthName(key)}, ${statusLabel[status]}`}
                  title={info ? `${statusLabel[status]} · ${info.employeeCount} os. · ${eur(info.totalEur)}` : statusLabel[status]}
                  className={cn(
                    'relative flex h-12 flex-col items-center justify-center gap-0.5 rounded-md text-sm capitalize transition-colors outline-none',
                    'focus-visible:ring-3 focus-visible:ring-ring/50',
                    isSelected ? 'bg-primary text-primary-foreground' : 'hover:bg-muted',
                    !isSelected && key === today && 'ring-1 ring-primary/40',
                  )}
                >
                  <span className="font-medium">{shortMonth(year, index)}</span>
                  <span className="flex h-3 items-center">
                    <StatusMark status={status} className={isSelected ? 'text-primary-foreground/80' : undefined} />
                  </span>
                </button>
              )
            })}
          </div>

          <div className="flex items-center justify-between border-t pt-2.5 text-xs text-muted-foreground">
            <span className="flex items-center gap-3">
              <span className="flex items-center gap-1">
                <StatusMark status="calculated" /> przeliczony
              </span>
              <span className="flex items-center gap-1">
                <StatusMark status="closed" /> zamknięty
              </span>
            </span>
            <Button variant="ghost" size="xs" onClick={() => pick(today)}>
              Bieżący miesiąc
            </Button>
          </div>
        </PopoverContent>
      </Popover>

      <Button variant="ghost" size="icon" aria-label="Następny miesiąc" onClick={() => onChange(shiftMonth(value, 1))}>
        <ChevronRightIcon />
      </Button>
    </div>
  )
}
