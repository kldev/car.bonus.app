import { useState } from 'react'
import { CarIcon } from 'lucide-react'
import { api } from '@/api/client'
import { MonthPicker } from '@/components/MonthPicker'
import { Skeleton } from '@/components/ui/skeleton'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import { useLoad } from '@/hooks/useLoad'
import { currentMonth } from '@/lib/format'
import { CarStatusTab } from '@/pages/CarStatusTab'
import { EmployeesTab } from '@/pages/EmployeesTab'
import { HistoryTab } from '@/pages/HistoryTab'
import { MonthResultsTab } from '@/pages/MonthResultsTab'
import { PreviewTab } from '@/pages/PreviewTab'
import { ProjectsTab } from '@/pages/ProjectsTab'

export default function App() {
  const [month, setMonth] = useState(currentMonth())
  // po każdym zapisie (przeliczenie, zamknięcie, zmiana auta) zakładki ładują dane od nowa
  const [refreshKey, setRefreshKey] = useState(0)
  const refresh = () => setRefreshKey((k) => k + 1)
  // pracownicy i projekty: listy wyboru we wszystkich zakładkach, odświeżane po każdym zapisie
  const employees = useLoad(`employees:${refreshKey}`, () => api.employees())
  const projects = useLoad(`projects:${refreshKey}`, () => api.projects())
  // stan miesięcy do znaczników w wyborze miesiąca (przeliczony / zamknięty)
  const payrollMonths = useLoad(`payroll-months:${refreshKey}`, () => api.payrollMonths())

  return (
    <div className="min-h-svh bg-muted/30">
      <header className="border-b bg-background">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-4 px-6 py-4">
          <div className="flex items-center gap-3">
            <div className="flex size-9 items-center justify-center rounded-lg bg-primary text-primary-foreground">
              <CarIcon className="size-5" />
            </div>
            <div>
              <h1 className="font-heading text-lg font-semibold leading-tight">Bonus za auto</h1>
              <p className="text-xs text-muted-foreground">+ za prywatne auto, − za służbowe, za każdy dzień na projekcie</p>
            </div>
          </div>
          <MonthPicker value={month} onChange={setMonth} months={payrollMonths.data} />
        </div>
      </header>

      <main className="mx-auto max-w-6xl px-6 py-6">
        {employees.loading && !employees.data ? (
          <Skeleton className="h-64 w-full" />
        ) : (
          <Tabs defaultValue="results">
            <TabsList>
              <TabsTrigger value="results">Wynik miesiąca</TabsTrigger>
              <TabsTrigger value="preview">Podgląd dni</TabsTrigger>
              <TabsTrigger value="cars">Stan auta</TabsTrigger>
              <TabsTrigger value="history">Historia</TabsTrigger>
              <TabsTrigger value="employees">Pracownicy</TabsTrigger>
              <TabsTrigger value="projects">Projekty</TabsTrigger>
            </TabsList>
            <TabsContent value="results">
              <MonthResultsTab month={month} refreshKey={refreshKey} onChanged={refresh} />
            </TabsContent>
            <TabsContent value="preview">
              <PreviewTab month={month} employees={employees.data ?? []} refreshKey={refreshKey} />
            </TabsContent>
            <TabsContent value="cars">
              <CarStatusTab employees={employees.data ?? []} payrollMonths={payrollMonths.data ?? []} onChanged={refresh} />
            </TabsContent>
            <TabsContent value="history">
              <HistoryTab month={month} refreshKey={refreshKey} onSelectMonth={setMonth} />
            </TabsContent>
            <TabsContent value="employees">
              <EmployeesTab employees={employees.data ?? []} projects={projects.data ?? []} refreshKey={refreshKey} onChanged={refresh} />
            </TabsContent>
            <TabsContent value="projects">
              <ProjectsTab employees={employees.data ?? []} projects={projects.data ?? []} refreshKey={refreshKey} onChanged={refresh} />
            </TabsContent>
          </Tabs>
        )}
      </main>
    </div>
  )
}
