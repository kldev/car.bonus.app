import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import { MonthResultsTab } from '@/features/car-bonus/MonthResultsTab'
import { PreviewTab } from '@/features/car-bonus/PreviewTab'
import { CarStatusTab } from '@/features/car-status/CarStatusTab'
import { HistoryTab } from '@/features/payroll/HistoryTab'
import { EmployeesTab } from '@/features/staff/EmployeesTab'
import { ProjectsTab } from '@/features/staff/ProjectsTab'

/** Zakładki aplikacji; miesiąc z nagłówka trafia do tych, które go używają. */
export function AppTabs({ month, onMonthChange }: { month: string; onMonthChange: (month: string) => void }) {
  return (
    <Tabs defaultValue="results">
      <TabsList className="flex-wrap">
        <TabsTrigger value="results">Wynik miesiąca</TabsTrigger>
        <TabsTrigger value="preview">Podgląd dni</TabsTrigger>
        <TabsTrigger value="cars">Stan auta</TabsTrigger>
        <TabsTrigger value="history">Historia</TabsTrigger>
        <TabsTrigger value="employees">Pracownicy</TabsTrigger>
        <TabsTrigger value="projects">Projekty</TabsTrigger>
      </TabsList>
      <TabsContent value="results">
        <MonthResultsTab month={month} />
      </TabsContent>
      <TabsContent value="preview">
        <PreviewTab month={month} />
      </TabsContent>
      <TabsContent value="cars">
        <CarStatusTab />
      </TabsContent>
      <TabsContent value="history">
        <HistoryTab month={month} onSelectMonth={onMonthChange} />
      </TabsContent>
      <TabsContent value="employees">
        <EmployeesTab />
      </TabsContent>
      <TabsContent value="projects">
        <ProjectsTab />
      </TabsContent>
    </Tabs>
  )
}
