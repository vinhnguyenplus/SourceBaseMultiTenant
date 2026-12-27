# Multi-tenant development rules

- Preserve the existing VOL code generation workflow. Never edit generated controllers to implement isolation. Put shared enforcement in core or the request pipeline and test inherited actions.
- One process, origin, signing key, restricted SQL principal, database and private storage boundary per tenant. Never change DBServerProvider defaults per request. Never bind the multi-customer source.
- Require an authenticated, active membership and enabled module before business access. Reject unclassified routes. Platform privileges do not grant business access. Never derive ownership from CreateID, headers or request payload.
- Keep custom SQL, raw files, jobs, workflow, imports, exports, hubs and secondary databases closed until reviewed with two-tenant tests. Branch assignment alone is not row-level enforcement.
- Use parameterized values and validated, quoted identifiers. Never write secrets, tokens or complete payloads to audit. Namespace any shared cache by tenant, membership and version. Recheck revocation on every request.
- Require reviewed mapping, restored backup, dry run, reconciliation and rollback before cutover. Do not commit actual account mappings. No unapproved destructive migrations.
- Run the Release build, tests/tenant/integration.mjs on isolated development SQL Server and the Vue tests/build. Report unexecuted scenarios in docs/multi-tenant/TEST_CASES.md. Update the status and scope documentation with each change.
