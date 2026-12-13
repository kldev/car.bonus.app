import { useState } from 'react'
import { api, type Assignment } from '@/api/client'
import { RowActions } from '@/components/common/RowActions'
import { EmptyRow } from '@/components/common/table-parts'
import { Badge } from '@/components/ui/badge'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { useAction } from '@/hooks/useAction'
import { day, toIsoDate } from '@/lib/format'
import type { AssignmentDraft } from './AssignmentDialog'

/** Przypisania w tabeli; [show] - co jest w pierwszej kolumnie (u pracownika projekt, w projekcie pracownik). */
export function AssignmentsTable({
  rows,
  show,
  onEdit,
}: {
  rows: Assignment[]
  show: 'project' | 'employee'
  onEdit: (draft: AssignmentDraft) => void
}) {
  const { busy, run } = useAction()
  const [today] = useState(() => toIsoDate(new Date()))

  return (
    <Table>
      <TableHeader>
        <TableRow>
          <TableHead>{show === 'project' ? 'Projekt' : 'Pracownik'}</TableHead>
          <TableHead>Od</TableHead>
          <TableHead>Do</TableHead>
          <TableHead />
        </TableRow>
      </TableHeader>
      <TableBody>
        {rows.map((a) => {
          const subject = show === 'project' ? a.projectCode : a.fullName
          // zakończone przypisania przygaszone
          const ended = a.endDate !== null && a.endDate < today
          return (
            <TableRow key={a.id} className={ended ? 'text-muted-foreground' : undefined}>
              <TableCell>
                {show === 'project' ? (
                  <>
                    <span className="font-medium">{a.projectCode}</span> <span className="text-muted-foreground">{a.projectName}</span>
                  </>
                ) : (
                  <span className="font-medium">{a.fullName}</span>
                )}
              </TableCell>
              <TableCell className="tabular-nums">{day(a.startDate)}</TableCell>
              <TableCell className="tabular-nums">{a.endDate ? day(a.endDate) : <Badge variant="secondary">bez końca</Badge>}</TableCell>
              <RowActions
                subject={`przypisanie ${subject}`}
                disabled={busy}
                onEdit={() => onEdit({ id: a.id, input: { employeeId: a.employeeId, projectCode: a.projectCode, startDate: a.startDate, endDate: a.endDate } })}
                onDelete={() => void run(() => api.deleteAssignment(a.id), 'Usunięto przypisanie')}
              />
            </TableRow>
          )
        })}
        {rows.length === 0 && <EmptyRow colSpan={4}>Brak przypisań.</EmptyRow>}
      </TableBody>
    </Table>
  )
}
