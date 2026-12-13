import type { CarBonusMonth } from '@/api/client'
import { NumCell, NumHead, SelectableRow } from '@/components/common/table-parts'
import { Table, TableBody, TableCell, TableFooter, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { cn } from 'cn'
import { eur } from '@/lib/format'

/** Kolumny wyniku: liczby dni i kwoty; ta sama lista dla wierszy i sumy w stopce. */
const columns: { label: string; value: (r: CarBonusMonth) => number; money?: boolean }[] = [
  { label: 'Dni', value: (r) => r.projectDays },
  { label: 'Prywatne', value: (r) => r.ownCarDays },
  { label: 'Służbowe', value: (r) => r.companyCarDays },
  { label: 'Bez auta', value: (r) => r.noCarDays },
  { label: 'Bonus', value: (r) => r.bonusEur, money: true },
  { label: 'Potrącenie', value: (r) => r.deductionEur, money: true },
]

const show = (value: number, money?: boolean) => (money ? eur(value) : value)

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
              <NumCell key={c.label}>{show(c.value(r), c.money)}</NumCell>
            ))}
            <NumCell className={cn('font-semibold', r.totalEur < 0 && 'text-destructive')}>{eur(r.totalEur)}</NumCell>
          </SelectableRow>
        ))}
      </TableBody>
      <TableFooter>
        <TableRow>
          <TableCell>Razem ({rows.length})</TableCell>
          {columns.map((c) => (
            <NumCell key={c.label}>{show(sum(c.value), c.money)}</NumCell>
          ))}
          <NumCell className={cn('font-semibold', total < 0 && 'text-destructive')}>{eur(total)}</NumCell>
        </TableRow>
      </TableFooter>
    </Table>
  )
}
