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

const CODE_PATTERN = /^[A-Z0-9-]{2,20}$/

/** Projekty: lista, dodanie (kod + nazwa), zmiana nazwy, usunięcie bez przypisań; obok ludzie na wybranym. */
export function ProjectsTab({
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
  const [selectedCode, setSelectedCode] = useState<string | null>(projects[0]?.code ?? null)
  const [code, setCode] = useState('')
  const [name, setName] = useState('')
  const [renaming, setRenaming] = useState<Project | null>(null)
  const [busy, setBusy] = useState(false)
  const selected = projects.find((p) => p.code === selectedCode) ?? null
  const normalizedCode = code.trim().toUpperCase()
  const codeInvalid = normalizedCode !== '' && !CODE_PATTERN.test(normalizedCode)

  async function add(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    try {
      const created = await api.createProject(normalizedCode, name.trim())
      toast.success(`Dodano projekt ${created.code}`)
      setCode('')
      setName('')
      setSelectedCode(created.code)
      onChanged()
    } catch (error) {
      showError(error)
    } finally {
      setBusy(false)
    }
  }

  async function remove(project: Project) {
    try {
      await api.deleteProject(project.code)
      toast.success(`Usunięto projekt ${project.code}`)
      if (selectedCode === project.code) setSelectedCode(null)
      onChanged()
    } catch (error) {
      showError(error)
    }
  }

  return (
    <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,30rem)_1fr]">
      <Card>
        <CardHeader>
          <CardTitle>Projekty</CardTitle>
          <CardDescription>Kod nadajesz raz (np. PRJ-D), nazwę można zmienić. Usunąć można projekt bez przypisań.</CardDescription>
        </CardHeader>
        <CardContent className="space-y-4">
          <form className="space-y-1.5" onSubmit={add}>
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
              <Button type="submit" disabled={busy || !normalizedCode || codeInvalid || !name.trim()}>
                <PlusIcon /> Dodaj
              </Button>
            </div>
            {codeInvalid && <p className="text-xs text-destructive">Kod: 2-20 znaków, litery A-Z, cyfry i myślnik.</p>}
          </form>
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>Kod</TableHead>
                <TableHead>Nazwa</TableHead>
                <TableHead className="text-right" title="aktywni / wszyscy">
                  Ludzie
                </TableHead>
                <TableHead className="w-20" />
              </TableRow>
            </TableHeader>
            <TableBody>
              {projects.map((p) => (
                <TableRow
                  key={p.code}
                  data-state={p.code === selectedCode ? 'selected' : undefined}
                  className="cursor-pointer"
                  onClick={() => setSelectedCode(p.code)}
                >
                  <TableCell className="font-medium">{p.code}</TableCell>
                  <TableCell>{p.name}</TableCell>
                  <TableCell className={cn('text-right tabular-nums', p.activeEmployeeCount === 0 && 'text-muted-foreground')}>
                    {p.activeEmployeeCount} / {p.employeeCount}
                  </TableCell>
                  <TableCell className="text-right" onClick={(event) => event.stopPropagation()}>
                    <Button variant="ghost" size="icon-sm" aria-label={`Zmień nazwę: ${p.code}`} onClick={() => setRenaming(p)}>
                      <PencilIcon />
                    </Button>
                    <Button
                      variant="ghost"
                      size="icon-sm"
                      aria-label={`Usuń: ${p.code}`}
                      title={p.employeeCount > 0 ? 'Ma przypisania - nie można usunąć' : undefined}
                      disabled={p.employeeCount > 0}
                      onClick={() => void remove(p)}
                    >
                      <Trash2Icon />
                    </Button>
                  </TableCell>
                </TableRow>
              ))}
              {projects.length === 0 && (
                <TableRow>
                  <TableCell colSpan={4} className="py-6 text-center text-muted-foreground">
                    Brak projektów.
                  </TableCell>
                </TableRow>
              )}
            </TableBody>
          </Table>
        </CardContent>
      </Card>

      {selected ? (
        <AssignmentsCard
          scope={{ kind: 'project', project: selected }}
          employees={employees}
          projects={projects}
          refreshKey={refreshKey}
          onChanged={onChanged}
        />
      ) : (
        <Card>
          <CardContent className="py-10 text-center text-muted-foreground">Wybierz projekt z listy.</CardContent>
        </Card>
      )}

      <NameDialog
        title={`Zmiana nazwy ${renaming?.code ?? ''}`}
        label="Nazwa projektu"
        initial={renaming?.name ?? null}
        onClose={() => setRenaming(null)}
        onSave={async (newName) => {
          if (!renaming) return
          await api.renameProject(renaming.code, newName)
          toast.success('Zapisano')
          onChanged()
        }}
      />
    </div>
  )
}
