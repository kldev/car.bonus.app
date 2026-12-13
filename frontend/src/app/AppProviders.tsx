import { useCallback, useMemo, useState, type ReactNode } from 'react'
import { api } from '@/api/client'
import { AppDataContext } from '@/app/app-data'
import { RefreshContext } from '@/app/refresh'
import { Skeleton } from '@/components/ui/skeleton'
import { useLoad } from '@/hooks/useLoad'

/** Wersja danych (odświeżanie po zapisie) i słowniki: pracownicy, projekty, miesiące rozliczeniowe. */
export function AppProviders({ children }: { children: ReactNode }) {
  const [version, setVersion] = useState(0)
  const refresh = useCallback(() => setVersion((v) => v + 1), [])
  const value = useMemo(() => ({ version, refresh }), [version, refresh])
  return (
    <RefreshContext.Provider value={value}>
      <AppDataProvider>{children}</AppDataProvider>
    </RefreshContext.Provider>
  )
}

function AppDataProvider({ children }: { children: ReactNode }) {
  const employees = useLoad('employees', () => api.employees())
  const projects = useLoad('projects', () => api.projects())
  const payrollMonths = useLoad('payroll-months', () => api.payrollMonths())
  const data = useMemo(
    () => ({ employees: employees.data ?? [], projects: projects.data ?? [], payrollMonths: payrollMonths.data ?? [] }),
    [employees.data, projects.data, payrollMonths.data],
  )
  // pierwsze ładowanie: zakładki startują z wybranym pierwszym pracownikiem i projektem, więc czekają na listy
  if (!employees.data && !employees.error) return <Skeleton className="h-64 w-full" />
  return <AppDataContext.Provider value={data}>{children}</AppDataContext.Provider>
}
