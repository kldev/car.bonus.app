import { useState } from 'react'
import { useAppData } from '@/app/app-data'
import { MasterDetail } from '@/components/common/MasterDetail'
import { CarPeriodsCard } from './CarPeriodsCard'
import { CarStatusForm } from './CarStatusForm'

/**
 * Stan auta: operator zapisuje tylko zmianę "od dnia", okresy od - do liczy widok.
 * Zmiana sięgająca zamkniętego miesiąca jest odrzucana (409) - najpierw ponowne otwarcie.
 */
export function CarStatusTab() {
  const { employees } = useAppData()
  const [employeeId, setEmployeeId] = useState<number | null>(employees[0]?.id ?? null)

  return (
    <MasterDetail
      masterWidth="lg:grid-cols-[1fr_22rem]"
      master={<CarPeriodsCard employeeId={employeeId} onEmployeeChange={setEmployeeId} />}
      detail={<CarStatusForm employeeId={employeeId} />}
    />
  )
}
