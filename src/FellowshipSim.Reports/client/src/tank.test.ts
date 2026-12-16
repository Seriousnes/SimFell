import { expect, test } from 'vitest'
import { overhealOf } from './abilities'
import { mount } from './app'
import type { HealingReport, SimReportData } from './simReport'
import { dataOf } from './testData'

const tankData = (): SimReportData => {
  const data = dataOf('helena')
  data.hero = 'Helena'
  data.result.meanDtps = 1000
  data.result.meanExternalHealingRequired = 600
  data.result.tank = {
    selfSustainShare: 0.25,
    selfHealing: 200,
    selfOverheal: 50,
    selfAbsorbed: 100,
    damageTaken: 1000,
    absorbed: 200,
    mitigation: {
      unmitigated: 3000,
      avoided: 500,
      armor: 600,
      avoidance: 100,
      blocked: 200,
      damageReduction: 300,
      debuffed: 100,
      absorbed: 200,
      amount: 1000,
    },
    lethalTankBusters: 1.25,
    lethalTankBustersByAbility: [
      { name: 'boss_tank_buster_magic', id: 0, deaths: 1.2 },
      { name: 'spell', id: 0, deaths: 0.05 },
    ],
    missedDefensives: [{ name: 'Grand Melee', id: 1465, deaths: 0.04 }],
  }
  data.result.deaths = {
    deaths: 0.04,
    fightsWithDeath: 0.04,
    secondsDead: 0,
    byAbility: [{ name: 'boss_tank_buster_magic', id: 0, deaths: 0.04 }],
  }
  data.result.dtps = {
    dtps: 1200,
    normal: 1000,
    absorbed: 200,
    staggered: 0,
    mitigated: 1800,
    mitigatedShare: 0.6,
    ehrps: 850,
    ehrpsMitigatedShare: 1800 / 2650,
    activeShare: 0.9,
    othersAbsorbed: 50,
    selfHealingDeducted: 200,
  }
  return data
}

const mounted = (data: SimReportData) => {
  const element = document.createElement('div')
  const report = mount(element, JSON.stringify(data), 'en-US')
  return { element, report }
}

test("a tank's report has a tank section with FellowshipLogs' damage taken figures, its self-sustain and its mitigation by kind", () => {
  const { element, report } = mounted(tankData())
  const section = element.querySelector('[id$="-tank"]')!
  expect([...element.querySelectorAll('.outline a')].map((a) => a.textContent)).toContain('Tank')
  const tiles = [...section.querySelectorAll('.tile strong')].map((t) => t.textContent)
  expect(tiles).toEqual(['1,200', '60.0%', '850', '90.0%', '25.0%', '200', '1.25'])
  expect(section.textContent).toContain('1,000 Normal')
  expect(section.textContent).toContain('0 Blocked or Staggered')
  expect(section.textContent).toContain('67.9% mitigated')
  const mitigation = [...section.querySelectorAll('table.mitigation tbody tr')].map((r) => r.querySelector('td')!.textContent)
  expect(mitigation).toEqual(['Avoided hits', 'Armor', 'Avoidance', 'Block', 'Damage reduction', 'Enemy debuffs', 'Absorbs', 'Damage taken', 'Unmitigated'])
  expect(section.querySelector('table.mitigation tbody tr .pct')!.textContent).toBe('16.7%')
  report.dispose()
})

test("a tank's incoming damage is prevented, absorbed, self-healed and external healing required, as shares of 100%", () => {
  const { element, report } = mounted(tankData())
  const rows = [...element.querySelectorAll('[id$="-tank"] table.incoming tbody tr')]
  expect(rows.map((r) => r.querySelector('td')!.textContent)).toEqual(['Prevented', 'Absorbed', 'Self-healed', 'EHR', 'Incoming'])
  const shares = rows.slice(0, 4).map((r) => parseFloat(r.querySelector('.pct')!.textContent!))
  expect(shares).toEqual([60, 5, 6.7, 28.3])
  expect(shares.reduce((a, b) => a + b, 0)).toBeCloseTo(100, 5)
  expect(rows[4]!.textContent).toContain('3,000')
  report.dispose()
})

test('the summary has EHRPS as its main tile and DTPS with its Normal part', () => {
  const { element, report } = mounted(tankData())
  const tiles = [...element.querySelectorAll('[id$="-summary"] .tile')]
  expect(tiles[0]!.querySelector('strong')!.textContent).toBe('850')
  expect(tiles[0]!.textContent).toContain('EHRPS')
  const dtps = tiles.find((t) => t.textContent!.includes('DTPS') && t.textContent!.includes('Normal'))!
  expect(dtps.querySelector('strong')!.textContent).toBe('1,200')
  report.dispose()
})

test("a tank's boss mechanics have their lethal hits and deaths a fight by ability, and the defensives ready at the deaths", () => {
  const { element, report } = mounted(tankData())
  const section = element.querySelector('[id$="-tank"]')!
  expect(section.textContent).toContain('0.04 deaths with a defensive ready')
  const rows = [...section.querySelectorAll('table.mechanics tbody tr')].map((r) => [...r.querySelectorAll('td')].map((c) => c.textContent))
  expect(rows).toEqual([
    ['boss_tank_buster_magic', '1.20', '0.04'],
    ['spell', '0.05', '0.00'],
    ['Grand Melee ready', '–', '0.04'],
  ])
  report.dispose()
})

test('a report of a hero other than a tank has no tank section', () => {
  const { element, report } = mounted(dataOf('hr_rime'))
  expect(element.querySelector('[id$="-tank"]')).toBeNull()
  report.dispose()
})

test('the overheal share of an ability is over its heals, overhealing and absorbs consumed', () => {
  const row = { name: 'Heal', amount: 300, overheal: 100, absorbed: 100, heroAmount: 100, heroOverheal: 100, heroAbsorbed: 0 } as HealingReport
  expect(overhealOf([row], false, 0.2).byName.get('Heal')).toBe(0.2)
  expect(overhealOf([row], true, 0.5).byName.get('Heal')).toBe(0.5)
  expect(overhealOf([row], true, 0.5).all).toBe(0.5)
})
