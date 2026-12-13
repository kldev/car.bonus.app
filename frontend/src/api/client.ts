// Klient REST backendu (Quarkus). Ścieżki /api/... idą przez proxy Vite na :8080.

export type CarCode = 'OWN_CAR' | 'COMPANY_CAR' | 'NONE'

export type Employee = { id: number; fullName: string }

export type CarBonusMonth = {
  month: string
  employeeId: number
  fullName: string
  projectDays: number
  ownCarDays: number
  companyCarDays: number
  noCarDays: number
  bonusEur: number
  deductionEur: number
  totalEur: number
  calculatedAt: string
  calculatedBy: string
  closed: boolean
}

export type CarBonusDay = {
  date: string
  workingDay: boolean
  holidayName: string | null
  carCode: CarCode
  amountEur: number
}

/** Podgląd: amountEur null = brak stawki. */
export type PreviewDay = { employeeId: number; date: string; carCode: CarCode; amountEur: number | null }

export type PayrollMonth = {
  month: string
  closed: boolean
  closedAt: string | null
  closedBy: string | null
  employeeCount: number
  totalEur: number
}

export type PayrollMonthLog = {
  id: number
  month: string
  action: 'calculated' | 'closed' | 'reopened'
  actedAt: string
  actedBy: string
  detail: string | null
}

export type CarStatusPeriod = { carCode: CarCode; plateNo: string | null; validFrom: string; validTo: string | null }

export type Problem = { code: string; pointer: string | null; detail: string }

/** Błąd z backendu: application/problem+json (domena) albo inny błąd HTTP. */
export class ApiError extends Error {
  readonly status: number
  readonly problems: Problem[]

  constructor(status: number, title: string, problems: Problem[]) {
    super(problems.map((p) => p.detail).join(' ') || title)
    this.status = status
    this.problems = problems
  }
}

async function request<T>(method: string, url: string, body?: unknown): Promise<T> {
  const response = await fetch(url, {
    method,
    headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
    body: body === undefined ? undefined : JSON.stringify(body),
  })
  if (!response.ok) {
    const isJson = response.headers.get('content-type')?.includes('json') ?? false
    const payload = isJson ? await response.json() : null
    // problem+json z domeny ma problems[]; walidacja Hibernate Validatora ma violations[]
    const problems: Problem[] =
      payload?.problems ??
      payload?.violations?.map((v: { field: string; message: string }) => ({ code: 'validation', pointer: v.field, detail: v.message })) ??
      []
    throw new ApiError(response.status, payload?.title ?? `HTTP ${response.status}`, problems)
  }
  if (response.status === 204 || response.headers.get('content-length') === '0') return undefined as T
  const text = await response.text()
  return (text ? JSON.parse(text) : undefined) as T
}

const query = (params: Record<string, string | number | boolean | null | undefined>) => {
  const entries = Object.entries(params).filter(([, v]) => v !== null && v !== undefined && v !== '')
  return entries.length ? `?${new URLSearchParams(entries.map(([k, v]) => [k, String(v)]))}` : ''
}

export const api = {
  employees: () => request<Employee[]>('GET', '/api/employees'),

  monthResults: (month: string) => request<CarBonusMonth[]>('GET', `/api/car-bonus/${month}`),
  calculate: (month: string, employeeId?: number | null, workingDaysOnly = true) =>
    request<CarBonusMonth[]>('POST', `/api/car-bonus/${month}/calculate${query({ employeeId, workingDaysOnly })}`),
  preview: (month: string, employeeId?: number | null, workingDaysOnly = true) =>
    request<PreviewDay[]>('GET', `/api/car-bonus/${month}/preview${query({ employeeId, workingDaysOnly })}`),
  days: (month: string, employeeId: number) =>
    request<CarBonusDay[]>('GET', `/api/car-bonus/${month}/employees/${employeeId}/days`),

  payrollMonths: () => request<PayrollMonth[]>('GET', '/api/payroll-months'),
  payrollLog: (month: string) => request<PayrollMonthLog[]>('GET', `/api/payroll-months/${month}/log`),
  closeMonth: (month: string) => request<void>('POST', `/api/payroll-months/${month}/close`),
  reopenMonth: (month: string, reason: string) => request<void>('POST', `/api/payroll-months/${month}/reopen`, { reason }),

  carStatus: (employeeId: number) => request<CarStatusPeriod[]>('GET', `/api/employees/${employeeId}/car-status`),
  setCarStatus: (employeeId: number, effectiveFrom: string, carCode: CarCode, plateNo: string | null) =>
    request<void>('PUT', `/api/employees/${employeeId}/car-status/${effectiveFrom}`, { carCode, plateNo }),
  deleteCarStatus: (employeeId: number, effectiveFrom: string) =>
    request<void>('DELETE', `/api/employees/${employeeId}/car-status/${effectiveFrom}`),
}
