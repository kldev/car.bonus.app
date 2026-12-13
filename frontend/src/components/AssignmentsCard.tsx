import { useState, type FormEvent } from 'react'
import { toast } from 'sonner'
import { PencilIcon, PlusIcon, Trash2Icon } from 'lucide-react'
import { api, type Assignment, type AssignmentInput, type Employee, type Project } from '@/api/client'
import { DatePicker } from '@/components/DatePicker'
import { EmployeeSelect } from '@/components/EmployeeSelect'
import { ProjectSelect } from '@/components/ProjectSelect'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardAction, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Label } from '@/components/ui/label'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { useLoad } from '@/hooks/useLoad'
import { day, showError, toIsoDate } from '@/lib/format'

/** Czyje przypisania: pracownika (kolumna = projekt) albo projektu (kolumna = pracownik). */
export type AssignmentScope = { kind: 'employee'; employee: Employee } | { kind: 'project'; project: Project }

type Editing = { id: number | null; input: AssignmentInput }

const isActive = (a: Assignment, today: string) => a.endDate === null || a.endDate >= today

/**
 * Przypisania jednego pracownika albo projektu: lista, dodanie, zmiana dat, usunięcie.
 * Reguły pilnuje backend (409 przy zamkniętym miesiącu i nakładających się okresach) - błąd idzie do toastu.
 */
export function AssignmentsCard({
  scope,
  employees,
  projects,
  refreshKey,
  onChanged,
}: {
  scope: AssignmentScope
  employees: Employee[]
  projects: Project[]
  refreshKey: number
  onChanged: () => void
}) {
  const filter = scope.kind === 'employee' ? { employeeId: scope.employee.id } : { projectCode: scope.project.code }
  const assignments = useLoad(`assignments:${JSON.stringify(filter)}:${refreshKey}`, () => api.assignments(filter))
  const [editing, setEditing] = useState<Editing | null>(null)
  const [today] = useState(() => toIsoDate(new Date()))

  const title = scope.kind === 'employee' ? scope.employee.fullName : `${scope.project.code} · ${scope.project.name}`

  async function remove(a: Assignment) {
    try {
      await api.deleteAssignment(a.id)
      toast.success('Usunięto przypisanie')
      onChanged()
    } catch (error) {
      showError(error)
    }
  }

  const newInput = (): AssignmentInput => ({
    employeeId: scope.kind === 'employee' ? scope.employee.id : null,
    projectCode: scope.kind === 'project' ? scope.project.code : null,
    startDate: today,
    endDate: null,
  })

  return (
    <Card>
      <CardHeader>
        <CardTitle>{title}</CardTitle>
        <CardDescription>
          {scope.kind === 'employee' ? 'Projekty pracownika' : 'Ludzie na projekcie'} - daty włącznie, brak końca = bez końca.
        </CardDescription>
        <CardAction>
          <Button size="sm" onClick={() => setEditing({ id: null, input: newInput() })}>
            <PlusIcon /> Przypisz
          </Button>
        </CardAction>
      </CardHeader>
      <CardContent>
        {assignments.loading && !assignments.data ? (
          <Skeleton className="h-24 w-full" />
        ) : (
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>{scope.kind === 'employee' ? 'Projekt' : 'Pracownik'}</TableHead>
                <TableHead>Od</TableHead>
                <TableHead>Do</TableHead>
                <TableHead className="w-20" />
              </TableRow>
            </TableHeader>
            <TableBody>
              {assignments.data?.map((a) => (
                <TableRow key={a.id} className={isActive(a, today) ? undefined : 'text-muted-foreground'}>
                  <TableCell>
                    {scope.kind === 'employee' ? (
                      <span>
                        <span className="font-medium">{a.projectCode}</span> <span className="text-muted-foreground">{a.projectName}</span>
                      </span>
                    ) : (
                      <span className="font-medium">{a.fullName}</span>
                    )}
                  </TableCell>
                  <TableCell className="tabular-nums">{day(a.startDate)}</TableCell>
                  <TableCell className="tabular-nums">
                    {a.endDate ? day(a.endDate) : <Badge variant="secondary">bez końca</Badge>}
                  </TableCell>
                  <TableCell className="text-right">
                    <Button
                      variant="ghost"
                      size="icon-sm"
                      aria-label="Zmień przypisanie"
                      onClick={() =>
                        setEditing({ id: a.id, input: { employeeId: a.employeeId, projectCode: a.projectCode, startDate: a.startDate, endDate: a.endDate } })
                      }
                    >
                      <PencilIcon />
                    </Button>
                    <Button variant="ghost" size="icon-sm" aria-label="Usuń przypisanie" onClick={() => void remove(a)}>
                      <Trash2Icon />
                    </Button>
                  </TableCell>
                </TableRow>
              ))}
              {assignments.data?.length === 0 && (
                <TableRow>
                  <TableCell colSpan={4} className="py-6 text-center text-muted-foreground">
                    Brak przypisań.
                  </TableCell>
                </TableRow>
              )}
            </TableBody>
          </Table>
        )}
      </CardContent>

      <AssignmentDialog
        scope={scope}
        editing={editing}
        employees={employees}
        projects={projects}
        onClose={() => setEditing(null)}
        onSaved={() => {
          setEditing(null)
          onChanged()
        }}
      />
    </Card>
  )
}

