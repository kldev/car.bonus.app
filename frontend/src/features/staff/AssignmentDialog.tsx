import { useState } from 'react'
import { api, type AssignmentInput } from '@/api/client'
import { useAppData } from '@/app/app-data'
import { DatePicker } from '@/components/DatePicker'
import { EmployeeSelect } from '@/components/EmployeeSelect'
import { ProjectSelect } from '@/components/ProjectSelect'
import { Field } from '@/components/common/Field'
import { DialogForm, FormDialog } from '@/components/common/FormDialog'
import { useAction } from '@/hooks/useAction'
import { toIsoDate } from '@/lib/format'

/** Przypisanie w edycji: id null = nowe. */
export type AssignmentDraft = { id: number | null; input: AssignmentInput }

/**
 * Nowe albo zmienione przypisanie. [fixed] - co jest ustalone przez kartę (pracownik albo projekt);
 * w oknie wybiera się drugą stronę i daty. [draft] null = okno zamknięte.
 */
export function AssignmentDialog({ fixed, draft, onClose }: { fixed: 'employee' | 'project'; draft: AssignmentDraft | null; onClose: () => void }) {
  return (
    <FormDialog open={draft !== null} onClose={onClose}>
      {draft && <AssignmentForm fixed={fixed} draft={draft} onClose={onClose} />}
    </FormDialog>
  )
}

function AssignmentForm({ fixed, draft, onClose }: { fixed: 'employee' | 'project'; draft: AssignmentDraft; onClose: () => void }) {
  const { employees, projects } = useAppData()
  const [input, setInput] = useState(draft.input)
  const { busy, run } = useAction()
  const set = (patch: Partial<AssignmentInput>) => setInput((current) => ({ ...current, ...patch }))

  const endBeforeStart = input.endDate !== null && input.endDate < input.startDate
  const complete = input.employeeId !== null && input.projectCode !== null && input.startDate !== '' && !endBeforeStart

  const { id } = draft
  const save = () =>
    id === null
      ? run(() => api.createAssignment(input), 'Dodano przypisanie', onClose)
      : run(() => api.updateAssignment(id, input), 'Zapisano przypisanie', onClose)

  return (
    <DialogForm
      title={id === null ? 'Nowe przypisanie' : 'Zmiana przypisania'}
      description="Zmiana dni w zamkniętym miesiącu zostanie odrzucona - zakończenie przypisania po zamkniętym miesiącu przechodzi."
      busy={busy}
      canSubmit={complete}
      onCancel={onClose}
      onSubmit={() => void save()}
    >
      {fixed === 'project' ? (
        <Field label="Pracownik" htmlFor="assignment-employee">
          <EmployeeSelect id="assignment-employee" employees={employees} value={input.employeeId} onChange={(employeeId) => set({ employeeId })} />
        </Field>
      ) : (
        <Field label="Projekt" htmlFor="assignment-project">
          <ProjectSelect id="assignment-project" projects={projects} value={input.projectCode} onChange={(projectCode) => set({ projectCode })} />
        </Field>
      )}
      <div className="grid gap-4 sm:grid-cols-2">
        <Field label="Od" htmlFor="assignment-start">
          <DatePicker id="assignment-start" value={input.startDate} onChange={(startDate) => set({ startDate })} />
        </Field>
        <Field label="Do" htmlFor="assignment-end" error={endBeforeStart ? 'Koniec jest przed początkiem.' : undefined}>
          <DatePicker
            id="assignment-end"
            value={input.endDate ?? ''}
            placeholder="Bez końca"
            clearLabel="Bez końca"
            isDisabled={input.startDate ? (date) => toIsoDate(date) < input.startDate : undefined}
            onChange={(endDate) => set({ endDate: endDate || null })}
          />
        </Field>
      </div>
    </DialogForm>
  )
}
