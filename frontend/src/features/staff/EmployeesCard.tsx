import { useState, type FormEvent } from 'react'
import { PlusIcon } from 'lucide-react'
import { cn } from 'cn'
import { api, type Employee } from '@/api/client'
import { useAppData } from '@/app/app-data'
import { RowActions } from '@/components/common/RowActions'
import { EmptyRow, NumCell, NumHead, SelectableRow } from '@/components/common/table-parts'
import { NameDialog } from '@/components/NameDialog'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { useAction } from '@/hooks/useAction'

/** Lista pracowników: dodanie, zmiana imienia i nazwiska, usunięcie (tylko bez historii), wybór wiersza. */
export function EmployeesCard({ selectedId, onSelect }: { selectedId: number | null; onSelect: (id: number | null) => void }) {
  const { employees } = useAppData()
  const [renaming, setRenaming] = useState<Employee | null>(null)
  const { busy, run } = useAction()

  const remove = (e: Employee) =>
    void run(() => api.deleteEmployee(e.id), `Usunięto: ${e.fullName}`, () => selectedId === e.id && onSelect(null))

  return (
    <Card>
      <CardHeader>
        <CardTitle>Pracownicy</CardTitle>
        <CardDescription>Kliknij, aby zobaczyć projekty. Usunąć można tylko osobę bez historii.</CardDescription>
      </CardHeader>
      <CardContent className="space-y-4">
        <AddEmployeeForm onAdded={onSelect} />
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Imię i nazwisko</TableHead>
              <NumHead title="aktywne / wszystkie">Przypisania</NumHead>
              <TableHead />
            </TableRow>
          </TableHeader>
          <TableBody>
            {employees.map((e) => (
              <SelectableRow key={e.id} selected={e.id === selectedId} onSelect={() => onSelect(e.id)} label={e.fullName}>
                <TableCell className="font-medium">{e.fullName}</TableCell>
                <NumCell className={cn(e.activeAssignmentCount === 0 && 'text-muted-foreground')}>
                  {e.activeAssignmentCount} / {e.assignmentCount}
                </NumCell>
                <RowActions
                  subject={e.fullName}
                  disabled={busy}
                  onEdit={() => setRenaming(e)}
                  onDelete={() => remove(e)}
                  deleteBlockedReason={e.assignmentCount > 0 ? 'Ma przypisania - nie można usunąć' : undefined}
                />
              </SelectableRow>
            ))}
            {employees.length === 0 && <EmptyRow colSpan={3}>Brak pracowników.</EmptyRow>}
          </TableBody>
        </Table>
      </CardContent>

      <NameDialog
        title="Zmiana pracownika"
        label="Imię i nazwisko"
        initial={renaming?.fullName ?? null}
        onClose={() => setRenaming(null)}
        onSave={(fullName) => (renaming ? api.renameEmployee(renaming.id, fullName) : Promise.resolve())}
      />
    </Card>
  )
}

function AddEmployeeForm({ onAdded }: { onAdded: (id: number) => void }) {
  const [name, setName] = useState('')
  const { busy, run } = useAction()

  function submit(event: FormEvent) {
    event.preventDefault()
    void run(
      () => api.createEmployee(name.trim()),
      (created) => `Dodano: ${created.fullName}`,
      (created) => {
        setName('')
        onAdded(created.id)
      },
    )
  }

  return (
    <form className="flex gap-2" onSubmit={submit}>
      <Input aria-label="Imię i nazwisko nowego pracownika" placeholder="Imię i nazwisko" maxLength={200} value={name} onChange={(e) => setName(e.target.value)} />
      <Button type="submit" disabled={busy || !name.trim()}>
        <PlusIcon /> Dodaj
      </Button>
    </form>
  )
}
