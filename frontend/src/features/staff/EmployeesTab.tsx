import { useState } from 'react'
import { useAppData } from '@/app/app-data'
import { HintCard, MasterDetail } from '@/components/common/MasterDetail'
import { AssignmentsCard } from './AssignmentsCard'
import { EmployeesCard } from './EmployeesCard'

/** Pracownicy: lista z dodawaniem, zmianą i usuwaniem; obok projekty wybranego pracownika. */
export function EmployeesTab() {
  const { employees } = useAppData()
  const [selectedId, setSelectedId] = useState<number | null>(employees[0]?.id ?? null)
  const selected = employees.find((e) => e.id === selectedId)

  return (
    <MasterDetail
      master={<EmployeesCard selectedId={selectedId} onSelect={setSelectedId} />}
      detail={selected ? <AssignmentsCard scope={{ kind: 'employee', employee: selected }} /> : <HintCard>Wybierz pracownika z listy.</HintCard>}
    />
  )
}
