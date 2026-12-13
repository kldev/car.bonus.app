import { TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import { MonthResultsTab } from '@/features/car-bonus/MonthResultsTab'
import { PreviewTab } from '@/features/car-bonus/PreviewTab'
import { CarStatusTab } from '@/features/car-status/CarStatusTab'
import { HistoryTab } from '@/features/payroll/HistoryTab'
import { EmployeesTab } from '@/features/staff/EmployeesTab'
import { ProjectsTab } from '@/features/staff/ProjectsTab'

const tabs = [
  { value: 'results', label: 'Wynik miesiąca' },
  { value: 'preview', label: 'Podgląd dni' },
  { value: 'cars', label: 'Stan auta' },
  { value: 'history', label: 'Historia' },
  { value: 'employees', label: 'Pracownicy' },
  { value: 'projects', label: 'Projekty' },
] as const

/** Zakładki w ciemnym pasie nagłówka: jasny tekst, aktywna z bursztynowym podkreśleniem. */
export function AppTabList() {
  return (
    <TabsList variant="line" className="-mb-px h-auto flex-wrap gap-0 p-0">
      {tabs.map((t) => (
        <TabsTrigger
          key={t.value}
          value={t.value}
          className="h-11 flex-none rounded-none px-4 text-ink-foreground/65 hover:text-ink-foreground data-active:text-ink-foreground after:!bottom-0 after:h-[3px] after:bg-signal"
        >
          {t.label}
        </TabsTrigger>
      ))}
    </TabsList>
  )
}

/** Treść zakładek; miesiąc z nagłówka trafia do tych, które go używają. */
export function AppTabPanels({ month, onMonthChange }: { month: string; onMonthChange: (month: string) => void }) {
  return (
    <>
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
    </>
  )
}
