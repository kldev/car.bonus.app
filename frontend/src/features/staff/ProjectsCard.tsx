import { useState, type FormEvent } from 'react'
import { PlusIcon } from 'lucide-react'
import { cn } from 'cn'
import { api, type Project } from '@/api/client'
import { useAppData } from '@/app/app-data'
import { RowActions } from '@/components/common/RowActions'
import { EmptyRow, NumCell, NumHead, SelectableRow } from '@/components/common/table-parts'
import { NameDialog } from '@/components/NameDialog'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { useAction } from '@/hooks/useAction'

/** Ta sama reguła co ProjectPolicy w backendzie - tu tylko po to, żeby podpowiedzieć przed wysłaniem. */
const CODE_PATTERN = /^[A-Z0-9-]{2,20}$/

/** Lista projektów: dodanie (kod + nazwa), zmiana nazwy, usunięcie (tylko bez przypisań), wybór wiersza. */
export function ProjectsCard({ selectedCode, onSelect }: { selectedCode: string | null; onSelect: (code: string | null) => void }) {
  const { projects } = useAppData()
  const [renaming, setRenaming] = useState<Project | null>(null)
  const { busy, run } = useAction()

  const remove = (p: Project) =>
    void run(() => api.deleteProject(p.code), `Usunięto projekt ${p.code}`, () => selectedCode === p.code && onSelect(null))

  return (
    <Card>
      <CardHeader>
        <CardTitle>Projekty</CardTitle>
        <CardDescription>Kod nadajesz raz (np. PRJ-D), nazwę można zmienić. Usunąć można projekt bez przypisań.</CardDescription>
      </CardHeader>
      <CardContent className="space-y-4">
        <AddProjectForm onAdded={onSelect} />
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>Kod</TableHead>
              <TableHead>Nazwa</TableHead>
              <NumHead title="aktywni / wszyscy">Ludzie</NumHead>
              <TableHead />
            </TableRow>
          </TableHeader>
          <TableBody>
            {projects.map((p) => (
              <SelectableRow key={p.code} selected={p.code === selectedCode} onSelect={() => onSelect(p.code)} label={`${p.code} ${p.name}`}>
                <TableCell className="font-medium">{p.code}</TableCell>
                <TableCell>{p.name}</TableCell>
                <NumCell className={cn(p.activeEmployeeCount === 0 && 'text-muted-foreground')}>
                  {p.activeEmployeeCount} / {p.employeeCount}
                </NumCell>
                <RowActions
                  subject={p.code}
                  disabled={busy}
                  onEdit={() => setRenaming(p)}
                  onDelete={() => remove(p)}
                  deleteBlockedReason={p.employeeCount > 0 ? 'Ma przypisania - nie można usunąć' : undefined}
                />
              </SelectableRow>
            ))}
            {projects.length === 0 && <EmptyRow colSpan={4}>Brak projektów.</EmptyRow>}
          </TableBody>
        </Table>
      </CardContent>

      <NameDialog
        title={`Zmiana nazwy ${renaming?.code ?? ''}`}
        label="Nazwa projektu"
        initial={renaming?.name ?? null}
        onClose={() => setRenaming(null)}
        onSave={(name) => (renaming ? api.renameProject(renaming.code, name) : Promise.resolve())}
      />
    </Card>
  )
}

function AddProjectForm({ onAdded }: { onAdded: (code: string) => void }) {
  const [code, setCode] = useState('')
  const [name, setName] = useState('')
  const { busy, run } = useAction()
  const normalized = code.trim().toUpperCase()
  const codeInvalid = normalized !== '' && !CODE_PATTERN.test(normalized)

  function submit(event: FormEvent) {
    event.preventDefault()
    void run(
      () => api.createProject(normalized, name.trim()),
      (created) => `Dodano projekt ${created.code}`,
      (created) => {
        setCode('')
        setName('')
        onAdded(created.code)
      },
    )
  }

  return (
    <form className="space-y-1.5" onSubmit={submit}>
      <div className="flex gap-2">
        <Input
          aria-label="Kod projektu"
          aria-invalid={codeInvalid}
          placeholder="Kod"
          className="w-28 uppercase"
          maxLength={20}
          value={code}
          onChange={(e) => setCode(e.target.value)}
        />
        <Input aria-label="Nazwa projektu" placeholder="Nazwa" maxLength={200} value={name} onChange={(e) => setName(e.target.value)} />
        <Button type="submit" disabled={busy || !normalized || codeInvalid || !name.trim()}>
          <PlusIcon /> Dodaj
        </Button>
      </div>
      {codeInvalid && <p className="text-xs text-destructive">Kod: 2-20 znaków, litery A-Z, cyfry i myślnik.</p>}
    </form>
  )
}
