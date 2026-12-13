import { api, type PayrollMonthLog } from '@/api/client'
import { Badge } from '@/components/ui/badge'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { useLoad } from '@/hooks/useLoad'
import { dateTime, eur, monthName } from '@/lib/format'

const actionLabels: Record<PayrollMonthLog['action'], string> = {
  calculated: 'Przeliczenie',
  closed: 'Zamknięcie',
  reopened: 'Ponowne otwarcie',
}

/** Miesiące rozliczeniowe i historia wybranego: kto, kiedy, ile osób, suma, powód otwarcia. */
export function HistoryTab({ month, refreshKey, onSelectMonth }: { month: string; refreshKey: number; onSelectMonth: (m: string) => void }) {
  const months = useLoad(`months:${refreshKey}`, () => api.payrollMonths())
  const log = useLoad(`log:${month}:${refreshKey}`, () => api.payrollLog(month))

  return (
    <div className="grid gap-6 lg:grid-cols-[22rem_1fr]">
      <Card>
        <CardHeader>
          <CardTitle>Miesiące</CardTitle>
          <CardDescription>Kliknij, aby wybrać miesiąc.</CardDescription>
        </CardHeader>
        <CardContent>
          <Table>
            <TableBody>
              {(months.data ?? []).map((m) => (
                <TableRow
                  key={m.month}
                  className={`cursor-pointer ${m.month === month ? 'bg-muted' : ''}`}
                  onClick={() => onSelectMonth(m.month)}
                >
                  <TableCell className="capitalize">{monthName(m.month)}</TableCell>
                  <TableCell>{m.closed ? <Badge variant="destructive">zamknięty</Badge> : <Badge variant="secondary">otwarty</Badge>}</TableCell>
                  <TableCell className="text-right tabular-nums">{eur(m.totalEur)}</TableCell>
                </TableRow>
              ))}
              {months.data?.length === 0 && (
                <TableRow>
                  <TableCell className="py-6 text-center text-muted-foreground">Żaden miesiąc nie był liczony.</TableCell>
                </TableRow>
              )}
            </TableBody>
          </Table>
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle className="capitalize">Historia: {monthName(month)}</CardTitle>
          <CardDescription>Różnica sumy przed i po korekcie zamkniętego miesiąca to kwota do dopłaty w następnej wypłacie.</CardDescription>
        </CardHeader>
        <CardContent>
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Kiedy</TableHead>
                <TableHead>Akcja</TableHead>
                <TableHead>Kto</TableHead>
                <TableHead>Szczegóły</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {(log.data ?? []).map((entry) => (
                <TableRow key={entry.id}>
                  <TableCell className="whitespace-nowrap">{dateTime(entry.actedAt)}</TableCell>
                  <TableCell>{actionLabels[entry.action]}</TableCell>
                  <TableCell>{entry.actedBy}</TableCell>
                  <TableCell className="whitespace-normal">{entry.detail}</TableCell>
                </TableRow>
              ))}
              {log.data?.length === 0 && (
                <TableRow>
                  <TableCell colSpan={4} className="py-6 text-center text-muted-foreground">
                    Brak wpisów.
                  </TableCell>
                </TableRow>
              )}
            </TableBody>
          </Table>
        </CardContent>
      </Card>
    </div>
  )
}
