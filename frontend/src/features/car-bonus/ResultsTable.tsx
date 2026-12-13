import type { CarBonusMonth } from '@/api/client'
import { NumCell, NumHead, SelectableRow } from '@/components/common/table-parts'
import { Table, TableBody, TableCell, TableFooter, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { cn } from 'cn'
import { eur } from '@/lib/format'

/** Kolumny wyniku: liczby dni i kwoty; ta sama lista dla wierszy i sumy w stopce. */
const columns: { label: string; value: (r: CarBonusMonth) => number; money?: 'bonus' | 'deduction' }[] = [
  { label: 'Dni', value: (r) => r.projectDays },
  { label: 'Prywatne', value: (r) => r.ownCarDays },
  { label: 'Służbowe', value: (r) => r.companyCarDays },
  { label: 'Bez auta', value: (r) => r.noCarDays },
  { label: 'Bonus', value: (r) => r.bonusEur, money: 'bonus' },
  { label: 'Potrącenie', value: (r) => r.deductionEur, money: 'deduction' },
]

const show = (value: number, money?: 'bonus' | 'deduction') => (money ? eur(value) : value)

/** Kolor kwoty: bonus zielony, potrącenie czerwonawe, zero przygaszone. */
const tone = (value: number, money?: 'bonus' | 'deduction') =>
  value === 0 ? 'text-muted-foreground' : money === 'bonus' ? 'text-bonus' : money === 'deduction' ? 'text-deduction' : undefined

/** Suma "razem": dodatnia jak bonus, ujemna jak potrącenie. */
const totalTone = (value: number) => (value > 0 ? 'text-bonus' : value < 0 ? 'text-deduction' : 'text-muted-foreground')

/** Wynik pracowników z sumą w stopce; kliknięcie wiersza (albo Enter) pokazuje dni. */
export function ResultsTable({ rows, onSelect }: { rows: CarBonusMonth[]; onSelect: (row: CarBonusMonth) => void }) {
  const sum = (value: (r: CarBonusMonth) => number) => rows.reduce((acc, r) => acc + value(r), 0)
  const total = sum((r) => r.totalEur)

  return (
    <Table>
      <TableHeader>
        <TableRow>
          <TableHead>Pracownik</TableHead>
          {columns.map((c) => (
            <NumHead key={c.label}>{c.label}</NumHead>
          ))}
          <NumHead>Razem</NumHead>
        </TableRow>
      </TableHeader>
      <TableBody>
        {rows.map((r) => (
          <SelectableRow key={r.employeeId} onSelect={() => onSelect(r)} label={`${r.fullName}: pokaż dni`}>
            <TableCell className="font-medium">{r.fullName}</TableCell>
            {columns.map((c) => (
              <NumCell key={c.label} className={tone(c.value(r), c.money)}>
                {show(c.value(r), c.money)}
              </NumCell>
            ))}
            <NumCell className={cn('font-semibold', totalTone(r.totalEur))}>{eur(r.totalEur)}</NumCell>
          </SelectableRow>
        ))}
      </TableBody>
      <TableFooter>
        <TableRow>
          <TableCell>Razem ({rows.length})</TableCell>
          {columns.map((c) => (
            <NumCell key={c.label} className={tone(sum(c.value), c.money)}>
              {show(sum(c.value), c.money)}
            </NumCell>
          ))}
          <NumCell className={cn('font-semibold', totalTone(total))}>{eur(total)}</NumCell>
        </TableRow>
      </TableFooter>
    </Table>
  )
}
