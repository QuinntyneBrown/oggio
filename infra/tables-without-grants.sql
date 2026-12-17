-- infra/setup.ps1 runs this after the grants. Each name is a table that neither workload can use.
SELECT t.name AS Value
FROM sys.tables t
WHERE t.is_ms_shipped = 0 AND t.name <> '__EFMigrationsHistory'
  AND NOT EXISTS (
    SELECT 1 FROM sys.database_permissions p
    WHERE p.class = 1 AND p.major_id = t.object_id AND p.state IN ('G', 'W')
      AND p.grantee_principal_id IN (USER_ID('oggio-api'), USER_ID('oggio-job')))
