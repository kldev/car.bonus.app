import { useRef, useState } from 'react'
import { parseISO } from 'date-fns'
import { CalendarIcon, ChevronDownIcon } from 'lucide-react'
import { cn } from 'cn'
import { CalendarGrid } from '@/components/CalendarGrid'
import { Button } from '@/components/ui/button'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { day, toIsoDate } from '@/lib/format'

/**
 * Wybór dnia: przycisk z datą i kalendarz miesiąca w Popoverze (shadcn + date-fns, bez biblioteki kalendarza).
 * Wartość to tekst "2026-11-16" jak w API ('' = brak). [isDisabled] blokuje dni, [disabledHint] mówi dlaczego,
 * [clearLabel] dodaje przycisk czyszczenia (pole opcjonalne, np. "Bez końca").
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
  clearLabel?: string
}) {
  const selected = value ? parseISO(value) : undefined
  const [open, setOpen] = useState(false)
  const [today] = useState(() => new Date()) // stały w czasie życia komponentu (render bez new Date())
  const [focused, setFocused] = useState<Date>(() => selected ?? today)
  const grid = useRef<HTMLDivElement>(null)
  const blocked = (date: Date) => isDisabled?.(date) ?? false

  const choose = (iso: string) => {
    onChange(iso)
    setOpen(false)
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
        render={<Button id={id} variant="outline" className={cn('h-9 w-full justify-between px-3 font-normal', !selected && 'text-muted-foreground')} />}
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
        <CalendarGrid
          focused={focused}
          onFocusChange={setFocused}
          selected={selected}
          onPick={(date) => choose(toIsoDate(date))}
          isDisabled={blocked}
          disabledHint={disabledHint}
          gridRef={grid}
        />
        <div className="flex items-center justify-between gap-3 border-t pt-2 text-xs text-muted-foreground">
          <span className="max-w-48">{disabledHint}</span>
          <span className="flex items-center gap-1">
            {clearLabel && (
              <Button variant="ghost" size="xs" onClick={() => choose('')}>
                {clearLabel}
              </Button>
            )}
            <Button variant="ghost" size="xs" disabled={blocked(today)} onClick={() => choose(toIsoDate(today))}>
              Dziś
            </Button>
          </span>
        </div>
      </PopoverContent>
    </Popover>
  )
}
