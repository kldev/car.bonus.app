import path from 'node:path'
import { expect, test, type Page } from '@playwright/test'

/**
 * The article's scenario through the UI, from a fresh database, saving the README screenshots to docs/screens.
 * November 2026: calculate (Anna 100, Bartek 12, Celina 0), close after payout, reopen with a reason.
 * One test, steps in order - each step works on what the previous one left.
 */
const screens = path.join(process.cwd(), '..', 'docs', 'screens')

async function shot(page: Page, name: string, fullPage = true) {
  await expect(page.locator('[data-sonner-toast]')).toHaveCount(0, { timeout: 10_000 }) // no toast over the screen
  // dialogs and popovers fade in: wait for every finite animation, or the screenshot catches them half-open
  await page.evaluate(() =>
    Promise.all(
      document
        .getAnimations()
        .filter((animation) => animation.effect?.getTiming().iterations !== Infinity)
        .map((animation) => animation.finished),
    ),
  )
  await page.screenshot({ path: path.join(screens, `${name}.png`), fullPage })
}

async function openTab(page: Page, name: string) {
  await page.getByRole('tab', { name }).click()
}

test('README screenshots: the article scenario in the UI', async ({ page }) => {
  await page.goto('/')
  await page.getByRole('button', { name: 'Poprzedni miesiąc' }).click()
  await expect(page.getByRole('button', { name: /Miesiąc: listopad 2026/ })).toBeVisible()

  await test.step('calculate November', async () => {
    await page.getByRole('button', { name: 'Przelicz' }).click()
    await expect(page.getByLabel('Anna: pokaż dni')).toContainText('100,00')
    await expect(page.getByLabel('Bartek: pokaż dni')).toContainText('12,00')
    await shot(page, '01-month-result')
  })

  await test.step('days behind Bartek\'s amount', async () => {
    await page.getByLabel('Bartek: pokaż dni').click()
    const dialog = page.getByRole('dialog')
    await expect(dialog).toContainText('Bartek')
    await shot(page, '02-saved-days', false)
    await page.keyboard.press('Escape')
    await expect(dialog).toBeHidden()
  })

  await test.step('month picker with month states', async () => {
    await page.getByRole('button', { name: /Miesiąc: listopad 2026/ }).click()
    await expect(page.getByRole('group', { name: 'Miesiące 2026' })).toBeVisible()
    await shot(page, '03-month-picker', false)
    await page.keyboard.press('Escape')
  })

  await test.step('day-by-day preview', async () => {
    await openTab(page, 'Podgląd dni')
    await page.locator('#preview-employee').click()
    await page.getByRole('option', { name: 'Bartek' }).click()
    await expect(page.getByText('Podgląd dzień po dniu')).toBeVisible()
    await expect(page.locator('main table tbody tr').first()).toBeVisible()
    await shot(page, '04-preview')
  })

  await test.step('car status periods and a change "from a day"', async () => {
    await openTab(page, 'Stan auta')
    await page.locator('main').getByRole('combobox').first().click()
    await page.getByRole('option', { name: 'Bartek' }).click()
    await expect(page.getByText('WE 900AA').first()).toBeVisible()
    await shot(page, '05-car-status')
    await page.locator('#effective-from').click()
    await expect(page.getByRole('grid')).toBeVisible()
    await shot(page, '06-date-picker', false)
    await page.keyboard.press('Escape')
  })

  await test.step('close the month after payout', async () => {
    await openTab(page, 'Wynik miesiąca')
    await page.getByRole('button', { name: 'Zamknij miesiąc' }).click()
    await expect(page.getByRole('button', { name: 'Otwórz ponownie' })).toBeEnabled()
    await expect(page.getByRole('button', { name: 'Przelicz' })).toBeDisabled()
    await shot(page, '07-month-closed')
  })

  await test.step('reopen with a reason', async () => {
    await page.getByRole('button', { name: 'Otwórz ponownie' }).click()
    await page.getByLabel(/Powód/).fill('Korekta: auto służbowe Bartka od 23.11, nie od 16.11')
    await shot(page, '08-reopen-reason', false)
    await page.getByRole('dialog').getByRole('button', { name: 'Otwórz' }).click()
    await expect(page.getByRole('button', { name: 'Przelicz' })).toBeEnabled()
  })

  await test.step('month history', async () => {
    await openTab(page, 'Historia')
    await expect(page.getByText('Korekta: auto służbowe Bartka').first()).toBeVisible()
    await shot(page, '09-history')
  })

  await test.step('employees and their projects', async () => {
    await openTab(page, 'Pracownicy')
    await page.locator('main tr', { hasText: 'Bartek' }).first().click()
    await expect(page.getByText('PRJ-B').first()).toBeVisible()
    await shot(page, '10-employees')
  })

  await test.step('projects and the people on them', async () => {
    await openTab(page, 'Projekty')
    await page.locator('main tr', { hasText: 'PRJ-A' }).first().click()
    await expect(page.getByText('Anna').first()).toBeVisible()
    await shot(page, '11-projects')
  })

  await test.step('narrow screen', async () => {
    await page.setViewportSize({ width: 400, height: 860 })
    await openTab(page, 'Wynik miesiąca')
    await expect(page.getByLabel('Anna: pokaż dni')).toContainText('100,00')
    await shot(page, '12-narrow-result', false)
  })
})
