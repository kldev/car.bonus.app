import { useState } from 'react'
import { TriangleAlertIcon } from 'lucide-react'
import { api, type Employee } from '@/api/client'
import { CarBadge } from '@/components/CarBadge'
import { EmployeeSelect } from '@/components/EmployeeSelect'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Label } from '@/components/ui/label'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { useLoad } from '@/hooks/useLoad'
import { day, eur } from '@/lib/format'

/** Podgląd dzień po dniu bez zapisu - widać też brak stawki, zanim liczenie go odrzuci. */
export function PreviewTab({ month, employees, refreshKey }: { month: string; employees: Employee[]; refreshKey: number }) {
  const [employeeId, setEmployeeId] = useState<number | null>(employees[0]?.id ?? null)
  const [workingDaysOnly, setWorkingDaysOnly] = useState(true)
  const preview = useLoad(`preview:${month}:${employeeId ?? 'all'}:${workingDaysOnly}:${refreshKey}`, () =>
    api.preview(month, employeeId, workingDaysOnly),
  )

  const days = preview.data ?? []
  const names = new Map(employees.map((e) => [e.id, e.fullName]))
  const missing = days.filter((d) => d.amountEur === null)
  const sum = days.reduce((acc, d) => acc + (d.amountEur ?? 0), 0)

  return (
    <Card>
      <CardHeader>
        <CardTitle>Podgląd dzień po dniu</CardTitle>
        <CardDescription>Nic nie zapisuje. Kroki: dni na projekcie → stan auta tego dnia → stawka tego dnia.</CardDescription>
      </CardHeader>
      <CardContent className="space-y-4">
        <div className="flex flex-wrap items-end gap-6">
          <div className="space-y-2">
            <Label htmlFor="preview-employee">Pracownik</Label>
            <EmployeeSelect id="preview-employee" employees={employees} value={employeeId} onChange={setEmployeeId} allowAll />
          </div>
          <label className="flex items-center gap-2 pb-2 text-sm">
            <input type="checkbox" checked={workingDaysOnly} onChange={(e) => setWorkingDaysOnly(e.target.checked)} />
            Tylko dni robocze
          </label>
        </div>

        {missing.length > 0 && (
          <Alert variant="destructive">
            <TriangleAlertIcon />
            <AlertTitle>Brak stawki w {missing.length} dniach</AlertTitle>
            <AlertDescription>Przeliczenie tego miesiąca skończy się błędem - uzupełnij stawki.</AlertDescription>
          </Alert>
        )}

        {preview.loading && !preview.data ? (
          <Skeleton className="h-40 w-full" />
        ) : days.length === 0 ? (
          <p className="py-10 text-center text-sm text-muted-foreground">Brak dni na projekcie w tym miesiącu.</p>
        ) : (
          <>
            <p className="text-sm text-muted-foreground">
              {days.length} dni, razem <span className="font-semibold text-foreground">{eur(sum)}</span>
            </p>
            <Table>
              <TableHeader>
                <TableRow>
                  {employeeId === null && <TableHead>Pracownik</TableHead>}
                  <TableHead>Dzień</TableHead>
                  <TableHead>Auto</TableHead>
                  <TableHead className="text-right">Kwota</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {days.map((d) => (
                  <TableRow key={`${d.employeeId}-${d.date}`}>
                    {employeeId === null && <TableCell>{names.get(d.employeeId) ?? d.employeeId}</TableCell>}
                    <TableCell>{day(d.date)}</TableCell>
                    <TableCell>
                      <CarBadge code={d.carCode} />
                    </TableCell>
                    <TableCell className="text-right tabular-nums">
                      {d.amountEur === null ? <span className="text-destructive">brak stawki</span> : eur(d.amountEur)}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </>
        )}
      </CardContent>
    </Card>
  )
}