function AssignmentDialog({
  scope,
  editing,
  employees,
  projects,
  onClose,
  onSaved,
}: {
  scope: AssignmentScope
  editing: Editing | null
  employees: Employee[]
  projects: Project[]
  onClose: () => void
  onSaved: () => void
}) {
  return (
    <Dialog open={editing !== null} onOpenChange={(open) => !open && onClose()}>
      <DialogContent>
        {editing && (
          <AssignmentForm
            key={editing.id ?? 'new'}
            scope={scope}
            editing={editing}
            employees={employees}
            projects={projects}
            onClose={onClose}
            onSaved={onSaved}
          />
        )}
      </DialogContent>
    </Dialog>
  )
}

function AssignmentForm({
  scope,
  editing,
  employees,
  projects,
  onClose,
  onSaved,
}: {
  scope: AssignmentScope
  editing: Editing
  employees: Employee[]
  projects: Project[]
  onClose: () => void
  onSaved: () => void
}) {
  const [input, setInput] = useState(editing.input)
  const [busy, setBusy] = useState(false)
  const set = (patch: Partial<AssignmentInput>) => setInput((current) => ({ ...current, ...patch }))
  const endBeforeStart = input.endDate !== null && input.endDate < input.startDate
  const complete = input.employeeId !== null && input.projectCode !== null && input.startDate !== '' && !endBeforeStart

  async function submit(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    try {
      if (editing.id === null) {
        await api.createAssignment(input)
        toast.success('Dodano przypisanie')
      } else {
        await api.updateAssignment(editing.id, input)
        toast.success('Zapisano przypisanie')
      }
      onSaved()
    } catch (error) {
      showError(error)
    } finally {
      setBusy(false)
    }
  }

  return (
    <form onSubmit={submit} className="contents">
      <DialogHeader>
        <DialogTitle>{editing.id === null ? 'Nowe przypisanie' : 'Zmiana przypisania'}</DialogTitle>
        <DialogDescription>
          Zmiana dni w zamkniętym miesiącu zostanie odrzucona - zakończenie przypisania po zamkniętym miesiącu przechodzi.
        </DialogDescription>
      </DialogHeader>

      <div className="space-y-4">
        {scope.kind === 'project' ? (
          <div className="space-y-2">
            <Label htmlFor="assignment-employee">Pracownik</Label>
            <EmployeeSelect id="assignment-employee" employees={employees} value={input.employeeId} onChange={(employeeId) => set({ employeeId })} />
          </div>
        ) : (
          <div className="space-y-2">
            <Label htmlFor="assignment-project">Projekt</Label>
            <ProjectSelect id="assignment-project" projects={projects} value={input.projectCode} onChange={(projectCode) => set({ projectCode })} />
          </div>
        )}
        <div className="grid gap-4 sm:grid-cols-2">
          <div className="space-y-2">
            <Label htmlFor="assignment-start">Od</Label>
            <DatePicker id="assignment-start" value={input.startDate} onChange={(startDate) => set({ startDate })} />
          </div>
          <div className="space-y-2">
            <Label htmlFor="assignment-end">Do</Label>
            <DatePicker
              id="assignment-end"
              value={input.endDate ?? ''}
              placeholder="Bez końca"
              clearLabel="Bez końca"
              isDisabled={input.startDate ? (date) => toIsoDate(date) < input.startDate : undefined}
              onChange={(endDate) => set({ endDate: endDate || null })}
            />
          </div>
        </div>
        {endBeforeStart && <p className="text-sm text-destructive">Koniec jest przed początkiem.</p>}
      </div>

      <DialogFooter>
        <Button type="button" variant="outline" onClick={onClose}>
          Anuluj
        </Button>
        <Button type="submit" disabled={busy || !complete}>
          Zapisz
        </Button>
      </DialogFooter>
    </form>
  )
}
