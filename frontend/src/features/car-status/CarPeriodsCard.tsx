import { api } from '@/api/client'
import { useAppData } from '@/app/app-data'
import { CarBadge } from '@/components/CarBadge'
import { EmployeeSelect } from '@/components/EmployeeSelect'
import { Loadable } from '@/components/common/Loadable'
import { RowActions } from '@/components/common/RowActions'
import { EmptyRow } from '@/components/common/table-parts'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { useAction } from '@/hooks/useAction'
import { useLoad } from '@/hooks/useLoad'
import { day } from '@/lib/format'

/** Okresy stanu auta wybranego pracownika (z widoku) i usuwanie błędnego wpisu. */
export function CarPeriodsCard({ employeeId, onEmployeeChange }: { employeeId: number | null; onEmployeeChange: (id: number | null) => void }) {
  const { employees } = useAppData()
  const periods = useLoad(`car-periods:${employeeId ?? ''}`, () => (employeeId ? api.carStatus(employeeId) : Promise.resolve([])))
  const { busy, run } = useAction()

  return (
    <Card>
      <CardHeader>
        <CardTitle>Okresy stanu auta</CardTitle>
        <CardDescription>Koniec okresu = dzień przed następną zmianą; przed pierwszą zmianą pracownik jest bez auta.</CardDescription>
      </CardHeader>
      <CardContent className="space-y-4">
        <EmployeeSelect employees={employees} value={employeeId} onChange={onEmployeeChange} />
        <Loadable load={periods}>
          {(rows) => (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Od</TableHead>
                  <TableHead>Do</TableHead>
                  <TableHead>Auto</TableHead>
                  <TableHead>Nr rejestracyjny</TableHead>
                  <TableHead />
                </TableRow>
              </TableHeader>
              <TableBody>
                {rows.map((p) => (
                  <TableRow key={p.validFrom}>
                    <TableCell>{day(p.validFrom)}</TableCell>
                    <TableCell>{p.validTo ? day(p.validTo) : <span className="text-muted-foreground">bez końca</span>}</TableCell>
                    <TableCell>
                      <CarBadge code={p.carCode} />
                    </TableCell>
                    <TableCell className="font-mono text-xs">{p.plateNo ?? '-'}</TableCell>
                    <RowActions
                      subject={`zmiana od ${day(p.validFrom)}`}
                      disabled={busy}
                      onDelete={() => employeeId && void run(() => api.deleteCarStatus(employeeId, p.validFrom), 'Usunięto wpis')}
                    />
                  </TableRow>
                ))}
                {rows.length === 0 && <EmptyRow colSpan={5}>Brak wpisów - pracownik bez auta.</EmptyRow>}
              </TableBody>
            </Table>
          )}
        </Loadable>
      </CardContent>
    </Card>
  )
}
