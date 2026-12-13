import { createContext, useContext } from 'react'
import type { Employee, PayrollMonth, Project } from '@/api/client'

/** Słowniki potrzebne w wielu zakładkach: ładowane raz w AppDataProvider, odświeżane po każdym zapisie. */
export type AppData = { employees: Employee[]; projects: Project[]; payrollMonths: PayrollMonth[] }

export const AppDataContext = createContext<AppData>({ employees: [], projects: [], payrollMonths: [] })

export const useAppData = () => useContext(AppDataContext)

/** Stan miesiąca rozliczeniowego; null = jeszcze nie liczony. */
export const usePayrollMonth = (month: string) => useAppData().payrollMonths.find((m) => m.month === month) ?? null
