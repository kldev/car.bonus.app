import type { KeyboardEvent, ReactNode } from 'react'
import { cn } from 'cn'
import { TableCell, TableHead, TableRow } from '@/components/ui/table'

/** Nagłówek kolumny liczbowej: do prawej. */
export function NumHead({ className, children, title }: { className?: string; children?: ReactNode; title?: string }) {
  return (
    <TableHead className={cn('text-right', className)} title={title}>
      {children}
    </TableHead>
  )
}

/** Komórka liczbowa: do prawej, cyfry równej szerokości (kolumny kwot się wyrównują). */
export function NumCell({ className, children }: { className?: string; children: ReactNode }) {
  return <TableCell className={cn('text-right font-mono text-[0.8125rem] tabular-nums', className)}>{children}</TableCell>
}

/** Wiersz "brak danych" na całą szerokość tabeli. */
export function EmptyRow({ colSpan, children }: { colSpan: number; children: ReactNode }) {
  return (
    <TableRow>
      <TableCell colSpan={colSpan} className="py-6 text-center whitespace-normal text-muted-foreground">
        {children}
      </TableCell>
    </TableRow>
  )
}

/**
 * Wiersz do kliknięcia (wybór, szczegóły): działa też z klawiatury - Tab do wiersza, Enter albo spacja.
 * [selected] podświetla wiersz (data-state jak w shadcn).
 */
export function SelectableRow({
  selected = false,
  onSelect,
  label,
  className,
  children,
}: {
  selected?: boolean
  onSelect: () => void
  label?: string
  className?: string
  children: ReactNode
}) {
  function onKeyDown(event: KeyboardEvent) {
    if (event.target !== event.currentTarget) return // przyciski w wierszu obsługują klawisze same
    if (event.key === 'Enter' || event.key === ' ') {
      event.preventDefault()
      onSelect()
    }
  }

  return (
    <TableRow
      tabIndex={0}
      aria-selected={selected}
      aria-label={label}
      data-state={selected ? 'selected' : undefined}
      onClick={onSelect}
      onKeyDown={onKeyDown}
      className={cn('cursor-pointer outline-none focus-visible:bg-accent focus-visible:shadow-[inset_0_0_0_2px_var(--ring)]', className)}
    >
      {children}
    </TableRow>
  )
}
