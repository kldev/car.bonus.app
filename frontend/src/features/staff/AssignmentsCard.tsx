import { useState } from 'react'
import { PlusIcon } from 'lucide-react'
import { api, type AssignmentInput, type Employee, type Project } from '@/api/client'
import { Loadable } from '@/components/common/Loadable'
import { Button } from '@/components/ui/button'
import { Card, CardAction, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { useLoad } from '@/hooks/useLoad'
import { toIsoDate } from '@/lib/format'
import { AssignmentDialog, type AssignmentDraft } from './AssignmentDialog'
import { AssignmentsTable } from './AssignmentsTable'

/** Czyje przypisania: pracownika (kolumna = projekt) albo projektu (kolumna = pracownik). */
export type AssignmentScope = { kind: 'employee'; employee: Employee } | { kind: 'project'; project: Project }

/**
 * Przypisania jednego pracownika albo projektu: lista, dodanie, zmiana dat, usunięcie.
 * Reguły pilnuje backend (409 przy zamkniętym miesiącu i nakładających się okresach) - błąd idzie do toastu.
 */
export function AssignmentsCard({ scope }: { scope: AssignmentScope }) {
  const filter = scope.kind === 'employee' ? { employeeId: scope.employee.id } : { projectCode: scope.project.code }
  const assignments = useLoad(`assignments:${JSON.stringify(filter)}`, () => api.assignments(filter))
  const [draft, setDraft] = useState<AssignmentDraft | null>(null)

  const newDraft = (): AssignmentDraft => ({
    id: null,
    input: {
      employeeId: scope.kind === 'employee' ? scope.employee.id : null,
      projectCode: scope.kind === 'project' ? scope.project.code : null,
      startDate: toIsoDate(new Date()),
      endDate: null,
    } satisfies AssignmentInput,
  })

  return (
    <Card>
      <CardHeader>
        <CardTitle>{scope.kind === 'employee' ? scope.employee.fullName : `${scope.project.code} · ${scope.project.name}`}</CardTitle>
        <CardDescription>
          {scope.kind === 'employee' ? 'Projekty pracownika' : 'Ludzie na projekcie'} - daty włącznie, brak końca = bez końca.
        </CardDescription>
        <CardAction>
          <Button size="sm" onClick={() => setDraft(newDraft())}>
            <PlusIcon /> Przypisz
          </Button>
        </CardAction>
      </CardHeader>
      <CardContent>
        <Loadable load={assignments} skeletonClassName="h-24">
          {(rows) => <AssignmentsTable rows={rows} show={scope.kind === 'employee' ? 'project' : 'employee'} onEdit={setDraft} />}
        </Loadable>
      </CardContent>
      <AssignmentDialog fixed={scope.kind} draft={draft} onClose={() => setDraft(null)} />
    </Card>
  )
}
