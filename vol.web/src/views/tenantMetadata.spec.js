import { expect, test } from 'vitest'
import { visibleColumns, modulePath } from './tenantMetadata'

test('customization stays local and cannot introduce a field', () => {
  const source = '{"columns":[{"field":"Name"},{"field":"Note"},{"field":"tenant_id"}]}'
  const custom = '{"fields":{"Name":{"label":"Tên"},"Note":{"hidden":true},"Other":{"label":"X"}}}'
  expect(visibleColumns(source, custom)).toEqual([{ field:'Name', label:'Tên' }])
  expect(visibleColumns(source, null).map(c => c.field)).toEqual(['Name','Note'])
})

test('only a granted controller can supply the grid', () => {
  expect(modulePath('MES_Customer', [])).toBeNull()
  expect(modulePath('../User', ['../User.GetPageData'])).toBeNull()
  expect(modulePath('MES_Customer',['MES_Customer.GetPageData'])).toBe('/api/MES_Customer/GetPageData')
})
