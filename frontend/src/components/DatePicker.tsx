import { useRef, useState, type KeyboardEvent } from 'react'
import {
  addDays,
  addMonths,
  eachDayOfInterval,
  endOfMonth,
  endOfWeek,
  format,
  isSameDay,
  isSameMonth,
  isToday,
  parseISO,
  startOfMonth,
  startOfWeek,
} from 'date-fns'
import { pl } from 'date-fns/locale'
import { CalendarIcon, ChevronDownIcon, ChevronLeftIcon, ChevronRightIcon } from 'lucide-react'
import { cn } from 'cn'
import { Button } from '@/components/ui/button'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { day, toIsoDate } from '@/lib/format'

const week = { weekStartsOn: 1 } as const // tydzień od poniedziałku
const weekdays = ['pn', 'wt', 'śr', 'cz', 'pt', 'so', 'nd']

/** Tygodnie widoku miesiąca: pełne tygodnie od poniedziałku, 4-6 wierszy po 7 dni. */
function monthWeeks(month: Date): Date[][] {
  const days = eachDayOfInterval({ start: startOfWeek(startOfMonth(month), week), end: endOfWeek(endOfMonth(month), week) })
  return Array.from({ length: days.length / 7 }, (_, row) => days.slice(row * 7, row * 7 + 7))
}

/**
 * Wybór dnia: przycisk z datą i kalendarz miesiąca w Popoverze (shadcn + date-fns, bez biblioteki kalendarza).
 * Wartość to tekst "2026-11-16" jak w API ('' = brak). [isDisabled] blokuje dni, [disabledHint] mówi dlaczego.
 * Klawiatura: strzałki (dzień/tydzień), PageUp/PageDown (miesiąc), Home/End (tydzień), Enter/spacja - wybór.
 */
