import { useState } from 'react'
import { toast } from 'sonner'
import { CalculatorIcon, LockIcon, LockOpenIcon } from 'lucide-react'
import { api, type CarBonusMonth } from '@/api/client'
import { CarBadge } from '@/components/CarBadge'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Label } from '@/components/ui/label'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableFooter, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { Textarea } from '@/components/ui/textarea'
import { useLoad } from '@/hooks/useLoad'
import { dateTime, day, eur, monthName, showError } from '@/lib/format'

const MIN_REASON = 10

/** Wynik miesiąca: przeliczenie, zamknięcie, ponowne otwarcie z powodem, dni pracownika. */
export function MonthResultsTab({ month, refreshKey, onChanged }: { month: string; refreshKey: number; onChanged: () => void }) {
  const results = useLoad(`results:${month}:${refreshKey}`, () => api.monthResults(month))
  const status = useLoad(`status:${month}:${refreshKey}`, () =>
    api.payrollMonths().then((all) => all.find((m) => m.month === month) ?? null),
  )
  const [busy, setBusy] = useState(false)
  const [reopenOpen, setReopenOpen] = useState(false)
  const [reason, setReason] = useState('')
  const [selected, setSelected] = useState<CarBonusMonth | null>(null)

  const closed = status.data?.closed ?? false
  const rows = results.data ?? []

  async function run(action: () => Promise<unknown>, success: string) {
    setBusy(true)
    try {
      await action()
      toast.success(success)
      onChanged()
      return true
    } catch (error) {
      showError(error)
      return false
    } finally {
      setBusy(false)
    }
  }

  const total = (pick: (r: CarBonusMonth) => number) => rows.reduce((sum, r) => sum + pick(r), 0)

  return (
    <Card>
      <CardHeader className="flex flex-row flex-wrap items-start justify-between gap-4">
        <div className="space-y-1">
          <CardTitle className="flex items-center gap-2 capitalize">
            {monthName(month)}
            {status.data === null && <Badge variant="outline">nieliczony</Badge>}
            {status.data && (closed ? <Badge variant="destructive">zamknięty</Badge> : <Badge variant="secondary">otwarty</Badge>)}
          </CardTitle>
          <CardDescription>
            {closed && status.data?.closedAt
              ? `Zamknięty ${dateTime(status.data.closedAt)} przez ${status.data.closedBy}. Zmiany wymagają ponownego otwarcia.`
              : 'Przeliczenie zastępuje poprzedni wynik miesiąca (ten sam wynik przy tych samych danych).'}
          </CardDescription>
        </div>
        <div className="flex flex-wrap gap-2">
          <Button disabled={busy || closed} onClick={() => run(() => api.calculate(month), 'Miesiąc przeliczony')}>
            <CalculatorIcon /> Przelicz
          </Button>
          <Button
            variant="outline"
            disabled={busy || closed || !status.data}
            onClick={() => run(() => api.closeMonth(month), 'Miesiąc zamknięty')}
          >
            <LockIcon /> Zamknij miesiąc
          </Button>
          <Button variant="outline" disabled={busy || !closed} onClick={() => setReopenOpen(true)}>
            <LockOpenIcon /> Otwórz ponownie
          </Button>
        </div>
      </CardHeader>
      <CardContent>
        {results.loading && !results.data ? (
          <Skeleton className="h-40 w-full" />
        ) : rows.length === 0 ? (
          <p className="py-10 text-center text-sm text-muted-foreground">Brak wyniku - przelicz miesiąc.</p>
        ) : (
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Pracownik</TableHead>
                <TableHead className="text-right">Dni</TableHead>
                <TableHead className="text-right">Prywatne</TableHead>
                <TableHead className="text-right">Służbowe</TableHead>
                <TableHead className="text-right">Bez auta</TableHead>
                <TableHead className="text-right">Bonus</TableHead>
                <TableHead className="text-right">Potrącenie</TableHead>
                <TableHead className="text-right">Razem</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {rows.map((r) => (
                <TableRow key={r.employeeId} className="cursor-pointer" onClick={() => setSelected(r)} title="Pokaż dni">
                  <TableCell className="font-medium">{r.fullName}</TableCell>
                  <TableCell className="text-right tabular-nums">{r.projectDays}</TableCell>
                  <TableCell className="text-right tabular-nums">{r.ownCarDays}</TableCell>
                  <TableCell className="text-right tabular-nums">{r.companyCarDays}</TableCell>
                  <TableCell className="text-right tabular-nums">{r.noCarDays}</TableCell>
                  <TableCell className="text-right tabular-nums">{eur(r.bonusEur)}</TableCell>
                  <TableCell className="text-right tabular-nums">{eur(r.deductionEur)}</TableCell>
                  <TableCell className={`text-right font-semibold tabular-nums ${r.totalEur < 0 ? 'text-destructive' : ''}`}>
                    {eur(r.totalEur)}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
            <TableFooter>
              <TableRow>
                <TableCell>Razem ({rows.length})</TableCell>
                <TableCell className="text-right tabular-nums">{total((r) => r.projectDays)}</TableCell>
                <TableCell className="text-right tabular-nums">{total((r) => r.ownCarDays)}</TableCell>
                <TableCell className="text-right tabular-nums">{total((r) => r.companyCarDays)}</TableCell>
                <TableCell className="text-right tabular-nums">{total((r) => r.noCarDays)}</TableCell>
                <TableCell className="text-right tabular-nums">{eur(total((r) => r.bonusEur))}</TableCell>
                <TableCell className="text-right tabular-nums">{eur(total((r) => r.deductionEur))}</TableCell>
                <TableCell className="text-right font-semibold tabular-nums">{eur(total((r) => r.totalEur))}</TableCell>
              </TableRow>
            </TableFooter>
          </Table>
        )}
        {rows.length > 0 && (
          <p className="mt-3 text-xs text-muted-foreground">
            Policzone {dateTime(rows[0].calculatedAt)} przez {rows[0].calculatedBy}. Kliknij wiersz, aby zobaczyć dni.
          </p>
        )}
      </CardContent>

      <Dialog open={reopenOpen} onOpenChange={setReopenOpen}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Ponowne otwarcie miesiąca</DialogTitle>
            <DialogDescription>Korekta po wypłacie musi mieć wyjaśnienie - trafi do historii miesiąca.</DialogDescription>
          </DialogHeader>
          <div className="space-y-2">
            <Label htmlFor="reason">Powód (co najmniej {MIN_REASON} znaków)</Label>
            <Textarea
              id="reason"
              value={reason}
              onChange={(e) => setReason(e.target.value)}
              placeholder="np. Korekta: auto służbowe wydane 23.11, nie 16.11"
            />
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setReopenOpen(false)}>
              Anuluj
            </Button>
            <Button
              disabled={busy || reason.trim().length < MIN_REASON}
              onClick={async () => {
                if (await run(() => api.reopenMonth(month, reason), 'Miesiąc otwarty')) {
                  setReopenOpen(false)
                  setReason('')
                }
              }}
            >
              Otwórz
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      <DaysDialog month={month} employee={selected} onClose={() => setSelected(null)} />
    </Card>
  )
}

/** Zapisane dni pracownika - odpowiedź na "czemu tyle" bez przeliczania. */
function DaysDialog({ month, employee, onClose }: { month: string; employee: CarBonusMonth | null; onClose: () => void }) {
  const days = useLoad(`days:${month}:${employee?.employeeId ?? ''}`, () =>
    employee ? api.days(month, employee.employeeId) : Promise.resolve([]),
  )
  return (
    <Dialog open={employee !== null} onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="max-h-[85vh] overflow-y-auto sm:max-w-xl">
        <DialogHeader>
          <DialogTitle>{employee?.fullName} - dni</DialogTitle>
          <DialogDescription>
            {employee && `${employee.projectDays} dni, razem ${eur(employee.totalEur)}`}
          </DialogDescription>
        </DialogHeader>
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Dzień</TableHead>
              <TableHead>Auto</TableHead>
              <TableHead className="text-right">Kwota</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {(days.data ?? []).map((d) => (
              <TableRow key={d.date}>
                <TableCell>
                  {day(d.date)}
                  {d.holidayName && <span className="ml-2 text-xs text-muted-foreground">{d.holidayName}</span>}
                </TableCell>
                <TableCell>
                  <CarBadge code={d.carCode} />
                </TableCell>
                <TableCell className="text-right tabular-nums">{eur(d.amountEur)}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </DialogContent>
    </Dialog>
  )
}
