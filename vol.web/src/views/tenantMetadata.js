// Only presentation values are tenant-editable. Never evaluate template code.
export function visibleColumns(definition, override) {
  const template = JSON.parse(definition || '{}')
  const custom = JSON.parse(override || '{}')
  if (!Array.isArray(template.columns)) return []
  return template.columns.flatMap(({ field, label }) => {
    if (typeof field !== 'string' || !/^[a-z][a-z0-9_]*$/i.test(field) ||
      /^(tenant_?id|branch_?id|password|token|userpwd|constructor|prototype)$/i.test(field)) return []
    const option = custom?.fields?.[field]
    if (option?.hidden === true) return []
    return [{ field, label: typeof option?.label === 'string' ? option.label : label || field }]
  })
}

export function modulePath(entity, permissions) {
  if (!/^[a-z][a-z0-9_]*$/i.test(entity) || !permissions.includes(entity + '.GetPageData')) return null
  return '/api/' + entity + '/GetPageData'
}