export function DatePicker({
  id,
  value,
  onChange,
  isDisabled,
  disabledHint,
  placeholder = 'Wybierz dzień',
  clearLabel,
}: {
  id?: string
  value: string
  onChange: (iso: string) => void
  isDisabled?: (date: Date) => boolean
  disabledHint?: string
  placeholder?: string
  /** Pole opcjonalne: przycisk w stopce czyści wartość (np. "Bez końca"). */
  clearLabel?: string
}) {
  const selected = value ? parseISO(value) : undefined
  const [open, setOpen] = useState(false)
  const [today] = useState(() => new Date()) // stały w czasie życia komponentu (render bez new Date())
  // dzień z fokusem: wyznacza też pokazywany miesiąc
  const [focused, setFocused] = useState<Date>(() => selected ?? today)
  const grid = useRef<HTMLDivElement>(null)
  const blocked = (date: Date) => isDisabled?.(date) ?? false

  const moveFocus = (date: Date) => {
    setFocused(date)
    // po renderze nowego miesiąca fokus na przycisk dnia
    requestAnimationFrame(() => grid.current?.querySelector<HTMLButtonElement>(`[data-day="${toIsoDate(date)}"]`)?.focus())
  }

  const pick = (date: Date) => {
    if (blocked(date)) return
    onChange(toIsoDate(date))
    setOpen(false)
  }

  const onKeyDown = (event: KeyboardEvent) => {
    const step: Record<string, () => Date> = {
      ArrowLeft: () => addDays(focused, -1),
      ArrowRight: () => addDays(focused, 1),
      ArrowUp: () => addDays(focused, -7),
      ArrowDown: () => addDays(focused, 7),
      PageUp: () => addMonths(focused, -1),
      PageDown: () => addMonths(focused, 1),
      Home: () => startOfWeek(focused, week),
      End: () => endOfWeek(focused, week),
    }
    const next = step[event.key]
    if (!next) return
    event.preventDefault()
    moveFocus(next())
  }

  return (
    <Popover
      open={open}
      onOpenChange={(next) => {
        if (next) setFocused(selected ?? today) // otwiera się na wybranym dniu albo na dziś
        setOpen(next)
      }}
    >
      <PopoverTrigger
        render={
          <Button
            id={id}
            variant="outline"
            className={cn('h-9 w-full justify-between px-3 font-normal', !selected && 'text-muted-foreground')}
          />
        }
      >
        <span className="flex items-center gap-2">
          <CalendarIcon className="text-muted-foreground" />
          {value ? day(value) : placeholder}
        </span>
        <ChevronDownIcon className="text-muted-foreground" />
      </PopoverTrigger>

      <PopoverContent
        align="start"
        className="w-auto gap-2 p-3"
        initialFocus={() => grid.current?.querySelector<HTMLButtonElement>('[tabindex="0"]') ?? true}
      >
        <div className="flex items-center justify-between">
          <Button variant="ghost" size="icon-sm" aria-label="Poprzedni miesiąc" onClick={() => setFocused((d) => addMonths(d, -1))}>
            <ChevronLeftIcon />
          </Button>
          <span className="font-heading text-sm font-semibold capitalize" aria-live="polite">
            {format(focused, 'LLLL yyyy', { locale: pl })}
          </span>
          <Button variant="ghost" size="icon-sm" aria-label="Następny miesiąc" onClick={() => setFocused((d) => addMonths(d, 1))}>
            <ChevronRightIcon />
          </Button>
        </div>

        <div ref={grid} role="grid" aria-label={format(focused, 'LLLL yyyy', { locale: pl })} onKeyDown={onKeyDown}>
          <div role="row" className="grid grid-cols-7">
            {weekdays.map((name, index) => (
              <span
                key={name}
                role="columnheader"
                className={cn('flex h-8 items-center justify-center text-xs font-medium text-muted-foreground', index >= 5 && 'text-muted-foreground/60')}
              >
                {name}
              </span>
            ))}
          </div>
          {monthWeeks(focused).map((days) => (
          <div key={toIsoDate(days[0])} role="row" className="grid grid-cols-7 gap-0.5">
            {days.map((date) => {
              const iso = toIsoDate(date)
              const outside = !isSameMonth(date, focused)
              const isSelected = selected !== undefined && isSameDay(date, selected)
              const disabled = blocked(date)
              const weekend = date.getDay() === 0 || date.getDay() === 6
              return (
                <button
                  key={iso}
                  type="button"
                  role="gridcell"
                  data-day={iso}
                  tabIndex={isSameDay(date, focused) ? 0 : -1}
                  aria-selected={isSelected}
                  aria-disabled={disabled}
                  aria-label={`${day(iso)}${disabled && disabledHint ? ` - ${disabledHint}` : ''}`}
                  onClick={() => pick(date)}
                  onFocus={() => setFocused(date)}
                  className={cn(
                    'relative flex size-9 items-center justify-center rounded-md text-sm tabular-nums transition-colors outline-none',
                    'focus-visible:ring-3 focus-visible:ring-ring/50',
                    weekend && 'text-muted-foreground',
                    outside && 'text-muted-foreground/50',
                    !isSelected && !disabled && 'hover:bg-muted',
                    isToday(date) && !isSelected && 'font-semibold text-primary after:absolute after:bottom-1 after:size-1 after:rounded-full after:bg-primary',
                    isSelected && 'bg-primary font-semibold text-primary-foreground',
                    disabled && 'cursor-not-allowed text-muted-foreground/40 line-through decoration-muted-foreground/40',
                  )}
                >
                  {format(date, 'd')}
                </button>
              )
            })}
          </div>
          ))}
        </div>

        <div className="flex items-center justify-between gap-3 border-t pt-2 text-xs text-muted-foreground">
          <span className="max-w-48">{disabledHint}</span>
          <span className="flex items-center gap-1">
            {clearLabel && (
              <Button
                variant="ghost"
                size="xs"
                onClick={() => {
                  onChange('')
                  setOpen(false)
                }}
              >
                {clearLabel}
              </Button>
            )}
            <Button variant="ghost" size="xs" disabled={blocked(today)} onClick={() => pick(today)}>
              Dziś
            </Button>
          </span>
        </div>
      </PopoverContent>
    </Popover>
  )
}
