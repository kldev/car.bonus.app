import { useState, type FormEvent } from 'react'
import { toast } from 'sonner'
import { PencilIcon, PlusIcon, Trash2Icon } from 'lucide-react'
import { cn } from 'cn'
import { api, type Employee, type Project } from '@/api/client'
import { AssignmentsCard } from '@/components/AssignmentsCard'
import { NameDialog } from '@/components/NameDialog'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { showError } from '@/lib/format'

/** Pracownicy: lista, dodanie, zmiana imienia i nazwiska, usunięcie bez historii; obok przypisania wybranego. */
export function EmployeesTab({
  employees,
  projects,
  refreshKey,
  onChanged,
}: {
  employees: Employee[]
  projects: Project[]
  refreshKey: number
  onChanged: () => void
}) {
  const [selectedId, setSelectedId] = useState<number | null>(employees[0]?.id ?? null)
  const [newName, setNewName] = useState('')
  const [renaming, setRenaming] = useState<Employee | null>(null)
  const [busy, setBusy] = useState(false)
  const selected = employees.find((e) => e.id === selectedId) ?? null

  async function add(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    try {
      const created = await api.createEmployee(newName.trim())
      toast.success(`Dodano: ${created.fullName}`)
      setNewName('')
      setSelectedId(created.id)
      onChanged()
    } catch (error) {
      showError(error)
    } finally {
      setBusy(false)
    }
  }

  async function remove(employee: Employee) {
    try {
      await api.deleteEmployee(employee.id)
      toast.success(`Usunięto: ${employee.fullName}`)
      if (selectedId === employee.id) setSelectedId(null)
      onChanged()
    } catch (error) {
      showError(error)
    }
  }

  return (
    <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,26rem)_1fr]">
      <Card>
        <CardHeader>
          <CardTitle>Pracownicy</CardTitle>
          <CardDescription>Kliknij, aby zobaczyć projekty. Usunąć można tylko osobę bez historii.</CardDescription>
        </CardHeader>
        <CardContent className="space-y-4">
          <form className="flex gap-2" onSubmit={add}>
            <Input
              aria-label="Imię i nazwisko nowego pracownika"
              placeholder="Imię i nazwisko"
              maxLength={200}
              value={newName}
              onChange={(e) => setNewName(e.target.value)}
            />
            <Button type="submit" disabled={busy || !newName.trim()}>
              <PlusIcon /> Dodaj
            </Button>
          </form>
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Imię i nazwisko</TableHead>
                <TableHead className="text-right" title="aktywne / wszystkie">
                  Przypisania
                </TableHead>
                <TableHead className="w-20" />
              </TableRow>
            </TableHeader>
            <TableBody>
              {employees.map((e) => (
                <TableRow
                  key={e.id}
                  data-state={e.id === selectedId ? 'selected' : undefined}
                  className="cursor-pointer"
                  onClick={() => setSelectedId(e.id)}
                >
                  <TableCell className="font-medium">{e.fullName}</TableCell>
                  <TableCell className={cn('text-right tabular-nums', e.activeAssignmentCount === 0 && 'text-muted-foreground')}>
                    {e.activeAssignmentCount} / {e.assignmentCount}
                  </TableCell>
                  <TableCell className="text-right" onClick={(event) => event.stopPropagation()}>
                    <Button variant="ghost" size="icon-sm" aria-label={`Zmień: ${e.fullName}`} onClick={() => setRenaming(e)}>
                      <PencilIcon />
                    </Button>
                    <Button
                      variant="ghost"
                      size="icon-sm"
                      aria-label={`Usuń: ${e.fullName}`}
                      title={e.assignmentCount > 0 ? 'Ma przypisania - nie można usunąć' : undefined}
                      disabled={e.assignmentCount > 0}
                      onClick={() => void remove(e)}
                    >
                      <Trash2Icon />
                    </Button>
                  </TableCell>
                </TableRow>
              ))}
              {employees.length === 0 && (
                <TableRow>
                  <TableCell colSpan={3} className="py-6 text-center text-muted-foreground">
                    Brak pracowników.
                  </TableCell>
                </TableRow>
              )}
            </TableBody>
          </Table>
        </CardContent>
      </Card>

      {selected ? (
        <AssignmentsCard
          scope={{ kind: 'employee', employee: selected }}
          employees={employees}
          projects={projects}
          refreshKey={refreshKey}
          onChanged={onChanged}
        />
      ) : (
        <Card>
          <CardContent className="py-10 text-center text-muted-foreground">Wybierz pracownika z listy.</CardContent>
        </Card>
      )}

      <NameDialog
        title="Zmiana pracownika"
        label="Imię i nazwisko"
        initial={renaming?.fullName ?? null}
        onClose={() => setRenaming(null)}
        onSave={async (fullName) => {
          if (!renaming) return
          await api.renameEmployee(renaming.id, fullName)
          toast.success('Zapisano')
          onChanged()
        }}
      />
    </div>
  )
}
